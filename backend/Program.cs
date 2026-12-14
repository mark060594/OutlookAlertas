using System.Text.Json;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["Demo:Url"] ?? "http://127.0.0.1:5080");
builder.Services.AddSignalR();
var outlookEnabled = OutlookConnection.AddPilot(builder);
if (outlookEnabled)
    builder.WebHost.UseUrls(builder.Configuration["Demo:Url"] ?? "http://127.0.0.1:5080",
        "https://localhost:5443");
var app = builder.Build();
OutlookConnection.MapPilot(app, outlookEnabled);
OutlookWebhook.MapReceiver(app);

const string mailbox = "marco@example.com";
var stateFile = builder.Configuration["Demo:StateFile"] ??
    Path.Combine(builder.Environment.ContentRootPath, "data", "demo.json");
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

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/demo", () =>
{
    lock (stateLock)
        return state;
});
app.MapHub<DemoHub>("/api/demo/live");
app.MapPost("/api/demo/connect", (IHubContext<DemoHub> hub) =>
    UpdateDemo(current => current with { Connected = true }, hub));
app.MapPost("/api/demo/disconnect", (IHubContext<DemoHub> hub) =>
    UpdateDemo(current => current with { Connected = false }, hub));
app.MapPost("/api/demo/alerts", (IHubContext<DemoHub> hub) => UpdateDemo(current =>
{
    if (!current.Connected)
        return null;

    var example = examples[current.Alerts.Length % examples.Length];
    var alert = new DemoAlert(Guid.NewGuid(), example.Sender, example.Subject, DateTimeOffset.UtcNow);
    return current with { Alerts = [alert, ..current.Alerts] };
}, hub));

WorkItems.MapRoutes(app.MapGroup("/api/demo/work-items"), Path.GetFullPath(stateFile) + ".work", id =>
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