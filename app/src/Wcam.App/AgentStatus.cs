using System.Globalization;
using System.Text.Json;

namespace Wcam.App;

internal enum Facing
{
    None,
    User,
    Environment,
}

internal sealed record Controls(bool Frozen, bool CameraOff, bool Mirror, Facing Facing);

internal sealed record VideoMetrics(int Width, int Height, double FramesPerSecond, int? BitrateKbps, string? Codec);

internal sealed record AgentStatus(
    bool CameraActive,
    string? CameraSource,
    string? SessionState,
    Controls Controls,
    bool VideoActive,
    bool TimelineHasClips)
{
    public const string LiveState = "live";
    public const string ConfirmingState = "awaiting_confirmation";
    public const string PhoneSource = "phone";
    public const string LastFrameSource = "last_frame";

    public static readonly AgentStatus Unknown =
        new(false, null, null, new Controls(false, false, false, Facing.None), false, false);

    public DateTimeOffset? PairingExpiresAt { get; init; }

    public string? CameraProblem { get; init; }

    public string? DeviceName { get; init; }

    public string? ConfirmationCode { get; init; }

    public bool PcConfirmed { get; init; }

    public VideoMetrics? Video { get; init; }

    public double? CpuPercent { get; init; }

    public IReadOnlyList<LibraryVideo> Library { get; init; } = [];

    public IReadOnlyList<TimelineClip> Clips { get; init; } = [];

    public double? PositionSeconds { get; init; }

    public DateTimeOffset? SessionStartedAt { get; init; }

    public string? SelectedFormat { get; init; }

    public IReadOnlyList<string> AvailableFormats { get; init; } = [];

    public bool FormatPending { get; init; }

    public bool HasSession => SessionState is not null;

    public bool Live => SessionState == LiveState;

    public bool ShowsLastFrame => CameraSource == LastFrameSource;

    public bool Confirming => SessionState == ConfirmingState;

    public static AgentStatus Parse(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        JsonElement camera = Child(root, "virtualCamera");
        JsonElement session = Child(root, "session");
        JsonElement controls = Child(root, "controls");
        JsonElement video = Child(root, "videoSource");
        JsonElement timeline = Child(video, "timeline");
        JsonElement clips = Child(timeline, "clips");
        return new AgentStatus(
            String(camera, "state") == "active",
            String(camera, "source"),
            String(session, "state"),
            new Controls(
                Boolean(controls, "frozen"),
                Boolean(controls, "cameraOff"),
                Boolean(controls, "mirror"),
                ParseFacing(String(controls, "facing"))),
            Boolean(video, "active"),
            clips.ValueKind == JsonValueKind.Array && clips.GetArrayLength() > 0)
        {
            PairingExpiresAt = Time(Child(root, "pairing"), "expiresAt"),
            CameraProblem = String(camera, "reason"),
            DeviceName = String(session, "deviceName"),
            ConfirmationCode = String(session, "confirmationCode"),
            PcConfirmed = Boolean(Child(session, "confirmations"), "pc"),
            Video = ParseVideo(Child(session, "video")),
            CpuPercent = Number(Child(root, "process"), "cpuPercent"),
            Library = Items(Child(video, "videos"), ParseLibraryVideo),
            Clips = Items(clips, ParseClip),
            PositionSeconds = Number(video, "positionSeconds"),
            SessionStartedAt = Time(session, "startedAt"),
            SelectedFormat = String(Child(root, "videoFormat"), "selected"),
            AvailableFormats = Items(Child(Child(root, "videoFormat"), "available"), item => item.GetString()),
            FormatPending = Boolean(Child(root, "videoFormat"), "pending"),
        };
    }

    private static VideoMetrics? ParseVideo(JsonElement video)
    {
        double? width = Number(video, "width");
        double? height = Number(video, "height");
        double? fps = Number(video, "fps");
        if (width is null || height is null || fps is null)
        {
            return null;
        }
        double? bitrate = Number(video, "bitrateKbps");
        return new VideoMetrics(
            (int)width,
            (int)height,
            fps.Value,
            bitrate is null ? null : (int)bitrate,
            String(video, "codec"));
    }

    private static LibraryVideo? ParseLibraryVideo(JsonElement video)
    {
        string? id = String(video, "id");
        double? duration = Number(video, "durationSeconds");
        if (id is null || duration is null)
        {
            return null;
        }
        return new LibraryVideo(
            id,
            String(video, "name") ?? id,
            duration.Value,
            (int)(Number(video, "filmstripFrames") ?? 0),
            (int)(Number(video, "width") ?? 0),
            (int)(Number(video, "height") ?? 0));
    }

    private static TimelineClip? ParseClip(JsonElement clip)
    {
        string? id = String(clip, "id");
        string? videoId = String(clip, "videoId");
        double? inSeconds = Number(clip, "inSeconds");
        double? outSeconds = Number(clip, "outSeconds");
        if (id is null || videoId is null || inSeconds is null || outSeconds is null)
        {
            return null;
        }
        return new TimelineClip(id, videoId, inSeconds.Value, outSeconds.Value);
    }

    private static IReadOnlyList<T> Items<T>(JsonElement array, Func<JsonElement, T?> parse)
        where T : class
    {
        if (array.ValueKind != JsonValueKind.Array)
        {
            return [];
        }
        List<T> items = array.EnumerateArray().Select(parse).OfType<T>().ToList();
        if (items.Count == 0)
        {
            return [];
        }
        return items;
    }

    private static Facing ParseFacing(string? facing) => facing switch
    {
        "user" => Facing.User,
        "environment" => Facing.Environment,
        _ => Facing.None,
    };

    private static JsonElement Child(JsonElement parent, string name) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out JsonElement child) ? child : default;

    private static string? String(JsonElement parent, string name)
    {
        JsonElement value = Child(parent, name);
        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static bool Boolean(JsonElement parent, string name) => Child(parent, name).ValueKind == JsonValueKind.True;

    private static double? Number(JsonElement parent, string name)
    {
        JsonElement value = Child(parent, name);
        return value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;
    }

    private static DateTimeOffset? Time(JsonElement parent, string name) =>
        DateTimeOffset.TryParse(
            String(parent, name),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out DateTimeOffset time)
            ? time
            : null;
}
