using System.Buffers;
using System.Text;
using System.Text.Json;

namespace Wcam.App;

internal sealed record LibraryVideo(
    string Id,
    string Name,
    double DurationSeconds,
    int FilmstripFrames,
    int Width,
    int Height);

internal sealed record TimelineClip(string Id, string VideoId, double InSeconds, double OutSeconds)
{
    public double Length => OutSeconds - InSeconds;
}

internal readonly record struct ClipPlace(int Index, double OffsetSeconds);

internal static class Timeline
{
    public const double MinimumClipSeconds = 0.5;
    public const int MaximumClips = 50;
    private const double MillisecondsPerSecond = 1000;
    private static readonly double[] RulerStepsSeconds = [1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 900, 1800, 3600];

    public static double Length(IReadOnlyList<TimelineClip> clips) => clips.Sum(clip => clip.Length);

    public static IReadOnlyList<double> Starts(IReadOnlyList<TimelineClip> clips)
    {
        var starts = new List<double>(clips.Count);
        double start = 0;
        foreach (TimelineClip clip in clips)
        {
            starts.Add(start);
            start += clip.Length;
        }
        return starts;
    }

    public static ClipPlace? ClipAt(IReadOnlyList<TimelineClip> clips, double seconds)
    {
        if (seconds < 0)
        {
            return null;
        }
        double start = 0;
        for (int index = 0; index < clips.Count; index++)
        {
            double end = start + clips[index].Length;
            if (seconds < end)
            {
                return new ClipPlace(index, seconds - start);
            }
            start = end;
        }
        return null;
    }

    public static IReadOnlyList<TimelineClip> Move(IReadOnlyList<TimelineClip> clips, int from, int to)
    {
        int target = Math.Clamp(to, 0, Math.Max(clips.Count - 1, 0));
        if (from < 0 || from >= clips.Count || target == from)
        {
            return clips;
        }
        var moved = clips.ToList();
        TimelineClip clip = moved[from];
        moved.RemoveAt(from);
        moved.Insert(target, clip);
        return moved;
    }

    public static IReadOnlyList<TimelineClip> Insert(
        IReadOnlyList<TimelineClip> clips,
        LibraryVideo video,
        int index,
        string id)
    {
        if (clips.Count >= MaximumClips || video.DurationSeconds < MinimumClipSeconds)
        {
            return clips;
        }
        var inserted = clips.ToList();
        inserted.Insert(Math.Clamp(index, 0, clips.Count), new TimelineClip(id, video.Id, 0, Rounded(video.DurationSeconds)));
        return inserted;
    }

    public static IReadOnlyList<TimelineClip> TrimStart(IReadOnlyList<TimelineClip> clips, int index, double inSeconds) =>
        Replace(clips, index, clip => clip with
        {
            InSeconds = Rounded(Math.Min(Math.Max(0, inSeconds), clip.OutSeconds - MinimumClipSeconds)),
        });

    public static IReadOnlyList<TimelineClip> TrimEnd(
        IReadOnlyList<TimelineClip> clips,
        int index,
        double outSeconds,
        double videoDuration) =>
        Replace(clips, index, clip => clip with
        {
            OutSeconds = Rounded(Math.Max(Math.Min(videoDuration, outSeconds), clip.InSeconds + MinimumClipSeconds)),
        });

    public static IReadOnlyList<TimelineClip> SplitAt(IReadOnlyList<TimelineClip> clips, double seconds, string id)
    {
        if (ClipAt(clips, seconds) is not { } place || clips.Count >= MaximumClips)
        {
            return clips;
        }
        TimelineClip clip = clips[place.Index];
        double cut = Rounded(clip.InSeconds + place.OffsetSeconds);
        if (cut - clip.InSeconds < MinimumClipSeconds || clip.OutSeconds - cut < MinimumClipSeconds)
        {
            return clips;
        }
        var split = clips.ToList();
        split[place.Index] = clip with { OutSeconds = cut };
        split.Insert(place.Index + 1, clip with { Id = id, InSeconds = cut });
        return split;
    }

    public static IReadOnlyList<TimelineClip> Delete(IReadOnlyList<TimelineClip> clips, int index) =>
        clips.Where((_, position) => position != index).ToList();

    public static bool InUse(IReadOnlyList<TimelineClip> clips, string videoId) =>
        clips.Any(clip => clip.VideoId == videoId);

    public static int ReorderTarget(IReadOnlyList<TimelineClip> clips, int from, double centerSeconds)
    {
        IReadOnlyList<double> starts = Starts(clips);
        return clips.Where((clip, index) => index != from && starts[index] + clip.Length / 2 < centerSeconds).Count();
    }

    public static bool Same(IReadOnlyList<TimelineClip> first, IReadOnlyList<TimelineClip> second) =>
        first.SequenceEqual(second);

    public static double RulerStep(double pixelsPerSecond, double minimumGapPixels)
    {
        foreach (double step in RulerStepsSeconds)
        {
            if (step * pixelsPerSecond >= minimumGapPixels)
            {
                return step;
            }
        }
        return RulerStepsSeconds[^1];
    }

    public static int FilmstripFrame(LibraryVideo video, double seconds)
    {
        if (video.DurationSeconds <= 0 || video.FilmstripFrames <= 0)
        {
            return 0;
        }
        int frame = (int)Math.Floor(seconds / video.DurationSeconds * video.FilmstripFrames);
        return Math.Clamp(frame, 0, video.FilmstripFrames - 1);
    }

    public static string? Neighbor(IReadOnlyList<TimelineClip> clips, string? selectedId, int step)
    {
        if (clips.Count == 0)
        {
            return null;
        }
        int index = clips.ToList().FindIndex(clip => clip.Id == selectedId);
        if (index < 0)
        {
            return clips[step < 0 ? clips.Count - 1 : 0].Id;
        }
        return clips[Math.Clamp(index + step, 0, clips.Count - 1)].Id;
    }

    public static string Clock(double seconds)
    {
        int whole = (int)Math.Floor(Math.Max(0, seconds));
        return $"{whole / 60}:{whole % 60:00}";
    }

    public static string ToJson(IReadOnlyList<TimelineClip> clips)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteStartArray("clips");
            foreach (TimelineClip clip in clips)
            {
                writer.WriteStartObject();
                writer.WriteString("id", clip.Id);
                writer.WriteString("videoId", clip.VideoId);
                writer.WriteNumber("inSeconds", clip.InSeconds);
                writer.WriteNumber("outSeconds", clip.OutSeconds);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static IReadOnlyList<TimelineClip> Replace(
        IReadOnlyList<TimelineClip> clips,
        int index,
        Func<TimelineClip, TimelineClip> change) =>
        clips.Select((clip, position) => position == index ? change(clip) : clip).ToList();

    private static double Rounded(double seconds) =>
        Math.Round(seconds * MillisecondsPerSecond) / MillisecondsPerSecond;
}
