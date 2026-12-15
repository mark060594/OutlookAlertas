using System.Text.Json;

internal static class WorkItems
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    #region Métodos principales

    /*
     * PROCESO: PUBLICAR OPERACIONES DE PENDIENTES
     * Paso 1. Validar que el aviso pertenece al historial correspondiente.
     * Paso 2. Guardar un pendiente por aviso y permitir completar o reabrir.
     */
    internal static void MapRoutes(RouteGroupBuilder group, string directory, Func<string, bool> alertExists)
        => MapRoutes(group, _ => directory, (_, id) => alertExists(id));

    internal static void MapRoutes(RouteGroupBuilder group, Func<HttpContext, string> directoryFor,
        Func<HttpContext, string, bool> alertExists)
    {
        var writes = new SemaphoreSlim(1);

        group.MapGet("", async (HttpContext context, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var directory = directoryFor(context);
            var items = new List<WorkItem>();
            if (Directory.Exists(directory))
                foreach (var file in Directory.EnumerateFiles(directory, "*.json"))
                    if (await ReadAsync(file, ct) is { } item)
                        items.Add(item);

            return Results.Ok(items.OrderBy(item => item.Completed)
                .ThenBy(item => item.DueDate ?? DateOnly.MaxValue)
                .ThenByDescending(item => item.CreatedAt));
        });

        group.MapPut("/{alertId}", async (string alertId, CreateWorkItem input, HttpRequest request, CancellationToken ct) =>
        {
            if (!CanWrite(request) || !IsValidId(alertId))
                return Results.BadRequest();
            var title = input.Title?.Trim();
            if (string.IsNullOrEmpty(title) || title.Length > 160)
                return Results.BadRequest(new { message = "Escribe un título de 1 a 160 caracteres." });

            await writes.WaitAsync(ct);
            try
            {
                var file = Path.Combine(directoryFor(request.HttpContext), alertId + ".json");
                if (await ReadAsync(file, ct) is { } existing)
                    return Results.Ok(existing);
                if (!alertExists(request.HttpContext, alertId))
                    return Results.NotFound();

                var item = new WorkItem(alertId, title, input.DueDate, false, DateTimeOffset.UtcNow);
                await SaveAsync(file, item, ct);
                return Results.Ok(item);
            }
            finally { writes.Release(); }
        });

        group.MapPatch("/{alertId}", async (string alertId, UpdateWorkItem input, HttpRequest request, CancellationToken ct) =>
        {
            if (!CanWrite(request) || !IsValidId(alertId) || input.Completed is null)
                return Results.BadRequest();

            await writes.WaitAsync(ct);
            try
            {
                var file = Path.Combine(directoryFor(request.HttpContext), alertId + ".json");
                if (await ReadAsync(file, ct) is not { } item)
                    return Results.NotFound();

                var updated = item with { Completed = input.Completed.Value };
                await SaveAsync(file, updated, ct);
                return Results.Ok(updated);
            }
            finally { writes.Release(); }
        });
    }

    #endregion

    #region Métodos accesorios

    private static bool CanWrite(HttpRequest request) => request.Headers["X-OutlookAlertas"] == "work-item";

    private static bool IsValidId(string id) => Guid.TryParseExact(id, "D", out var demoId)
        ? id == demoId.ToString("D")
        : id.Length == 64 && id.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F');

    private static async Task<WorkItem?> ReadAsync(string path, CancellationToken ct)
    {
        if (!File.Exists(path)) return null;
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
            FileShare.Read | FileShare.Delete);
        return await JsonSerializer.DeserializeAsync<WorkItem>(stream, Json, ct);
    }

    private static async Task SaveAsync(string path, WorkItem item, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(item, Json), ct);
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    #endregion

    private sealed record CreateWorkItem(string? Title, DateOnly? DueDate);
    private sealed record UpdateWorkItem(bool? Completed);
    private sealed record WorkItem(string AlertId, string Title, DateOnly? DueDate, bool Completed, DateTimeOffset CreatedAt);
}
