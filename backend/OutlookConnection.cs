using System.Net.Http.Json;
using Microsoft.Extensions.FileProviders;
using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

internal static class OutlookConnection
{
    private const string SessionScheme = "OutlookSession";
    private const string EntraScheme = "OutlookEntra";
    private const string GroupSessionScheme = "OutlookGroupSession";
    private const string GroupIntent = "outlook-group";
    private const string PendingGroupToken = "outlook-group-token";
    private const string PendingPersonalSession = "outlook-personal-session";

    #region Métodos principales

    /*
     * PROCESO: CONFIGURAR CONEXIÓN DELEGADA
     * Paso 1. Validar la configuración y leer las cuentas autorizadas (ReadAllowedAccounts).
     * Paso 2. Registrar una sesión local y un desafío de Entra con PKCE.
     */
    internal static bool AddPilot(WebApplicationBuilder builder)
    {
        var config = builder.Configuration.GetSection("Outlook");
        if (!config.GetValue<bool>("Enabled"))
            return false;

        if (!Guid.TryParse(config["TenantId"], out var tenantId) ||
            !Guid.TryParse(config["ClientId"], out var clientId) ||
            string.IsNullOrWhiteSpace(config["ClientSecret"]))
        {
            throw new InvalidOperationException("La configuración de identidad del piloto está incompleta.");
        }

        builder.Services.AddHttpClient("OutlookGraph", client =>
            client.Timeout = TimeSpan.FromSeconds(15))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

        var allowedAccounts = ReadAllowedAccounts(config);
        var graph = new Uri(config["GraphUrl"]!, UriKind.Absolute);
        var authority = new Uri(new Uri(config["EntraUrl"]!, UriKind.Absolute), $"{tenantId:D}/v2.0");
        if (graph.Scheme != Uri.UriSchemeHttps || authority.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Los servicios de Graph y Entra requieren HTTPS.");
        var outlookPath = config["Path"]!;
        builder.Services.AddSingleton(services => new OutlookMailboxes(services, allowedAccounts));
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<OutlookGroupConversations>();
        builder.Services.AddAuthorization(options => options.AddPolicy(GroupSessionScheme, policy =>
            policy.AddAuthenticationSchemes(GroupSessionScheme)
                .RequireAuthenticatedUser()
                .RequireClaim(OutlookGroupConversations.SessionClaim)));
        builder.Services.AddAuthorization(options => options.AddPolicy("OutlookOwner", policy =>
            policy.AddAuthenticationSchemes(SessionScheme)
                .RequireAuthenticatedUser()
                .RequireAssertion(context => IsAllowedAccount(context.User, tenantId, allowedAccounts))));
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
            .AddCookie(GroupSessionScheme, options =>
            {
                options.Cookie.Name = "__Host-OutlookGroup";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(25);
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
                options.Authority = authority.AbsoluteUri;
                options.ClientId = clientId.ToString("D");
                options.ClientSecret = config["ClientSecret"];
                options.CallbackPath = outlookPath + "/signin";
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.UsePkce = true;
                options.SaveTokens = false;
                options.MapInboundClaims = false;
                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("profile");
                var mailScope = config.GetValue<bool>("ReadContent") ? "Mail.Read" : "Mail.ReadBasic";
                options.Scope.Add(graph.GetLeftPart(UriPartial.Authority) + "/" + mailScope);
                options.Prompt = "consent";
                options.Events.OnRedirectToIdentityProvider = context =>
                {
                    if (context.Properties.Items.ContainsKey(GroupIntent))
                    {
                        var origin = graph.GetLeftPart(UriPartial.Authority);
                        context.ProtocolMessage.Scope = $"openid profile {origin}/User.Read {origin}/Group-Conversation.Read.All {origin}/{mailScope}";
                        context.ProtocolMessage.Prompt = null;
                    }
                    return Task.CompletedTask;
                };
                options.Events.OnTokenValidated = context => context.Properties?.Items.ContainsKey(GroupIntent) == true
                    ? VerifyGroupReaderAsync(context, tenantId, allowedAccounts, graph)
                    : VerifyMailboxAsync(context, tenantId, allowedAccounts, graph);
                options.Events.OnTicketReceived = context => SignInGroupReaderAsync(context, outlookPath);
                options.Events.OnRemoteFailure = context =>
                {
                    context.HandleResponse();
                    var view = context.Properties?.Items.ContainsKey(GroupIntent) == true ? "/inbox" : "/status";
                    context.Response.Redirect(outlookPath + view + "?connection=failed");
                    return Task.CompletedTask;
                };
            });

        return true;
    }

    /*
     * PROCESO: EXPONER LA CONEXIÓN DEL PILOTO
     * Paso 1. Limitar la conexión y su callback al origen HTTPS configurado (ReadConnectionOrigin).
     * Paso 2. Exponer inicio, estado y cierre de la sesión.
     */
    internal static void MapPilot(WebApplication app, bool enabled)
    {
        var outlookPath = app.Configuration["Outlook:Path"]!;
        if (!enabled)
        {
            app.MapGet(outlookPath + "/status", () => Results.Ok(new { enabled = false, connected = false }));
            return;
        }

        var connectionOrigin = ReadConnectionOrigin(app.Configuration);

        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments(outlookPath) &&
                (!context.Request.IsHttps ||
                 !string.Equals(context.Request.Host.Host.Trim('[', ']'), connectionOrigin.IdnHost.Trim('[', ']'),
                     StringComparison.OrdinalIgnoreCase) ||
                 (context.Request.Host.Port ?? 443) != connectionOrigin.Port))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            await next(context);
        });
        app.UseAuthentication();
        app.UseAuthorization();

        var mailboxes = app.Services.GetRequiredService<OutlookMailboxes>();
        var frontend = Path.GetFullPath(app.Configuration["Outlook:FrontendDirectory"]!, app.Environment.ContentRootPath);
        var inboxPage = Path.Combine(frontend, "index.html");
        var frontendAvailable = File.Exists(inboxPage);
        if (frontendAvailable)
        {
            var assets = Path.Combine(frontend, "assets");
            if (Directory.Exists(assets))
                app.UseStaticFiles(new StaticFileOptions
                {
                    FileProvider = new PhysicalFileProvider(assets),
                    RequestPath = outlookPath + "/assets"
                });

            app.MapGet(outlookPath + "/inbox", async (HttpContext context, OutlookGroupConversations group) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                var personal = await context.AuthenticateAsync(SessionScheme);
                var shared = await context.AuthenticateAsync(GroupSessionScheme);
                if (!personal.Succeeded && !group.HasSession(shared.Principal) &&
                    !context.Request.Query.ContainsKey("connection"))
                    return Results.Redirect(outlookPath + "/connect");

                return File.Exists(inboxPage)
                    ? Results.File(inboxPage, "text/html")
                    : Results.NotFound();
            });
            app.MapGet(outlookPath + "/alerts", async (HttpContext context, CancellationToken ct) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return Results.Ok(await mailboxes.ForUser(context.User).ReadHistoryAsync(ct));
            }).RequireAuthorization("OutlookOwner");
            app.MapGet(outlookPath + "/alerts/{id}/content", (string id, HttpContext context, CancellationToken ct) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return mailboxes.ForUser(context.User).ReadContentAsync(id, ct);
            }).RequireAuthorization("OutlookOwner");
            app.MapHub<OutlookAlertsHub>(outlookPath + "/live", options => options.CloseOnAuthenticationExpiration = true)
                .RequireAuthorization("OutlookOwner");
            WorkItems.MapRoutes(app.MapGroup(outlookPath + "/work-items").RequireAuthorization("OutlookOwner"),
                context => mailboxes.ForUser(context.User).WorkItemsDirectory,
                (context, id) => mailboxes.ForUser(context.User).HasAlert(id));
        }

        if (mailboxes.IsConfigured)
            OutlookWebhook.MapLiveReceiver(app, mailboxes);

        var groupAvailable = frontendAvailable && app.Services.GetRequiredService<OutlookGroupConversations>().Enabled;
        if (groupAvailable)
            MapGroupReader(app, outlookPath);

        IResult Connect()
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = frontendAvailable ? outlookPath + "/inbox" : outlookPath + "/status"
            };
            if (groupAvailable)
                properties.Items[GroupIntent] = "true";
            return Results.Challenge(properties, [EntraScheme]);
        }
        app.MapGet(outlookPath + "/personal/connect", Connect);
        app.MapGet(outlookPath + "/connect", Connect);
        app.MapGet(outlookPath + "/status", async (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var session = await context.AuthenticateAsync(SessionScheme);
            var connected = session.Succeeded && (await context.RequestServices.GetRequiredService<IAuthorizationService>()
                .AuthorizeAsync(session.Principal!, "OutlookOwner")).Succeeded;
            if (connected && frontendAvailable &&
                context.Request.GetTypedHeaders().Accept?.Any(format =>
                    string.Equals(format.MediaType.Value, "text/html", StringComparison.OrdinalIgnoreCase) &&
                    (format.Quality ?? 1) > 0) == true)
                return Results.Redirect(outlookPath + "/inbox");


            var sharedSession = await context.AuthenticateAsync(GroupSessionScheme);
            var groupConnected = groupAvailable &&
                context.RequestServices.GetRequiredService<OutlookGroupConversations>().HasSession(sharedSession.Principal);
            var reception = connected ? mailboxes.ForUser(session.Principal!).GetReceptionStatus() :
                new OutlookAlertPilot.ReceptionStatus("reconnect_required", null);
            return Results.Ok(new
            {
                enabled = true,
                connected,
                receiving = reception.State == "active",
                groupAvailable,
                groupConnected,
                reception.State,
                reception.ExpiresAt
            });
        });
        app.MapPost(outlookPath + "/disconnect", async (HttpContext context) =>
        {
            if (context.Request.Headers["X-OutlookAlertas"] != "disconnect")
                return Results.BadRequest();

            var removed = false;
            try { removed = await mailboxes.ForUser(context.User).StopAsync(CancellationToken.None); }
            finally
            {
                var shared = await context.AuthenticateAsync(GroupSessionScheme);
                context.RequestServices.GetRequiredService<OutlookGroupConversations>().EndSession(shared.Principal);
                await context.SignOutAsync(GroupSessionScheme);
                await context.SignOutAsync(SessionScheme);
            }
            if (!removed)
                return Results.Problem("La recepción local se detuvo. Graph no confirmó la baja de la suscripción.", statusCode: 502);
            return Results.NoContent();
        }).RequireAuthorization("OutlookOwner");
    }

    #endregion

    #region Métodos accesorios

    // PASOS: LEER EL ORIGEN HTTPS DE LA CONEXIÓN
    // 1. Usar el dominio público configurado o validar el origen local del piloto.
    private static Uri ReadConnectionOrigin(IConfiguration config)
    {
        var publicUrl = config["Outlook:PublicUrl"];
        var hosted = !string.IsNullOrWhiteSpace(publicUrl);
        var origin = hosted ? publicUrl : config["Outlook:LocalUrl"];
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps ||
            url.IsLoopback == hosted || url.AbsolutePath != "/" || url.UserInfo.Length != 0 ||
            url.Query.Length != 0 || url.Fragment.Length != 0)
            throw new InvalidOperationException("Configura un origen HTTPS válido para la conexión de Outlook.");
        return url;
    }

    // PASOS: LEER LAS CUENTAS AUTORIZADAS
    // 1. Leer la lista o recuperar la configuración anterior de una sola cuenta.
    // 2. Validar los identificadores antes de habilitar conexiones.
    private static HashSet<Guid> ReadAllowedAccounts(IConfiguration config)
    {
        var section = config.GetSection("AllowedAccountObjectIds");
        var configured = section.Get<string[]>() ??
            (section.Value ?? config["OwnerObjectId"] ?? "").Split(',');
        var accounts = new HashSet<Guid>();
        foreach (var value in configured)
        {
            if (!Guid.TryParse(value, out var id) || id == Guid.Empty)
                throw new InvalidOperationException("Configura los identificadores de las cuentas autorizadas.");
            accounts.Add(id);
        }
        if (accounts.Count == 0)
            throw new InvalidOperationException("Configura al menos una cuenta autorizada.");
        return accounts;
    }

    private static bool IsAllowedAccount(System.Security.Claims.ClaimsPrincipal? user, Guid tenantId,
        IReadOnlySet<Guid> allowedAccounts) =>
        Guid.TryParse(user?.FindFirst("tid")?.Value, out var actualTenant) && actualTenant == tenantId &&
        Guid.TryParse(user?.FindFirst("oid")?.Value, out var accountId) && allowedAccounts.Contains(accountId);

    private static void MapGroupReader(WebApplication app, string outlookPath)
    {
        var groupPath = outlookPath + "/group";
        app.MapGet(groupPath, () => Results.Redirect(outlookPath + "/inbox?tab=group"));
        app.MapGet(groupPath + "/connect", () => Results.Redirect(outlookPath + "/connect"));
        var api = app.MapGroup(groupPath + "/conversations").RequireAuthorization(GroupSessionScheme);
        api.AddEndpointFilter(async (invocation, next) =>
        {
            invocation.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(invocation);
        });
        api.MapGet("", (string? next, HttpContext context, OutlookGroupConversations group, CancellationToken ct) =>
            group.ListAsync(context.User, next, ct));
        api.MapGet("/{id}", (string id, HttpContext context, OutlookGroupConversations group, CancellationToken ct) =>
            group.ReadAsync(context.User, id, ct));
    }

    private static async Task VerifyGroupReaderAsync(TokenValidatedContext context, Guid tenant,
        IReadOnlySet<Guid> allowedAccounts, Uri graph)
    {
        var service = context.HttpContext.RequestServices.GetRequiredService<OutlookGroupConversations>();
        var token = context.TokenEndpointResponse?.AccessToken;
        if (!service.Enabled || string.IsNullOrWhiteSpace(token) ||
            !await service.IsTenantMemberAsync(context.Principal, tenant, token, context.HttpContext.RequestAborted))
        {
            context.Fail("El grupo requiere una cuenta laboral de la organización.");
            return;
        }

        context.Properties!.Items[PendingGroupToken] = token;
        if (IsAllowedAccount(context.Principal, tenant, allowedAccounts))
        {
            context.Properties.Items[PendingPersonalSession] = "true";
            await ConnectMailboxAsync(context.HttpContext, context.Principal!, token, graph);
        }
    }

    private static async Task SignInGroupReaderAsync(TicketReceivedContext context, string outlookPath)
    {
        if (context.Properties?.Items.Remove(PendingGroupToken, out var token) != true ||
            token is null || context.Principal is null)
            return;

        var service = context.HttpContext.RequestServices.GetRequiredService<OutlookGroupConversations>();
        service.StoreSession(context.Principal, token);
        await context.HttpContext.SignInAsync(GroupSessionScheme, context.Principal);
        if (context.Properties.Items.Remove(PendingPersonalSession))
            await context.HttpContext.SignInAsync(SessionScheme, context.Principal);
        else
            await context.HttpContext.SignOutAsync(SessionScheme);

        context.Response.Redirect(outlookPath + "/inbox");
        context.HandleResponse();
    }

    // PASOS: VERIFICAR EL BUZÓN
    // 1. Comparar tenant y objeto antes de llamar a Graph.
    // 2. Consultar únicamente el identificador de Inbox.
    private static async Task VerifyMailboxAsync(TokenValidatedContext context, Guid tenantId,
        IReadOnlySet<Guid> allowedAccounts, Uri graph)
    {
        if (!IsAllowedAccount(context.Principal, tenantId, allowedAccounts))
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

        if (!await ConnectMailboxAsync(context.HttpContext, context.Principal!, token, graph))
            context.Fail("No se pudo preparar el acceso a la Bandeja de entrada.");
    }

    private static async Task<bool> ConnectMailboxAsync(HttpContext context, System.Security.Claims.ClaimsPrincipal user,
        string token, Uri graph)
    {
        var client = context.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient("OutlookGraph");
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(graph, "me/mailFolders/inbox?$select=id"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
            context.RequestAborted);
        if (response.StatusCode != HttpStatusCode.OK)
            return false;

        var pilot = context.RequestServices.GetRequiredService<OutlookMailboxes>().ForUser(user);
        if (pilot.IsConfigured || pilot.ReadContentEnabled || pilot.PollingEnabled)
        {
            var folder = await response.Content.ReadFromJsonAsync<InboxFolder>(
                cancellationToken: context.RequestAborted);
            return folder is not null && !string.IsNullOrWhiteSpace(folder.Id) &&
                await pilot.StartAsync(token, folder.Id, context.RequestAborted);
        }
        return true;
    }

    #endregion
    private sealed record InboxFolder(string Id);
}