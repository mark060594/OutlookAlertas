using System.Net.Http.Json;
using Microsoft.Extensions.FileProviders;
using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

internal static class OutlookConnection
{
    private const string SessionScheme = "OutlookSession";
    private const string EntraScheme = "OutlookEntra";
    private const string InboxUrl = "https://graph.microsoft.com/v1.0/me/mailFolders/inbox?$select=id";

    #region Métodos principales

    /*
     * PROCESO: CONFIGURAR CONEXIÓN DELEGADA
     * Paso 1. Validar la configuración del único usuario del piloto.
     * Paso 2. Registrar una sesión local y un desafío de Entra con PKCE.
     */
    internal static bool AddPilot(WebApplicationBuilder builder)
    {
        var config = builder.Configuration.GetSection("Outlook");
        if (!config.GetValue<bool>("Enabled"))
            return false;

        if (!Guid.TryParse(config["TenantId"], out var tenantId) ||
            !Guid.TryParse(config["ClientId"], out var clientId) ||
            !Guid.TryParse(config["OwnerObjectId"], out var ownerId) ||
            string.IsNullOrWhiteSpace(config["ClientSecret"]))
        {
            throw new InvalidOperationException("La configuración de identidad del piloto está incompleta.");
        }

        builder.Services.AddHttpClient("OutlookGraph", client =>
            client.Timeout = TimeSpan.FromSeconds(15))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

        builder.Services.AddSingleton<OutlookAlertPilot>();
        builder.Services.AddAuthorization(options => options.AddPolicy("OutlookOwner",
            policy => policy.AddAuthenticationSchemes(SessionScheme).RequireAuthenticatedUser()));
        builder.Services.AddAuthentication()
            .AddCookie(SessionScheme, options =>
            {
                options.Cookie.Name = "__Host-OutlookAlertas";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.SlidingExpiration = false;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
            })
            .AddOpenIdConnect(EntraScheme, options =>
            {
                options.SignInScheme = SessionScheme;
                options.Authority = $"https://login.microsoftonline.com/{tenantId:D}/v2.0";
                options.ClientId = clientId.ToString("D");
                options.ClientSecret = config["ClientSecret"];
                options.CallbackPath = "/outlook/signin";
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.UsePkce = true;
                options.SaveTokens = false;
                options.MapInboundClaims = false;
                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("profile");
                options.Scope.Add(config.GetValue<bool>("ReadContent")
                    ? "https://graph.microsoft.com/Mail.Read"
                    : "https://graph.microsoft.com/Mail.ReadBasic");
                options.Prompt = "consent";
                options.Events.OnTokenValidated = context => VerifyMailboxAsync(context, tenantId, ownerId);
                options.Events.OnRemoteFailure = context =>
                {
                    context.HandleResponse();
                    context.Response.Redirect("/outlook/status?connection=failed");
                    return Task.CompletedTask;
                };
            });

        return true;
    }

    /*
     * PROCESO: EXPONER LA CONEXIÓN DEL PILOTO
     * Paso 1. Limitar la conexión y su callback a HTTPS local.
     * Paso 2. Exponer inicio, estado y cierre de la sesión.
     */
    internal static void MapPilot(WebApplication app, bool enabled)
    {
        if (!enabled)
        {
            app.MapGet("/outlook/status", () => Results.Ok(new { enabled = false, connected = false }));
            return;
        }

        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/outlook") &&
                (!context.Request.IsHttps || context.Request.Host.Host != "localhost" ||
                 context.Request.Host.Port != 5443))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            await next(context);
        });
        app.UseAuthentication();
        app.UseAuthorization();

        var pilot = app.Services.GetRequiredService<OutlookAlertPilot>();
        if (pilot.IsConfigured)
        {
            var frontend = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "frontend", "dist"));
            var assets = Path.Combine(frontend, "assets");
            if (Directory.Exists(assets))
                app.UseStaticFiles(new StaticFileOptions
                {
                    FileProvider = new PhysicalFileProvider(assets),
                    RequestPath = "/outlook/assets"
                });

            app.MapGet("/outlook/inbox", () => File.Exists(Path.Combine(frontend, "index.html"))
                ? Results.File(Path.Combine(frontend, "index.html"), "text/html")
                : Results.NotFound()).RequireAuthorization("OutlookOwner");
            app.MapGet("/outlook/alerts", async (HttpContext context, CancellationToken ct) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return Results.Ok(await pilot.ReadHistoryAsync(ct));
            }).RequireAuthorization("OutlookOwner");
            app.MapGet("/outlook/alerts/{id}/content", (string id, HttpResponse response, CancellationToken ct) =>
            {
                response.Headers.CacheControl = "no-store";
                return pilot.ReadContentAsync(id, ct);
            }).RequireAuthorization("OutlookOwner");
            app.MapHub<OutlookAlertsHub>("/outlook/live", options => options.CloseOnAuthenticationExpiration = true)
                .RequireAuthorization("OutlookOwner");
            WorkItems.MapRoutes(app.MapGroup("/outlook/work-items").RequireAuthorization("OutlookOwner"),
                pilot.WorkItemsDirectory, pilot.HasAlert);
            OutlookWebhook.MapLiveReceiver(app, pilot);
        }

        app.MapGet("/outlook/connect", () => Results.Challenge(
            new AuthenticationProperties { RedirectUri = pilot.IsConfigured ? "/outlook/inbox" : "/outlook/status" }, [EntraScheme]));
        app.MapGet("/outlook/status", async (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var session = await context.AuthenticateAsync(SessionScheme);
            var reception = session.Succeeded ? pilot.GetReceptionStatus() :
                new OutlookAlertPilot.ReceptionStatus("reconnect_required", null);
            return Results.Ok(new
            {
                enabled = true,
                connected = session.Succeeded,
                receiving = reception.State == "active",
                reception.State,
                reception.ExpiresAt
            });
        });
        app.MapPost("/outlook/disconnect", async (HttpContext context) =>
        {
            if (context.Request.Headers["X-OutlookAlertas"] != "disconnect")
                return Results.BadRequest();

            var removed = false;
            try { removed = await pilot.StopAsync(CancellationToken.None); }
            finally { await context.SignOutAsync(SessionScheme); }
            if (!removed)
                return Results.Problem("La recepción local se detuvo. Graph no confirmó la baja de la suscripción.", statusCode: 502);
            return Results.NoContent();
        }).RequireAuthorization("OutlookOwner");
    }

    #endregion

    #region Métodos accesorios

    // PASOS: VERIFICAR EL BUZÓN
    // 1. Comparar tenant y objeto antes de llamar a Graph.
    // 2. Consultar únicamente el identificador de Inbox.
    private static async Task VerifyMailboxAsync(TokenValidatedContext context, Guid tenantId, Guid ownerId)
    {
        if (!Guid.TryParse(context.Principal?.FindFirst("tid")?.Value, out var actualTenant) ||
            !Guid.TryParse(context.Principal?.FindFirst("oid")?.Value, out var actualOwner) ||
            actualTenant != tenantId || actualOwner != ownerId)
        {
            context.Fail("Cuenta fuera del piloto.");
            return;
        }

        var token = context.TokenEndpointResponse?.AccessToken;
        if (string.IsNullOrWhiteSpace(token))
        {
            context.Fail("Falta el token delegado.");
            return;
        }

        var client = context.HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>()
            .CreateClient("OutlookGraph");
        using var request = new HttpRequestMessage(HttpMethod.Get, InboxUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
            context.HttpContext.RequestAborted);
                if (response.StatusCode != HttpStatusCode.OK)
        {
            context.Fail("Graph no confirmó acceso a Inbox.");
            return;
        }

        var pilot = context.HttpContext.RequestServices.GetRequiredService<OutlookAlertPilot>();
        if (pilot.IsConfigured)
        {
            var folder = await response.Content.ReadFromJsonAsync<InboxFolder>(
                cancellationToken: context.HttpContext.RequestAborted);
            if (folder is null || string.IsNullOrWhiteSpace(folder.Id) ||
                !await pilot.StartAsync(token, folder.Id, context.HttpContext.RequestAborted))
                context.Fail("No se pudo iniciar la suscripción temporal.");
        }
    }

    #endregion
    private sealed record InboxFolder(string Id);
}