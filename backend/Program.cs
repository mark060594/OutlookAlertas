using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
if (builder.Configuration.GetConnectionString("OutlookAlertas") is { Length: > 0 } connectionString)
{
    builder.Services.AddDbContext<OutlookAlertas.Data.OutlookAlertasDbContext>(
        options => options.UseSqlServer(connectionString));
    builder.Services.AddSingleton<IOutlookClassificationQueue, OutlookClassificationQueue>();
}
var demoUrl = builder.Configuration["Demo:Url"]!;
var demoPath = builder.Configuration["Demo:ApiPath"]!;
var hosted = !string.IsNullOrWhiteSpace(builder.Configuration["Outlook:PublicUrl"]);
builder.Services.AddSignalR();
var outlookEnabled = OutlookConnection.AddPilot(builder);
if (!hosted)
{
    if (outlookEnabled)
        builder.WebHost.UseUrls(demoUrl, builder.Configuration["Outlook:LocalUrl"]!);
    else
        builder.WebHost.UseUrls(demoUrl);
}
else if (Environment.GetEnvironmentVariable("HOME") is { Length: > 0 } homeDirectory &&
         Path.IsPathFullyQualified(homeDirectory))
{
    builder.Configuration["Outlook:HistoryDirectory"] =
        Path.GetFullPath(builder.Configuration["Outlook:HistoryDirectory"]!, homeDirectory);
}
var app = builder.Build();
OutlookConnection.MapPilot(app, outlookEnabled);
OutlookWebhook.MapReceiver(app);
if (!hosted && app.Environment.IsDevelopment() &&
    app.Configuration.GetConnectionString("OutlookAlertas") is { Length: > 0 } &&
    app.Configuration["Demo:ClassificationPath"] is { Length: > 0 } simulationPath)
{
    OutlookAlertas.Classification.ClassificationSimulation.MapRoutes(app.MapGroup(simulationPath));
    if (app.Configuration["Demo:ClassificationWorkerToken"] is { Length: >= 32 } token)
        OutlookAlertas.Classification.ClassificationWorker.MapRoutes(
            app.MapGroup(simulationPath + "/worker"), token, developmentTools: true);
}
if (hosted && app.Configuration.GetConnectionString("OutlookAlertas") is { Length: > 0 } &&
    app.Configuration["Classification:WorkerPath"] is { Length: > 0 } workerPath &&
    app.Configuration["Classification:WorkerToken"] is { Length: >= 32 } workerToken)
{
    OutlookAlertas.Classification.ClassificationWorker.MapRoutes(app.MapGroup(workerPath), workerToken);
}
app.MapGet(builder.Configuration["Demo:HealthPath"]!, () => Results.Ok(new { status = "ok" }));
if (hosted)
{
    if (outlookEnabled)
        app.MapGet("/", () => Results.Redirect(builder.Configuration["Outlook:Path"] + "/connect"));
    app.Run();
    return;
}

const string mailbox = "marco@example.com";
var stateFile = Path.GetFullPath(builder.Configuration["Demo:StateFile"]!, builder.Environment.ContentRootPath);
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var state = File.Exists(stateFile)
    ? JsonSerializer.Deserialize<DemoState>(File.ReadAllText(stateFile), jsonOptions)
        ?? throw new InvalidDataException("El archivo de la simulación está vacío.")
    : new DemoState(false, mailbox, [], 0);
var stateLock = new object();
(string Sender, string Subject)[] examples =
[
    ("Ana Torres", "Confirmación de la reunión del jueves"),
    ("Equipo de Operaciones", "Actualización del calendario de entregas"),
    ("Luis García", "Resumen de pendientes de esta semana")
];

app.MapGet(demoPath, () =>
{
    lock (stateLock)
        return state;
});
app.MapHub<DemoHub>(demoPath + "/live");
app.MapPost(demoPath + "/connect", (IHubContext<DemoHub> hub) =>
    UpdateDemo(current => current with { Connected = true }, hub));
app.MapPost(demoPath + "/disconnect", (IHubContext<DemoHub> hub) =>
    UpdateDemo(current => current with { Connected = false }, hub));
app.MapPost(demoPath + "/alerts", (IHubContext<DemoHub> hub) => UpdateDemo(current =>
{
    if (!current.Connected)
        return null;

    var example = examples[current.Alerts.Length % examples.Length];
    var alert = new DemoAlert(Guid.NewGuid(), example.Sender, example.Subject, DateTimeOffset.UtcNow);
    return current with { Alerts = [alert, ..current.Alerts] };
}, hub));

WorkItems.MapRoutes(app.MapGroup(demoPath + "/work-items"), Path.GetFullPath(stateFile) + ".work", id =>
{
    lock (stateLock)
        return state.Alerts.Any(alert => alert.Id.ToString("D") == id);
});
app.Run();

async Task<IResult> UpdateDemo(Func<DemoState, DemoState?> update, IHubContext<DemoHub> hub)
{
    DemoState saved;
    lock (stateLock)
    {
        var next = update(state);
        if (next is null)
            return Results.Conflict(new { message = "Conecta el buzón de prueba." });

        saved = next with { Revision = state.Revision + 1 };
        SaveSnapshot(saved);
        state = saved;
    }

    await hub.Clients.All.SendAsync("DemoChanged", saved);
    return Results.Ok(saved);
}

void SaveSnapshot(DemoState snapshot)
{
    // El temporal comparte carpeta con el destino para reemplazar el archivo completo.
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(stateFile))!);
    var temporaryFile = stateFile + ".tmp";
    File.WriteAllText(temporaryFile, JsonSerializer.Serialize(snapshot, jsonOptions));
    File.Move(temporaryFile, stateFile, overwrite: true);
}

sealed class DemoHub : Hub { }
record DemoAlert(Guid Id, string Sender, string Subject, DateTimeOffset ReceivedAt);
record DemoState(bool Connected, string Mailbox, DemoAlert[] Alerts, long Revision);