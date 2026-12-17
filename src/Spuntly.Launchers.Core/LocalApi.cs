using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Spuntly.Launchers;

/// <summary>A note as Spuntly's local API returns it (only the fields used here).</summary>
public sealed class ApiNote
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    [JsonPropertyName("urgent")] public bool Urgent { get; set; }
    [JsonPropertyName("done")] public bool Done { get; set; }
    [JsonPropertyName("archived")] public bool Archived { get; set; }
    [JsonPropertyName("dueAt")] public long? DueAt { get; set; }
    [JsonPropertyName("reminderAt")] public long? ReminderAt { get; set; }
    [JsonPropertyName("updatedAt")] public long UpdatedAt { get; set; }
}

[JsonSerializable(typeof(List<ApiNote>))]
[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
internal partial class ApiJson : JsonSerializerContext
{
}

public enum SearchStatus
{
    /// <summary>No token set: search is not set up.</summary>
    NotConfigured,
    /// <summary>Nothing listens on the port: Spuntly closed or access off.</summary>
    Off,
    /// <summary>Spuntly answered 401: the token changed.</summary>
    BadToken,
    /// <summary>Anything else (timeout, unexpected answer).</summary>
    Error,
    Ok,
}

public sealed record SearchOutcome(SearchStatus Status, IReadOnlyList<ApiNote> Notes)
{
    public static SearchOutcome Of(SearchStatus s) => new(s, Array.Empty<ApiNote>());
}

/// <summary>
/// Client of Spuntly's local API (Settings › Integrations › «Turn on access
/// for other programs»). It only ever connects to 127.0.0.1: the address is
/// built here from the port number and cannot be changed to another host.
/// </summary>
public sealed partial class LocalApi : IDisposable
{
    public const int DefaultPort = 47321;
    public static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(1500);

    private readonly HttpClient _http;

    public LocalApi(HttpMessageHandler? handler = null)
    {
        _http = handler is null
            ? new HttpClient(new SocketsHttpHandler { UseProxy = false, UseCookies = false, AllowAutoRedirect = false })
            : new HttpClient(handler);
        _http.Timeout = Timeout;
    }

    public static bool ValidPort(int port) => port is >= 1024 and <= 65535;

    public static Uri SearchUri(int port, string query, int limit) =>
        new($"http://127.0.0.1:{port}/v1/notes?q={Uri.EscapeDataString(query)}&limit={limit}");

    public async Task<SearchOutcome> SearchAsync(int port, string? token, string query, int limit, CancellationToken ct)
    {
        token = token?.Trim();
        if (string.IsNullOrEmpty(token) || !ValidPort(port))
        {
            return SearchOutcome.Of(SearchStatus.NotConfigured);
        }
        query = query.Trim();
        if (query.Length == 0)
        {
            return new SearchOutcome(SearchStatus.Ok, Array.Empty<ApiNote>());
        }
        using var req = new HttpRequestMessage(HttpMethod.Get, SearchUri(port, query, Math.Clamp(limit, 1, 50)));
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        try
        {
            using var res = await _http.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(false);
            if (res.StatusCode == HttpStatusCode.Unauthorized)
            {
                return SearchOutcome.Of(SearchStatus.BadToken);
            }
            if (!res.IsSuccessStatusCode)
            {
                return SearchOutcome.Of(SearchStatus.Error);
            }
            var body = await res.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            var notes = await JsonSerializer.DeserializeAsync(body, ApiJson.Default.ListApiNote, ct).ConfigureAwait(false);
            return new SearchOutcome(SearchStatus.Ok, notes ?? new List<ApiNote>());
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException e) when (e.HttpRequestError == HttpRequestError.ConnectionError)
        {
            return SearchOutcome.Of(SearchStatus.Off);
        }
        catch (Exception)
        {
            return SearchOutcome.Of(SearchStatus.Error);
        }
    }

    public void Dispose() => _http.Dispose();
}
