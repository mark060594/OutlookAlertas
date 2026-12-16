using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;

internal sealed class OutlookGroupConversations(
    IHttpClientFactory clients, IConfiguration configuration, IMemoryCache cache, IOutlookClassificationQueue? classification = null)
{
    internal const string SessionClaim = "outlook-group-session";
    private const string ClassificationSessionKey = "outlook-group-classification-session";
    private readonly Uri graph = new(configuration["Outlook:GraphUrl"]!, UriKind.Absolute);
    private readonly string groupPath = Guid.TryParse(configuration["Outlook:GroupId"], out var group)
        ? $"groups/{group:D}" : "";

    private readonly DateTimeOffset? trackingStartedAt = DateTimeOffset.TryParse(
        configuration["Outlook:GroupTrackingStartedAt"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal,
        out var startedAt) ? startedAt : null;

    internal bool Enabled => groupPath.Length > 0 && trackingStartedAt.HasValue;

    internal Guid? ClassifiableMailbox =>
        Enabled && FindClassificationToken() is not null && Guid.TryParse(configuration["Outlook:GroupId"], out var group)
            ? group : null;

    internal async Task<(string Subject, string Body, string[] PreviousMessages)?> ReadForClassificationAsync(
        Guid mailboxId, string conversationId, string messageId, CancellationToken ct)
    {
        var token = FindClassificationToken();
        if (token is null || trackingStartedAt is not { } cutoff ||
            !Guid.TryParse(configuration["Outlook:GroupId"], out var group) || group != mailboxId)
            return null;

        var conversationPath = groupPath + "/conversations/" + Uri.EscapeDataString(conversationId);
        var threads = await ReadPagesAsync<Thread>(new Uri(graph, conversationPath + "/threads?$select=id"), token, ct);
        foreach (var thread in threads)
        {
            var postsPath = conversationPath + "/threads/" + Uri.EscapeDataString(thread.Id) + "/posts";
            var post = await ReadPostAsync(postsPath, messageId, token, ct);
            if (post is null)
                continue;
            if (post?.Id != messageId || post.ReceivedDateTime is not { } received || received < cutoff ||
                post.Body?.Content is not { } body)
                return null;

            using var topicResponse = await GetAsync(new Uri(graph, conversationPath + "?$select=id,topic"), token, ct);
            topicResponse.EnsureSuccessStatusCode();
            var conversation = await topicResponse.Content.ReadFromJsonAsync<Conversation>(cancellationToken: ct);
            if (conversation?.Id != conversationId)
                return null;

            var previousMessages = await ReadPreviousMessagesAsync(postsPath, received, token, ct);
            if (FindClassificationToken() == token)
                return (conversation.Topic ?? "(Sin asunto)", body, previousMessages);
            return null;
        }
        return null;
    }

    private async Task<string[]> ReadPreviousMessagesAsync(string postsPath, DateTimeOffset received, string token,
        CancellationToken ct)
    {
        var posts = await ReadPagesAsync<Post>(new Uri(graph, postsPath + "?$select=id,receivedDateTime"), token, ct);
        var previous = posts.Where(post => post.ReceivedDateTime < received && !string.IsNullOrEmpty(post.Id))
            .OrderByDescending(post => post.ReceivedDateTime)
            .ThenBy(post => post.Id, StringComparer.Ordinal)
            .Take(3)
            .Reverse();
        var context = new List<string>(3);
        foreach (var candidate in previous)
        {
            var post = await ReadPostAsync(postsPath, candidate.Id, token, ct);
            if (post?.Id == candidate.Id && post.ReceivedDateTime < received && post.Body?.Content is { } body &&
                !string.IsNullOrWhiteSpace(body))
                context.Add(body.Length <= 4000 ? body : body[..4000]);
        }
        return context.ToArray();
    }

    private async Task<Post?> ReadPostAsync(string postsPath, string id, string token, CancellationToken ct)
    {
        var url = new Uri(graph, postsPath + "/" + Uri.EscapeDataString(id) + "?$select=id,receivedDateTime,body");
        using var response = await GetAsync(url, token, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Post>(cancellationToken: ct);
    }

    private string? FindClassificationToken() =>
        cache.Get<string>(ClassificationSessionKey) is { } session ? cache.Get<string>(CacheKey(session)) : null;

    internal async Task<bool> IsTenantMemberAsync(ClaimsPrincipal? user, Guid tenant, string token,
        CancellationToken ct)
    {
        if (user?.FindFirst("tid")?.Value != tenant.ToString("D") ||
            !Guid.TryParse(user.FindFirst("oid")?.Value, out var userId))
            return false;

        using var response = await GetAsync(new Uri(graph, "me?$select=id,userType"), token, ct);
        if (!response.IsSuccessStatusCode)
            return false;

        var profile = await response.Content.ReadFromJsonAsync<UserProfile>(cancellationToken: ct);
        return profile is { UserType: "Member" } && Guid.TryParse(profile.Id, out var profileId) && profileId == userId;
    }

    internal void StoreSession(ClaimsPrincipal principal, string token)
    {
        var session = Guid.NewGuid().ToString("N");
        cache.Set(CacheKey(session), token, TimeSpan.FromMinutes(25));
        ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(SessionClaim, session));
    }

    internal bool HasSession(ClaimsPrincipal? principal) => FindToken(principal) is not null;

    internal void EndSession(ClaimsPrincipal? principal)
    {
        if (principal?.FindFirst(SessionClaim)?.Value is { } session)
            cache.Remove(CacheKey(session));
    }

    internal async Task<IResult> ListAsync(ClaimsPrincipal user, string? next, CancellationToken ct)
    {
        var token = FindToken(user);
        if (token is null)
            return Results.Unauthorized();

        if (trackingStartedAt is not { } startTime)
            return Results.NotFound();

        var start = new Uri(graph, groupPath + "/conversations?$select=id,topic,lastDeliveredDateTime");
        if (!TryPageUrl(start, next, out var url))
            return Results.BadRequest();

        // Graph v1.0 does not document range filtering on the conversation timestamp.
        var seen = new HashSet<Uri>();
        for (var pageIndex = 0; pageIndex < 4 && seen.Add(url); pageIndex++)
        {
            using var response = await GetAsync(url, token, ct);
            if (!response.IsSuccessStatusCode)
                return GraphError(response.StatusCode);

            if (classification is not null && user.FindFirst(SessionClaim)?.Value is { } session)
                cache.Set(ClassificationSessionKey, session, TimeSpan.FromMinutes(25));

            var page = await response.Content.ReadFromJsonAsync<Page<Conversation>>(cancellationToken: ct);
            var items = (page?.Value ?? [])
                .Where(conversation => conversation.LastDeliveredDateTime >= startTime)
                .OrderByDescending(conversation => conversation.LastDeliveredDateTime)
                .ToArray();
            var continuation = page?.NextLink is { Length: > 0 } link &&
                TryPageUrl(start, link, out var nextPage) && !seen.Contains(nextPage) ? nextPage : null;
            var mailboxId = Guid.Empty;
            if (classification is not null && Guid.TryParse(configuration["Outlook:GroupId"], out mailboxId))
            {
                try
                {
                    foreach (var conversation in items)
                        await EnqueuePostsAsync(mailboxId, conversation, startTime, token, ct);
                }
                catch (HttpRequestException error) when (error.StatusCode.HasValue)
                {
                    return GraphError(error.StatusCode.Value);
                }
            }

            if (items.Length > 0 || continuation is null || pageIndex == 3)
            {
                var groupResults = classification is not null && mailboxId != Guid.Empty
                    ? await classification.ReadGroupResultsAsync(mailboxId, items.Select(item => item.Id).ToArray(), ct)
                    : null;
                return Results.Ok(new
                {
                    items = items.Select(item => item with { Classifications = groupResults?.GetValueOrDefault(item.Id) }),
                    next = continuation?.AbsoluteUri
                });
            }

            url = continuation;
        }
        return Results.Ok(new { items = Array.Empty<Conversation>(), next = (string?)null });
    }

    internal async Task<IResult> ReadAsync(ClaimsPrincipal user, string conversationId, CancellationToken ct)
    {
        var token = FindToken(user);
        if (token is null)
            return Results.Unauthorized();

        if (trackingStartedAt is not { } startTime)
            return Results.NotFound();

        var threadsUrl = new Uri(graph, groupPath + "/conversations/" +
            Uri.EscapeDataString(conversationId) + "/threads?$select=id");
        try
        {
            var threads = await ReadPagesAsync<Thread>(threadsUrl, token, ct);
            var posts = new List<Post>();
            foreach (var thread in threads)
            {
                var postsUrl = new Uri(graph, groupPath + "/threads/" +
                    Uri.EscapeDataString(thread.Id) + "/posts?$select=id,from,receivedDateTime,body");
                posts.AddRange(await ReadPagesAsync<Post>(postsUrl, token, ct));
            }

            var recent = posts.Where(post => post.ReceivedDateTime >= startTime)
                .OrderBy(post => post.ReceivedDateTime).ToArray();
            var results = classification is not null && Guid.TryParse(configuration["Outlook:GroupId"], out var mailboxId)
                ? await classification.ReadResultsAsync(mailboxId, "shared", recent.Select(post => post.Id).ToArray(), ct)
                : null;
            return Results.Ok(recent.Select(post =>
                post with { Classification = results?.GetValueOrDefault(post.Id) }));
        }
        catch (HttpRequestException error) when (error.StatusCode.HasValue)
        {
            return GraphError(error.StatusCode.Value);
        }
    }

    private async Task EnqueuePostsAsync(Guid mailboxId, Conversation conversation, DateTimeOffset cutoff,
        string token, CancellationToken ct)
    {
        var cacheKey = $"classification:{mailboxId:D}:{conversation.Id}";
        if (cache.TryGetValue<DateTimeOffset?>(cacheKey, out var indexedAt) &&
            indexedAt >= conversation.LastDeliveredDateTime)
            return;

        var threadsUrl = new Uri(graph, groupPath + "/conversations/" +
            Uri.EscapeDataString(conversation.Id) + "/threads?$select=id");
        var threads = await ReadPagesAsync<Thread>(threadsUrl, token, ct);
        foreach (var thread in threads)
        {
            var postsUrl = new Uri(graph, groupPath + "/threads/" +
                Uri.EscapeDataString(thread.Id) + "/posts?$select=id,receivedDateTime");
            var posts = await ReadPagesAsync<Post>(postsUrl, token, ct);
            foreach (var post in posts.Where(post => post.ReceivedDateTime >= cutoff && !string.IsNullOrEmpty(post.Id)))
                await classification!.EnqueueAsync(mailboxId, post.Id, conversation.Id, ct);
        }

        cache.Set(cacheKey, conversation.LastDeliveredDateTime, TimeSpan.FromMinutes(10));
    }

    private async Task<List<T>> ReadPagesAsync<T>(Uri start, string token, CancellationToken ct)
    {
        Uri? url = start;
        var items = new List<T>();
        var seen = new HashSet<Uri>();
        while (url is not null)
        {
            if (!seen.Add(url) || seen.Count > 20)
                throw new HttpRequestException("La conversación supera el límite de lectura.",
                    null, HttpStatusCode.BadGateway);

            using var response = await GetAsync(url, token, ct);
            response.EnsureSuccessStatusCode();
            var page = await response.Content.ReadFromJsonAsync<Page<T>>(cancellationToken: ct);
            items.AddRange(page?.Value ?? []);
            url = page?.NextLink is { } next && TryPageUrl(start, next, out var continuation) ? continuation : null;
        }

        return items;
    }

    private async Task<HttpResponseMessage> GetAsync(Uri url, string token, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await clients.CreateClient("OutlookGraph").SendAsync(request, ct);
    }

    private static bool TryPageUrl(Uri start, string? next, out Uri url)
    {
        url = start;
        if (string.IsNullOrEmpty(next))
            return true;
        if (!Uri.TryCreate(next, UriKind.Absolute, out var page) || page.UserInfo.Length != 0 ||
            page.Fragment.Length != 0 || page.GetLeftPart(UriPartial.Path) != start.GetLeftPart(UriPartial.Path))
            return false;
        url = page;
        return true;
    }

    private string? FindToken(ClaimsPrincipal? user) =>
        user?.FindFirst(SessionClaim)?.Value is { } key ? cache.Get<string>(CacheKey(key)) : null;

    private static string CacheKey(string key) => "outlook-group-token:" + key;

    private static IResult GraphError(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized => Results.Unauthorized(),
        HttpStatusCode.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
        HttpStatusCode.NotFound => Results.NotFound(),
        _ => Results.StatusCode(StatusCodes.Status502BadGateway)
    };

    private sealed record UserProfile(string Id, string? UserType);
    private sealed record Page<T>(T[]? Value, [property: JsonPropertyName("@odata.nextLink")] string? NextLink);
    private sealed record Conversation(string Id, string? Topic, DateTimeOffset? LastDeliveredDateTime)
    {
        public OutlookClassificationResult[]? Classifications { get; init; }
    }
    private sealed record Thread(string Id);
    private sealed record Post(string Id, Author? From, DateTimeOffset? ReceivedDateTime, Body? Body)
    {
        public OutlookClassificationResult? Classification { get; init; }
    }
    private sealed record Author(EmailAddress? EmailAddress);
    private sealed record EmailAddress(string? Name, string? Address);
    private sealed record Body(string? ContentType, string? Content);
}
