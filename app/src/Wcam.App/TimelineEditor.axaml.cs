using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace Wcam.App;

public sealed partial class TimelineEditor : UserControl
{
    private const double MinimumZoom = 0.5;
    private const double MaximumZoom = 60;
    private const double DefaultZoom = 8;
    private const double WheelZoomFactor = 1.25;
    private const double ButtonZoomFactor = 1.5;
    private const double SliderRange = 100;
    private const double SeekStepSeconds = 1;
    private const double LibraryThumbnailWidth = 132;
    private const double LibraryThumbnailHeight = 74;
    private const int ClipIdLength = 8;
    private static readonly TimeSpan DraftGrace = TimeSpan.FromSeconds(1);
    private static readonly string[] VideoPatterns = ["*.mp4", "*.mov", "*.m4v", "*.mkv", "*.webm", "*.avi"];
    private readonly Dictionary<string, Bitmap> _filmstrips = [];
    private readonly HashSet<string> _loadingFilmstrips = [];
    private readonly Queue<string> _uploads = new();
    private Localization _texts = null!;
    private ConsoleClient _client = null!;
    private AgentStatus _status = AgentStatus.Unknown;
    private IReadOnlyList<TimelineClip>? _draft;
    private string? _selectedId;
    private double _zoom;
    private double _basePosition;
    private DateTimeOffset _baseTime = DateTimeOffset.UtcNow;
    private PendingUpload? _pending;
    private string? _errorKey;
    private string _librarySignature = string.Empty;
    private bool _ticking;
    private bool _settingSlider;

    public TimelineEditor()
    {
        InitializeComponent();
        Lane.SeekRequested += OnSeek;
        Lane.ClipsEdited += clips => _ = CommitAsync(clips);
        Lane.SelectionChanged += id =>
        {
            _selectedId = id;
            RenderToolbar();
        };
        Lane.ZoomRequested += OnWheelZoom;
        ZoomSlider.PropertyChanged += (_, change) =>
        {
            if (change.Property == Avalonia.Controls.Primitives.RangeBase.ValueProperty && !_settingSlider)
            {
                ApplyZoom(ZoomFromSlider(ZoomSlider.Value), null);
            }
        };
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private IReadOnlyList<TimelineClip> Clips => _draft ?? _status.Clips;

    private bool Playing => _status.VideoActive && !_status.Controls.Frozen;

    internal void Connect(Localization texts, ConsoleClient client)
    {
        _texts = texts;
        _client = client;
        SplitText.Text = texts.Text("console.timeline_split");
        DeleteText.Text = texts.Text("console.timeline_delete");
        AddText.Text = texts.Text("app.timeline_add");
        EmptyText.Text = texts.Text("console.timeline_empty");
        ChooseText.Text = texts.Text("console.video_choose");
        PickFileText.Text = texts.Text("app.timeline_pick_file");
        SavedLabel.Text = texts.Text("app.timeline_saved");
        ToolTip.SetTip(Lane, texts.Text("app.timeline_shortcuts"));
        ToolTip.SetTip(SplitButton, texts.Text("app.timeline_shortcuts"));
        ToolTip.SetTip(DeleteButton, texts.Text("app.timeline_shortcuts"));
        AutomationProperties.SetName(this, texts.Text("app.timeline"));
        AutomationProperties.SetName(Lane, texts.Text("app.timeline"));
        AutomationProperties.SetName(ZoomSlider, texts.Text("app.timeline_zoom"));
        AutomationProperties.SetName(ZoomInButton, texts.Text("console.timeline_zoom_in"));
        AutomationProperties.SetName(ZoomOutButton, texts.Text("console.timeline_zoom_out"));
        ToolTip.SetTip(ZoomInButton, texts.Text("console.timeline_zoom_in"));
        ToolTip.SetTip(ZoomOutButton, texts.Text("console.timeline_zoom_out"));
    }

    internal void Show(AgentStatus status)
    {
        _status = status;
        if (_draft is not null && Timeline.Same(_draft, status.Clips))
        {
            _draft = null;
        }
        if (status.VideoActive && status.PositionSeconds is double position)
        {
            _basePosition = position;
            _baseTime = DateTimeOffset.UtcNow;
        }
        LoadFilmstrips();
        Render();
    }

    internal bool HandleKey(Key key)
    {
        switch (key)
        {
            case Key.Space:
                TogglePlay();
                return true;
            case Key.S:
                Split();
                return true;
            case Key.Delete:
                DeleteSelected();
                return true;
            case Key.Left or Key.Right:
                Seek(CurrentPosition() + (key == Key.Right ? SeekStepSeconds : -SeekStepSeconds));
                return true;
            default:
                return false;
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Tick();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && IsVisible)
        {
            Tick();
        }
    }

    private void Render()
    {
        if (_texts is null)
        {
            return;
        }
        IReadOnlyList<TimelineClip> clips = Clips;
        if (_selectedId is not null && clips.All(clip => clip.Id != _selectedId))
        {
            _selectedId = null;
        }
        if (_zoom == 0 && clips.Count > 0)
        {
            FitZoom(clips);
        }
        bool empty = clips.Count == 0 && _pending is null;
        LaneScroller.IsVisible = !empty;
        EmptyView.IsVisible = empty;
        Lane.Select(_selectedId);
        Lane.Show(clips, _status.Library.ToDictionary(video => video.Id), _filmstrips, _pending);
        Lane.SetPosition(CurrentPosition());
        RenderToolbar();
        RenderLibrary();
        ErrorText.IsVisible = _errorKey is not null;
        ErrorText.Text = _errorKey is null ? string.Empty : _texts.Text(_errorKey);
    }

    private void RenderToolbar()
    {
        IReadOnlyList<TimelineClip> clips = Clips;
        bool playing = Playing;
        PlayIcon.Data = (Geometry)this.FindResource(playing ? "LucidePause" : "LucidePlay")!;
        string playKey = playing ? "console.timeline_pause" : "console.timeline_play";
        AutomationProperties.SetName(PlayButton, _texts.Text(playKey));
        ToolTip.SetTip(PlayButton, _texts.Text(playKey));
        PlayButton.IsEnabled = clips.Count > 0;
        SplitButton.IsEnabled = clips.Count > 0;
        DeleteButton.IsEnabled = _selectedId is not null;
        PositionText.Inlines =
        [
            new Avalonia.Controls.Documents.Run(Timeline.Clock(CurrentPosition())) { FontWeight = FontWeight.SemiBold },
            new Avalonia.Controls.Documents.Run(" " + DurationSuffix(clips)) { Foreground = (IBrush)this.FindResource("Faint")! },
        ];
    }

    private string DurationSuffix(IReadOnlyList<TimelineClip> clips)
    {
        const string marker = "\u0001";
        string text = _texts.Text(
            "console.video_position",
            ("position", marker),
            ("duration", Timeline.Clock(Timeline.Length(clips))));
        return text[(text.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..].TrimStart();
    }

    private void RenderLibrary()
    {
        if (AddButton.Flyout is { IsOpen: true } && LibrarySignature() != _librarySignature)
        {
            FillLibrary();
        }
    }

    private void FillLibrary()
    {
        _librarySignature = LibrarySignature();
        LibraryItems.Children.Clear();
        foreach (LibraryVideo video in _status.Library)
        {
            LibraryItems.Children.Add(LibraryItem(video));
        }
    }

    private string LibrarySignature() => string.Join(
        '|',
        _status.Library.Select(video =>
            $"{video.Id}:{Timeline.InUse(Clips, video.Id)}:{_filmstrips.ContainsKey(video.Id)}"));

    private Button LibraryItem(LibraryVideo video)
    {
        var thumbnail = new Border
        {
            Width = LibraryThumbnailWidth,
            Height = LibraryThumbnailHeight,
            CornerRadius = new CornerRadius(6),
            ClipToBounds = true,
            Background = (IBrush)this.FindResource("Raised")!,
        };
        var layers = new Panel();
        if (_filmstrips.TryGetValue(video.Id, out Bitmap? strip) && video.FilmstripFrames > 0)
        {
            int frameWidth = strip.PixelSize.Width / video.FilmstripFrames;
            layers.Children.Add(new Image
            {
                Source = new CroppedBitmap(strip, new PixelRect(0, 0, frameWidth, strip.PixelSize.Height)),
                Stretch = Stretch.UniformToFill,
            });
        }
        if (Timeline.InUse(Clips, video.Id))
        {
            layers.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.Parse("#b8000000")),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2),
                Margin = new Thickness(6),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                Child = new TextBlock { Text = _texts.Text("app.timeline_in_line"), FontSize = 11 },
            });
        }
        thumbnail.Child = layers;
        var content = new StackPanel { Spacing = 6, Width = LibraryThumbnailWidth };
        content.Children.Add(thumbnail);
        content.Children.Add(new TextBlock { Text = video.Name, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis });
        content.Children.Add(new TextBlock
        {
            Text = Timeline.Clock(video.DurationSeconds),
            FontSize = 12,
            Margin = new Thickness(0, -4, 0, 0),
            Classes = { "label", "figure" },
        });
        var button = new Button { Content = content, Classes = { "plain" }, Background = Brushes.Transparent, Padding = default };
        AutomationProperties.SetName(button, $"{video.Name}, {Timeline.Clock(video.DurationSeconds)}");
        button.Click += (_, _) =>
        {
            AddButton.Flyout?.Hide();
            _ = CommitAsync(Timeline.Insert(Clips, video, Clips.Count, NewClipId()));
        };
        return button;
    }

    private double CurrentPosition()
    {
        double length = Timeline.Length(Clips);
        if (length <= 0)
        {
            return 0;
        }
        double position = Playing ? _basePosition + (DateTimeOffset.UtcNow - _baseTime).TotalSeconds : _basePosition;
        return Math.Clamp(position % length, 0, length);
    }

    private void Tick()
    {
        if (_ticking || !IsVisible || !Playing)
        {
            return;
        }
        TopLevel? top = TopLevel.GetTopLevel(this);
        if (top is null)
        {
            return;
        }
        _ticking = true;
        top.RequestAnimationFrame(_ =>
        {
            _ticking = false;
            Lane.SetPosition(CurrentPosition());
            RenderToolbar();
            Tick();
        });
    }

    private void TogglePlay()
    {
        if (Clips.Count == 0)
        {
            return;
        }
        if (!_status.VideoActive)
        {
            _ = RunAsync(_client.SetVideoSourceAsync(true));
            return;
        }
        _basePosition = CurrentPosition();
        _baseTime = DateTimeOffset.UtcNow;
        _ = _client.ChangeControlsAsync("frozen", ConsoleClient.Json(Playing));
    }

    private void Split()
    {
        IReadOnlyList<TimelineClip> split = Timeline.SplitAt(Clips, CurrentPosition(), NewClipId());
        if (!ReferenceEquals(split, Clips))
        {
            _ = CommitAsync(split);
        }
    }

    private void DeleteSelected()
    {
        int index = Clips.ToList().FindIndex(clip => clip.Id == _selectedId);
        if (index < 0)
        {
            return;
        }
        _selectedId = null;
        _ = CommitAsync(Timeline.Delete(Clips, index));
    }

    private void OnSeek(double seconds) => Seek(seconds);

    private void Seek(double seconds)
    {
        double length = Timeline.Length(Clips);
        if (length <= 0)
        {
            return;
        }
        _basePosition = Math.Clamp(seconds, 0, Math.Max(length - 0.001, 0));
        _baseTime = DateTimeOffset.UtcNow;
        Lane.SetPosition(_basePosition);
        RenderToolbar();
        if (_status.VideoActive)
        {
            _ = RunAsync(_client.SeekAsync(_basePosition));
        }
    }

    private async Task CommitAsync(IReadOnlyList<TimelineClip> clips)
    {
        _draft = clips;
        _errorKey = null;
        Render();
        string? error = await _client.ChangeTimelineAsync(clips);
        if (error is not null)
        {
            _draft = null;
            ShowError(error);
            return;
        }
        if (!_status.VideoActive && clips.Count > 0 && _status.Live)
        {
            await RunAsync(_client.SetVideoSourceAsync(true));
        }
        await Task.Delay(DraftGrace);
        if (ReferenceEquals(_draft, clips))
        {
            _draft = null;
            Render();
        }
    }

    private async Task RunAsync(Task<string?> request)
    {
        string? error = await request;
        if (error is not null)
        {
            ShowError(error);
        }
    }

    private void ShowError(string code)
    {
        _errorKey = _texts.Has($"errors.{code}") ? $"errors.{code}" : "errors.unknown";
        Render();
    }

    private void FitZoom(IReadOnlyList<TimelineClip> clips)
    {
        double width = LaneScroller.Bounds.Width;
        double length = Timeline.Length(clips);
        double fit = width > 0 && length > 0 ? width / length : DefaultZoom;
        ApplyZoom(Math.Clamp(Math.Min(fit, DefaultZoom), MinimumZoom, MaximumZoom), null);
    }

    private void ApplyZoom(double zoom, double? anchorX)
    {
        double previous = _zoom == 0 ? zoom : _zoom;
        _zoom = Math.Clamp(zoom, MinimumZoom, MaximumZoom);
        Lane.SetZoom(_zoom);
        _settingSlider = true;
        ZoomSlider.Value = SliderFromZoom(_zoom);
        _settingSlider = false;
        if (anchorX is double x)
        {
            double shifted = x / previous * _zoom - x;
            LaneScroller.Offset = new Vector(Math.Max(0, LaneScroller.Offset.X + shifted), 0);
        }
    }

    private void OnWheelZoom(double delta, double x) =>
        ApplyZoom(delta > 0 ? _zoom * WheelZoomFactor : _zoom / WheelZoomFactor, x);

    private void OnZoomIn(object? sender, RoutedEventArgs e) => ApplyZoom(_zoom * ButtonZoomFactor, null);

    private void OnZoomOut(object? sender, RoutedEventArgs e) => ApplyZoom(_zoom / ButtonZoomFactor, null);

    private void OnPlay(object? sender, RoutedEventArgs e) => TogglePlay();

    private void OnSplit(object? sender, RoutedEventArgs e) => Split();

    private void OnDelete(object? sender, RoutedEventArgs e) => DeleteSelected();

    private void OnLibraryOpening(object? sender, EventArgs e) => FillLibrary();

    private async void OnChooseFiles(object? sender, RoutedEventArgs e)
    {
        AddButton.Flyout?.Hide();
        TopLevel? top = TopLevel.GetTopLevel(this);
        if (top is null || !CanUpload())
        {
            return;
        }
        IReadOnlyList<IStorageFile> files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _texts.Text("console.video_choose"),
            AllowMultiple = true,
            FileTypeFilter = [new FilePickerFileType(_texts.Text("console.video_library")) { Patterns = VideoPatterns }],
        });
        Enqueue(files.Select(file => file.TryGetLocalPath()).OfType<string>());
    }

    private void OnDragOver(object? sender, DragEventArgs e) =>
        e.DragEffects = e.DataTransfer.Formats.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;

    private void OnDrop(object? sender, DragEventArgs e)
    {
        if (!e.DataTransfer.Formats.Contains(DataFormat.File) || !CanUpload())
        {
            return;
        }
        Enqueue((e.DataTransfer.TryGetFiles() ?? []).Select(file => file.TryGetLocalPath()).OfType<string>());
    }

    private bool CanUpload()
    {
        if (_status.Live)
        {
            return true;
        }
        _errorKey = "console.video_needs_phone";
        Render();
        return false;
    }

    private void Enqueue(IEnumerable<string> paths)
    {
        foreach (string path in paths)
        {
            _uploads.Enqueue(path);
        }
        if (_pending is null)
        {
            _ = UploadNextAsync();
        }
    }

    private async Task UploadNextAsync()
    {
        while (_uploads.TryDequeue(out string? path))
        {
            string name = Path.GetFileName(path);
            _pending = new PendingUpload(name, 0);
            _errorKey = null;
            Render();
            VideoUploadResult result = await _client.UploadVideoAsync(
                path,
                fraction => Dispatcher.UIThread.Post(() =>
                {
                    _pending = new PendingUpload(name, fraction);
                    Lane.Show(Clips, _status.Library.ToDictionary(video => video.Id), _filmstrips, _pending);
                }),
                CancellationToken.None);
            _pending = null;
            if (result.Video is null)
            {
                ShowError(result.ErrorCode ?? "unknown");
                continue;
            }
            await CommitAsync(Timeline.Insert(Clips, result.Video, Clips.Count, NewClipId()));
        }
        Render();
    }

    private void LoadFilmstrips()
    {
        foreach (LibraryVideo video in _status.Library)
        {
            if (_filmstrips.ContainsKey(video.Id) || !_loadingFilmstrips.Add(video.Id))
            {
                continue;
            }
            _ = LoadFilmstripAsync(video.Id);
        }
    }

    private async Task LoadFilmstripAsync(string videoId)
    {
        byte[]? bytes = await _client.FilmstripAsync(videoId, CancellationToken.None);
        _loadingFilmstrips.Remove(videoId);
        if (bytes is null)
        {
            return;
        }
        using var stream = new MemoryStream(bytes);
        _filmstrips[videoId] = new Bitmap(stream);
        Render();
    }

    private static double ZoomFromSlider(double value) =>
        MinimumZoom * Math.Pow(MaximumZoom / MinimumZoom, value / SliderRange);

    private static double SliderFromZoom(double zoom) =>
        SliderRange * Math.Log(zoom / MinimumZoom) / Math.Log(MaximumZoom / MinimumZoom);

    private static string NewClipId() => "c" + Guid.NewGuid().ToString("N")[..ClipIdLength];
}
