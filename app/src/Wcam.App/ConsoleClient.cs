using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Wcam.App;

internal sealed class ConsoleClient : IHealthProbe, IDisposable
{
    public const int DefaultPort = 8080;
    private const string PortVariable = "WCAM_CONSOLE_PORT";
    private const string StatusEvent = "event: status";
    private const string DataPrefix = "data: ";
    private const string NetworkError = "network_error";
    private const string UnknownError = "unknown";
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(1);

    private readonly HttpClient _http;
    private readonly HttpClient _events;

    public ConsoleClient()
    {
        BaseAddress = new Uri($"http://127.0.0.1:{Port()}/");
        _http = new HttpClient { BaseAddress = BaseAddress, Timeout = RequestTimeout };
        _events = new HttpClient { BaseAddress = BaseAddress, Timeout = Timeout.InfiniteTimeSpan };
    }

    public Uri BaseAddress { get; }

    public async Task<bool> IsHealthyAsync(CancellationToken cancellation)
    {
        using HttpResponseMessage response = await _http.GetAsync("api/health", cancellation);
        return response.IsSuccessStatusCode;
    }

    public async Task WatchStatusAsync(Action<AgentStatus> changed, CancellationToken cancellation)
    {
        while (!cancellation.IsCancellationRequested)
        {
            try
            {
                await ReadEventsAsync(changed, cancellation);
            }
            catch (Exception exception) when (exception is HttpRequestException or IOException)
            {
                changed(AgentStatus.Unknown);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (!await DelayAsync(cancellation))
            {
                return;
            }
        }
    }

    public Task ChangeControlsAsync(string field, string jsonValue) =>
        SendAsync(HttpMethod.Patch, "api/controls", ControlsPatch.Body(field, jsonValue));

    public Task ToggleMirrorAsync(bool mirrored) =>
        SendAsync(HttpMethod.Patch, "api/controls", ControlsPatch.ToggleMirror(mirrored));

    public async Task ChooseCameraAsync(Facing facing, bool videoActive)
    {
        if (videoActive)
        {
            await SetVideoSourceAsync(false);
        }
        await ChangeControlsAsync("facing", facing == Facing.User ? "\"user\"" : "\"environment\"");
    }

    public Task<string?> SetVideoSourceAsync(bool active) =>
        RequestAsync(HttpMethod.Put, "api/video-source", $"{{\"active\":{Json(active)}}}");

    public Task<string?> ChangeVideoFormatAsync(string format) =>
        RequestAsync(HttpMethod.Put, "api/video-format", $"{{\"format\":{JsonSerializer.Serialize(format, ClientJson.Default.String)}}}");

    public Task<string?> ChangeTimelineAsync(IReadOnlyList<TimelineClip> clips) =>
        RequestAsync(HttpMethod.Put, "api/timeline", Timeline.ToJson(clips));

    public Task<string?> SeekAsync(double seconds) => RequestAsync(
        HttpMethod.Put,
        "api/video-source/position",
        $"{{\"seconds\":{seconds.ToString("0.###", CultureInfo.InvariantCulture)}}}");

    public async Task<byte[]?> FilmstripAsync(string videoId, CancellationToken cancellation)
    {
        try
        {
            using HttpResponseMessage response = await _events.GetAsync(
                $"api/videos/{Uri.EscapeDataString(videoId)}/filmstrip", cancellation);
            return response.IsSuccessStatusCode ? await response.Content.ReadAsByteArrayAsync(cancellation) : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    public async Task<VideoUploadResult> UploadVideoAsync(
        string path,
        Action<double> progress,
        CancellationToken cancellation)
    {
        try
        {
            await using FileStream file = File.OpenRead(path);
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/videos")
            {
                Content = new ProgressContent(file, progress),
            };
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            request.Headers.Add("X-File-Name", Uri.EscapeDataString(Path.GetFileName(path)));
            using HttpResponseMessage response = await _events.SendAsync(request, cancellation);
            string body = await response.Content.ReadAsStringAsync(cancellation);
            return response.IsSuccessStatusCode
                ? new VideoUploadResult(ParseVideo(body), null)
                : new VideoUploadResult(null, ErrorCode(body));
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            return new VideoUploadResult(null, NetworkError);
        }
    }

    public Task ClearLastFrameAsync() => SendAsync(HttpMethod.Delete, "api/virtual-camera/last-frame", null);

    public Task DisconnectAsync() => SendAsync(HttpMethod.Delete, "api/sessions/current", null);

    public Task ConfirmAsync() => SendAsync(HttpMethod.Post, "api/sessions/current/confirm", null);

    public Task RejectAsync() => SendAsync(HttpMethod.Post, "api/sessions/current/reject", null);

    public async Task<Pairing?> OpenPairingAsync(CancellationToken cancellation)
    {
        try
        {
            using HttpResponseMessage response = await _http.PostAsync("api/pairing", null, cancellation);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }
            return Pairing.Parse(await response.Content.ReadAsStringAsync(cancellation));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    public static string Json(bool value) => value ? "true" : "false";

    public void Dispose()
    {
        _http.Dispose();
        _events.Dispose();
    }

    private async Task ReadEventsAsync(Action<AgentStatus> changed, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/events");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        using HttpResponseMessage response =
            await _events.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation);
        response.EnsureSuccessStatusCode();
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(cancellation));
        bool statusEvent = false;
        while (await reader.ReadLineAsync(cancellation) is { } line)
        {
            if (line.StartsWith("event:", StringComparison.Ordinal))
            {
                statusEvent = line == StatusEvent;
            }
            else if (statusEvent && line.StartsWith(DataPrefix, StringComparison.Ordinal))
            {
                changed(AgentStatus.Parse(line[DataPrefix.Length..]));
            }
        }
    }

    private Task SendAsync(HttpMethod method, string path, string? json) => RequestAsync(method, path, json);

    private async Task<string?> RequestAsync(HttpMethod method, string path, string? json)
    {
        using var request = new HttpRequestMessage(method, path);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        try
        {
            using HttpResponseMessage response = await _http.SendAsync(request);
            return response.IsSuccessStatusCode ? null : ErrorCode(await response.Content.ReadAsStringAsync());
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return NetworkError;
        }
    }

    private static string ErrorCode(string body)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.TryGetProperty("error", out JsonElement error)
                && error.TryGetProperty("code", out JsonElement code)
                && code.GetString() is { } value
                    ? value
                    : UnknownError;
        }
        catch (JsonException)
        {
            return UnknownError;
        }
    }

    private static LibraryVideo? ParseVideo(string body) =>
        AgentStatus.Parse($"{{\"videoSource\":{{\"videos\":[{body}]}}}}").Library.FirstOrDefault();

    private static async Task<bool> DelayAsync(CancellationToken cancellation)
    {
        try
        {
            await Task.Delay(ReconnectDelay, cancellation);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private static int Port() =>
        int.TryParse(Environment.GetEnvironmentVariable(PortVariable), out int port) ? port : DefaultPort;
}

internal sealed record VideoUploadResult(LibraryVideo? Video, string? ErrorCode);

[System.Text.Json.Serialization.JsonSerializable(typeof(string))]
internal sealed partial class ClientJson : System.Text.Json.Serialization.JsonSerializerContext;
