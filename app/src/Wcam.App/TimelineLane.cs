using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Wcam.App;

internal sealed record PendingUpload(string Name, double Fraction);

internal sealed class TimelineLane : Control
{
    public const double RulerHeight = 18;
    public const double ClipTop = RulerHeight + 6;
    public const double ClipHeight = 44;
    public const double LaneHeight = ClipTop + ClipHeight;
    private const double ClipGap = 2;
    private const double MinimumClipWidth = 24;
    private const double HandleWidth = 8;
    private const double ClipRadius = 6;
    private const double LabelInset = 6;
    private const double LabelHeight = 20;
    private const double MinimumTitleWidth = 24;
    private const double MinorTickHeight = 5;
    private const double LabelGap = 72;
    private const double MinorTicksPerStep = 5;
    private const double PlayheadWidth = 2;
    private const double PlayheadHandle = 12;
    private const double PendingWidth = 120;
    private const double ProgressHeight = 3;
    private const double DragThreshold = 4;
    private const double TrailingSpace = 8;
    private static readonly IBrush Ink = Brushes.White;
    private static readonly IBrush Faint = new SolidColorBrush(Color.Parse("#949494"));
    private static readonly IBrush Muted = new SolidColorBrush(Color.Parse("#b4b4b4"));
    private static readonly IBrush Raised = new SolidColorBrush(Color.Parse("#2a2a2a"));
    private static readonly IBrush ClipGround = new SolidColorBrush(Color.Parse("#1c1c1c"));
    private static readonly IBrush Data = new SolidColorBrush(Color.Parse("#3ecf8e"));
    private static readonly IBrush Scrim = new SolidColorBrush(Color.Parse("#b8000000"));
    private static readonly IPen TickPen = new Pen(new SolidColorBrush(Color.Parse("#3a3a3a")), 1);
    private static readonly IPen RulePen = new Pen(new SolidColorBrush(Color.Parse("#222222")), 1);
    private static readonly IPen SelectionPen = new Pen(Brushes.White, 2);
    private static readonly Typeface LabelFace = new("avares://WCam/Assets/Fonts#Inter");
    private IReadOnlyList<TimelineClip> _clips = [];
    private IReadOnlyDictionary<string, LibraryVideo> _videos = new Dictionary<string, LibraryVideo>();
    private IReadOnlyDictionary<string, Bitmap> _filmstrips = new Dictionary<string, Bitmap>();
    private PendingUpload? _pending;
    private double _pixelsPerSecond = 8;
    private double _position;
    private string? _selectedId;
    private Drag _drag = Drag.None;
    private Point _pressPoint;
    private IReadOnlyList<TimelineClip> _dragClips = [];
    private int _dragIndex;
    private double _dragGrabSeconds;
    private TimelineLanePeer? _peer;

    public TimelineLane()
    {
        Height = LaneHeight;
        Focusable = true;
        ClipToBounds = false;
    }

    private enum Drag
    {
        None,
        Seek,
        Pressed,
        Move,
        TrimStart,
        TrimEnd,
    }

    public event Action<double>? SeekRequested;

    public event Action<IReadOnlyList<TimelineClip>>? ClipsEdited;

    public event Action<string?>? SelectionChanged;

    public event Action<double, double>? ZoomRequested;

    public double PixelsPerSecond => _pixelsPerSecond;

    internal IReadOnlyList<TimelineClip> Clips => _clips;

    internal string? SelectedId => _selectedId;

    public void Show(
        IReadOnlyList<TimelineClip> clips,
        IReadOnlyDictionary<string, LibraryVideo> videos,
        IReadOnlyDictionary<string, Bitmap> filmstrips,
        PendingUpload? pending)
    {
        if (_drag is Drag.Move or Drag.TrimStart or Drag.TrimEnd)
        {
            return;
        }
        _clips = clips;
        _videos = videos;
        _filmstrips = filmstrips;
        _pending = pending;
        UpdateWidth();
        InvalidateVisual();
        _peer?.ClipsChanged();
    }

    public void SetPosition(double seconds)
    {
        if (_drag == Drag.Seek)
        {
            return;
        }
        _position = seconds;
        InvalidateVisual();
    }

    public void SetZoom(double pixelsPerSecond)
    {
        _pixelsPerSecond = pixelsPerSecond;
        UpdateWidth();
        InvalidateVisual();
    }

    public void Select(string? clipId)
    {
        string? previous = _selectedId;
        _selectedId = clipId;
        InvalidateVisual();
        if (previous != clipId)
        {
            _peer?.SelectionMoved(previous, clipId);
        }
    }

    internal void SelectClip(string clipId)
    {
        Select(clipId);
        SelectionChanged?.Invoke(clipId);
    }

    internal string ClipName(string clipId)
    {
        TimelineClip? clip = _clips.FirstOrDefault(candidate => candidate.Id == clipId);
        if (clip is null)
        {
            return string.Empty;
        }
        string name = _videos.TryGetValue(clip.VideoId, out LibraryVideo? video) ? video.Name : string.Empty;
        return $"{name}, {Timeline.Clock(clip.Length)}";
    }

    internal Rect? ClipBounds(string clipId)
    {
        int index = _clips.ToList().FindIndex(clip => clip.Id == clipId);
        return index < 0 ? null : ClipRect(Timeline.Starts(_clips)[index], _clips[index].Length);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => _peer = new TimelineLanePeer(this);

    public double XOf(double seconds) => seconds * _pixelsPerSecond;

    public override void Render(DrawingContext context)
    {
        DrawRuler(context);
        IReadOnlyList<TimelineClip> clips = _drag is Drag.Move or Drag.TrimStart or Drag.TrimEnd ? _dragClips : _clips;
        IReadOnlyList<double> starts = Timeline.Starts(clips);
        for (int index = 0; index < clips.Count; index++)
        {
            DrawClip(context, clips[index], ClipRect(starts[index], clips[index].Length));
        }
        DrawPending(context, Timeline.Length(clips));
        DrawPlayhead(context);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }
        Focus();
        _pressPoint = e.GetPosition(this);
        _drag = StartDrag(_pressPoint);
        if (_drag == Drag.Seek)
        {
            SeekTo(_pressPoint.X);
        }
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Point point = e.GetPosition(this);
        if (_drag == Drag.None)
        {
            Cursor = HandleAt(point) is not null ? new Cursor(StandardCursorType.SizeWestEast) : Cursor.Default;
            return;
        }
        if (_drag == Drag.Pressed && Math.Abs(point.X - _pressPoint.X) >= DragThreshold)
        {
            _drag = Drag.Move;
        }
        switch (_drag)
        {
            case Drag.Seek:
                SeekTo(point.X);
                break;
            case Drag.Move:
                MoveTo(point.X);
                break;
            case Drag.TrimStart or Drag.TrimEnd:
                TrimTo(point.X);
                break;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        Drag finished = _drag;
        _drag = Drag.None;
        e.Pointer.Capture(null);
        if (finished == Drag.Seek)
        {
            SeekRequested?.Invoke(_position);
        }
        if (finished is Drag.Move or Drag.TrimStart or Drag.TrimEnd && !Timeline.Same(_dragClips, _clips))
        {
            _clips = _dragClips;
            ClipsEdited?.Invoke(_dragClips);
        }
        UpdateWidth();
        InvalidateVisual();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            base.OnPointerWheelChanged(e);
            return;
        }
        ZoomRequested?.Invoke(e.Delta.Y, e.GetPosition(this).X);
        e.Handled = true;
    }

    private Drag StartDrag(Point point)
    {
        if (point.Y < ClipTop || NearPlayhead(point))
        {
            return Drag.Seek;
        }
        (int Index, bool Start)? handle = HandleAt(point);
        if (handle is { } edge)
        {
            BeginEdit(edge.Index);
            return edge.Start ? Drag.TrimStart : Drag.TrimEnd;
        }
        int? index = ClipIndexAt(point.X);
        if (index is null)
        {
            return Drag.None;
        }
        BeginEdit(index.Value);
        _dragGrabSeconds = point.X / _pixelsPerSecond - Timeline.Starts(_clips)[index.Value];
        SelectClip(_clips[index.Value].Id);
        return Drag.Pressed;
    }

    private void BeginEdit(int index)
    {
        _dragClips = _clips;
        _dragIndex = index;
    }

    private void SeekTo(double x)
    {
        _position = Math.Clamp(x / _pixelsPerSecond, 0, Math.Max(Timeline.Length(_clips) - 0.001, 0));
        InvalidateVisual();
    }

    private void MoveTo(double x)
    {
        double center = x / _pixelsPerSecond - _dragGrabSeconds + _dragClips[_dragIndex].Length / 2;
        int target = Timeline.ReorderTarget(_dragClips, _dragIndex, center);
        if (target == _dragIndex)
        {
            return;
        }
        _dragClips = Timeline.Move(_dragClips, _dragIndex, target);
        _dragIndex = target;
        InvalidateVisual();
    }

    private void TrimTo(double x)
    {
        TimelineClip clip = _clips[_dragIndex];
        double start = Timeline.Starts(_clips)[_dragIndex];
        double seconds = x / _pixelsPerSecond;
        if (_drag == Drag.TrimStart)
        {
            _dragClips = Timeline.TrimStart(_clips, _dragIndex, clip.InSeconds + seconds - start);
        }
        else if (_videos.TryGetValue(clip.VideoId, out LibraryVideo? video))
        {
            _dragClips = Timeline.TrimEnd(_clips, _dragIndex, clip.InSeconds + seconds - start, video.DurationSeconds);
        }
        InvalidateVisual();
    }

    private bool NearPlayhead(Point point) =>
        _clips.Count > 0 && Math.Abs(point.X - XOf(_position)) <= PlayheadHandle / 2 && point.Y < ClipTop + PlayheadHandle;

    private (int Index, bool Start)? HandleAt(Point point)
    {
        int index = _clips.ToList().FindIndex(clip => clip.Id == _selectedId);
        if (index < 0 || point.Y < ClipTop || point.Y > ClipTop + ClipHeight)
        {
            return null;
        }
        Rect rect = ClipRect(Timeline.Starts(_clips)[index], _clips[index].Length);
        if (point.X >= rect.Left && point.X <= rect.Left + HandleWidth)
        {
            return (index, true);
        }
        if (point.X <= rect.Right && point.X >= rect.Right - HandleWidth)
        {
            return (index, false);
        }
        return null;
    }

    private int? ClipIndexAt(double x) => Timeline.ClipAt(_clips, x / _pixelsPerSecond)?.Index;

    private Rect ClipRect(double startSeconds, double lengthSeconds) => new(
        XOf(startSeconds),
        ClipTop,
        Math.Max(lengthSeconds * _pixelsPerSecond - ClipGap, MinimumClipWidth),
        ClipHeight);

    private void UpdateWidth()
    {
        double pending = _pending is null ? 0 : PendingWidth + ClipGap;
        MinWidth = XOf(Timeline.Length(_clips)) + pending + TrailingSpace;
    }

    private void DrawRuler(DrawingContext context)
    {
        double width = Bounds.Width;
        double step = Timeline.RulerStep(_pixelsPerSecond, LabelGap);
        double minor = step / MinorTicksPerStep;
        context.DrawLine(RulePen, new Point(0, RulerHeight - 0.5), new Point(width, RulerHeight - 0.5));
        for (int tick = 0; XOf(tick * minor) <= width; tick++)
        {
            double x = Math.Round(XOf(tick * minor)) + 0.5;
            bool major = tick % (int)MinorTicksPerStep == 0;
            double top = major ? 0 : RulerHeight - MinorTickHeight;
            context.DrawLine(TickPen, new Point(x, top), new Point(x, RulerHeight));
            if (major)
            {
                DrawText(context, Timeline.Clock(tick * minor), 10, Faint, new Point(x + 4, 2));
            }
        }
    }

    private void DrawClip(DrawingContext context, TimelineClip clip, Rect rect)
    {
        var shape = new RoundedRect(rect, ClipRadius);
        using (context.PushClip(shape))
        {
            context.FillRectangle(ClipGround, rect);
            DrawFilmstrip(context, clip, rect);
            DrawLabel(context, clip, rect);
            if (clip.Id == _selectedId)
            {
                context.FillRectangle(Ink, new Rect(rect.Left, rect.Top, HandleWidth, rect.Height));
                context.FillRectangle(Ink, new Rect(rect.Right - HandleWidth, rect.Top, HandleWidth, rect.Height));
            }
        }
        if (clip.Id == _selectedId)
        {
            context.DrawRectangle(null, SelectionPen, new RoundedRect(rect.Inflate(1), ClipRadius + 1));
        }
    }

    private void DrawFilmstrip(DrawingContext context, TimelineClip clip, Rect rect)
    {
        if (!_videos.TryGetValue(clip.VideoId, out LibraryVideo? video)
            || !_filmstrips.TryGetValue(clip.VideoId, out Bitmap? strip)
            || video.FilmstripFrames <= 0)
        {
            return;
        }
        double frameWidth = strip.PixelSize.Width / (double)video.FilmstripFrames;
        double tileWidth = ClipHeight * frameWidth / strip.PixelSize.Height;
        for (double x = rect.Left; x < rect.Right; x += tileWidth)
        {
            double seconds = clip.InSeconds + (x - rect.Left + tileWidth / 2) / _pixelsPerSecond;
            int frame = Timeline.FilmstripFrame(video, seconds);
            var source = new Rect(frame * frameWidth, 0, frameWidth, strip.PixelSize.Height);
            context.DrawImage(strip, source, new Rect(x, rect.Top, tileWidth, ClipHeight));
        }
    }

    private void DrawLabel(DrawingContext context, TimelineClip clip, Rect rect)
    {
        string name = _videos.TryGetValue(clip.VideoId, out LibraryVideo? video) ? video.Name : clip.VideoId;
        FormattedText title = Text(name, 12, Ink);
        FormattedText length = Text(Timeline.Clock(clip.Length), 12, Muted);
        double inset = clip.Id == _selectedId ? HandleWidth + LabelInset : LabelInset;
        double available = rect.Width - inset * 2;
        if (available <= LabelInset * 2)
        {
            return;
        }
        double room = available - LabelInset * 3 - length.Width;
        bool showLength = room >= MinimumTitleWidth;
        title.MaxTextWidth = Math.Max(showLength ? room : available - LabelInset * 2, 1);
        title.Trimming = TextTrimming.CharacterEllipsis;
        double content = title.WidthIncludingTrailingWhitespace + (showLength ? LabelInset + length.Width : 0);
        var label = new Rect(rect.Left + inset, rect.Top + LabelInset, Math.Min(content + LabelInset * 2, available), LabelHeight);
        context.FillRectangle(Scrim, label, 4);
        double top = label.Top + (LabelHeight - title.Height) / 2;
        context.DrawText(title, new Point(label.Left + LabelInset, top));
        if (showLength)
        {
            context.DrawText(length, new Point(label.Left + LabelInset * 2 + title.WidthIncludingTrailingWhitespace, top));
        }
    }

    private void DrawPending(DrawingContext context, double length)
    {
        if (_pending is null)
        {
            return;
        }
        var rect = new Rect(XOf(length), ClipTop, PendingWidth, ClipHeight);
        using (context.PushClip(new RoundedRect(rect, ClipRadius)))
        {
            context.FillRectangle(Raised, rect);
            context.FillRectangle(Data, new Rect(rect.Left, rect.Bottom - ProgressHeight, rect.Width * _pending.Fraction, ProgressHeight));
            using (context.PushClip(rect.Deflate(4)))
            {
                DrawText(context, _pending.Name, 12, Ink, new Point(rect.Left + 8, rect.Top + 6));
                string percent = Math.Round(_pending.Fraction * 100).ToString(CultureInfo.CurrentCulture) + "%";
                DrawText(context, percent, 12, Muted, new Point(rect.Left + 8, rect.Top + 23));
            }
        }
    }

    private void DrawPlayhead(DrawingContext context)
    {
        if (_clips.Count == 0)
        {
            return;
        }
        double x = XOf(_position);
        context.FillRectangle(Data, new Rect(x - PlayheadWidth / 2, 0, PlayheadWidth, Bounds.Height));
        context.FillRectangle(Data, new Rect(x - PlayheadHandle / 2, 4, PlayheadHandle, PlayheadHandle), 3);
    }

    private static void DrawText(DrawingContext context, string text, double size, IBrush brush, Point origin) =>
        context.DrawText(Text(text, size, brush), origin);

    private static FormattedText Text(string text, double size, IBrush brush) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelFace, size, brush);
}
