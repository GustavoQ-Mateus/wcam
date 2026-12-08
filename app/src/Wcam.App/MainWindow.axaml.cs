using System.Globalization;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Wcam.App;

public sealed partial class MainWindow : Window
{
    private const double StageAspect = 9.0 / 16.0;
    private const double MinimumPreviewWidth = 520;
    private const double SideWidth = 312;
    private const double SideColumnWidth = 240;
    private const double SideSpacing = 24;
    private const double ReservedHeight = 330;
    private const double BlockChrome = 48;
    private const double EnterOffset = 4;
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);
    private readonly DispatcherTimer _clock;
    private Localization _texts = null!;
    private ConsoleClient _client = null!;
    private StartupRegistration _startup = null!;
    private OverlayController _overlay = null!;
    private AgentLifecycle _lifecycle = AgentLifecycle.Starting;
    private AgentStatus _status = AgentStatus.Unknown;
    private ScreenState _state = MainScreen.From(AgentLifecycle.Starting, AgentStatus.Unknown, false);
    private PairingKeeper _pairing = null!;
    private bool _videosChosen;
    private string? _shownTitle;
    private Stage? _shownStage;
    private WaitingNotice _shownNotice;
    private IReadOnlyList<string> _shownFormats = [];
    private string? _shownFormat;

    public MainWindow()
    {
        InitializeComponent();
        Classes.Set("reduced", Motion.Reduced);
        _clock = new DispatcherTimer { Interval = TickInterval };
        _clock.Tick += (_, _) => OnClockTick();
        Preview.ShowingChanged += _ => ShowStage();
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);
    }

    internal bool AllowClose { get; set; }

    internal void Connect(
        Localization texts,
        ConsoleClient client,
        StartupRegistration startup,
        OverlayController overlay,
        PairingKeeper pairing)
    {
        _pairing = pairing;
        _pairing.Changed += OnPairingChanged;
        Qr.Pairing = pairing.Current;
        _texts = texts;
        _client = client;
        _startup = startup;
        _overlay = overlay;
        Editor.Connect(texts, client);
        ApplyTexts();
        ShowPreviewRate();
        Render();
    }

    internal void Show(AgentLifecycle lifecycle, AgentStatus status)
    {
        _lifecycle = lifecycle;
        _status = status;
        if (!status.HasSession && !status.VideoActive)
        {
            _videosChosen = false;
        }
        Render();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (AllowClose)
        {
            return;
        }
        e.Cancel = true;
        Hide();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        StartWithWindows.IsChecked = _startup.IsEnabled;
        HideFromCapture.IsChecked = _overlay.HideFromCapture;
        DimPausedPreview.IsChecked = _overlay.DimPausedPreview;
        ShowHotkey();
        FitBlock();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ClientSizeProperty)
        {
            FitBlock();
        }
        if (change.Property == IsVisibleProperty)
        {
            Render();
        }
        if (change.Property == WindowStateProperty && _texts is not null)
        {
            SetName(MaximizeButton, WindowState == WindowState.Maximized ? "app.window_restore" : "app.window_maximize");
        }
    }

    private void ApplyTexts()
    {
        Title = _texts.Text("app.name");
        AppName.Text = _texts.Text("app.name");
        SettingsText.Text = _texts.Text("app.settings");
        StartWithWindows.Header = _texts.Text("tray.start_with_windows");
        HotkeyLabel.Text = _texts.Text("app.hotkey");
        HotkeyPrompt.Text = _texts.Text("app.hotkey_press");
        HotkeyTaken.Text = _texts.Text("app.hotkey_taken");
        PreviewRateLabel.Text = _texts.Text("app.preview_rate");
        DimPausedPreviewLabel.Text = _texts.Text("app.dim_paused_preview");
        DimPausedPreviewHint.Text = _texts.Text("app.dim_paused_preview_hint");
        HideFromCaptureLabel.Text = _texts.Text("app.hide_from_capture");
        HideFromCaptureHint.Text = _texts.Text("app.hide_from_capture_hint");
        RateFullText.Text = _texts.Text("app.preview_rate_full");
        RateHalfText.Text = _texts.Text("app.preview_rate_half");
        RateHint.Text = _texts.Text("app.preview_rate_hint");
        SetName(MinimizeButton, "app.window_minimize");
        SetName(MaximizeButton, "app.window_maximize");
        SetName(CloseButton, "app.window_close");
        DisconnectText.Text = _texts.Text("controls.disconnect");
        CameraOffText.Text = _texts.Text("app.preview_camera_off");
        MirrorText.Text = _texts.Text("controls.mirror");
        PreviewWaiting.Text = _texts.Text("console.preview_waiting");
        QrTitle.Text = _texts.Text("app.qr_title");
        QrText.Text = _texts.Text("app.qr_text");
        ConfirmText.Text = _texts.Text("console.confirm");
        RejectText.Text = _texts.Text("console.reject");
        ConfirmationHint.Text = _texts.Text("console.confirm_hint");
        ConfirmationWaiting.Text =
            $"{_texts.Text("console.confirmation_phone")}: {_texts.Text("console.confirmation_waiting")}";
        SourceLabel.Text = _texts.Text("app.source");
        BackText.Text = _texts.Text("camera.back");
        FrontText.Text = _texts.Text("camera.front");
        VideosText.Text = _texts.Text("app.source_videos");
        QualityLabel.Text = _texts.Text("app.quality");
        DetailsLabel.Text = _texts.Text("console.details");
        AutomationProperties.SetName(StageBox, _texts.Text("console.preview_label"));
    }

    private void SetName(Control control, string key)
    {
        string text = _texts.Text(key);
        AutomationProperties.SetName(control, text);
        ToolTip.SetTip(control, text);
    }

    private void Render()
    {
        if (_texts is null)
        {
            return;
        }
        _state = MainScreen.ForWindow(_lifecycle, _status, _videosChosen);
        RenderStatus();
        DisconnectButton.IsVisible = _state.CanDisconnect;
        ControlsColumn.IsVisible = _state.ShowControls;
        ShowSide(_state.ShowControls);
        ImageControls.IsVisible = _state.ShowControls;
        RenderControls();
        RenderQuality();
        RenderConfirmation();
        RenderDetails();
        Editor.IsVisible = _state.ShowTimeline;
        if (Editor.IsVisible)
        {
            Editor.Show(_status);
        }
        ShowStage();
        OnClockTick();
        _clock.IsEnabled = IsVisible && (_state.Stage == Stage.Code || _status.SessionStartedAt is not null);
    }

    private void RenderStatus()
    {
        Indicator.Mark = _state.Mark;
        StatusTitle.Text = _texts.Text(_state.TitleKey);
        StatusText.Text = _texts.Text(_state.TextKey);
        if (_shownTitle is not null && _shownTitle != _state.TitleKey)
        {
            Enter(StatusContent);
        }
        _shownTitle = _state.TitleKey;
    }

    private void RenderControls()
    {
        BackOption.IsChecked = _state.Source == Source.Back;
        FrontOption.IsChecked = _state.Source == Source.Front;
        VideosOption.IsChecked = _state.Source == Source.Videos;
        BackOption.IsEnabled = _state.CanChooseCamera;
        FrontOption.IsEnabled = _state.CanChooseCamera;
        PauseToggle.IsChecked = _state.Frozen;
        PauseToggle.IsEnabled = _state.CanFreeze;
        PauseText.Text = _texts.Text(_state.Frozen ? "app.resume_picture" : "app.pause_picture");
        PauseIcon.Data = IconGeometry(_state.Frozen ? "LucidePlay" : "LucidePause");
        CameraOffToggle.IsChecked = _state.CameraOff;
        CameraOffToggle.IsEnabled = _state.CanTurnCameraOff;
        CameraOffToggleText.Text = _texts.Text(_state.CameraOff ? "controls.camera_on" : "controls.camera_off");
        CameraOffIcon.Data = IconGeometry(_state.CameraOff ? "LucideVideo" : "LucideVideoOff");
        MirrorToggle.IsChecked = _state.Mirror;
        string? reason = _status.VideoActive ? _texts.Text("app.camera_off_in_videos") : null;
        ToolTip.SetTip(CameraOffToggle, reason);
        AutomationProperties.SetHelpText(CameraOffToggle, reason);
        Preview.Muted = PreviewVeil.Visible(_state.Frozen, _overlay.DimPausedPreview);
    }

    private void RenderQuality()
    {
        QualityButton.IsEnabled = _status.AvailableFormats.Count > 0;
        QualityValue.Text = _status.SelectedFormat is { } selected ? TimeText.Format(selected, _texts) : string.Empty;
        QualityHint.Text = _texts.Text(_status.FormatPending ? "console.format_pending" : "app.quality_hint");
        if (_shownFormats.SequenceEqual(_status.AvailableFormats) && _shownFormat == _status.SelectedFormat)
        {
            return;
        }
        _shownFormats = _status.AvailableFormats;
        _shownFormat = _status.SelectedFormat;
        QualityOptions.Children.Clear();
        foreach (string format in _status.AvailableFormats)
        {
            QualityOptions.Children.Add(QualityOption(format, format == _status.SelectedFormat));
        }
    }

    private Button QualityOption(string format, bool selected)
    {
        string name = TimeText.Format(format, _texts);
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        row.Children.Add(new TextBlock { Text = name, Classes = { "figure" }, VerticalAlignment = VerticalAlignment.Center });
        var check = new StrokeIcon { Data = IconGeometry("LucideCheck"), Width = 14, Height = 14, StrokeThickness = 2, IsVisible = selected };
        Grid.SetColumn(check, 1);
        row.Children.Add(check);
        var option = new Button
        {
            Content = row,
            Classes = { "plain", "option" },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };
        option.Classes.Set("selected", selected);
        AutomationProperties.SetName(option, name);
        option.Click += (_, _) =>
        {
            QualityButton.Flyout?.Hide();
            _ = _client.ChangeVideoFormatAsync(format);
        };
        return option;
    }

    private void RenderConfirmation()
    {
        ConfirmationCode.Text = _status.ConfirmationCode ?? string.Empty;
        ConfirmationButtons.IsVisible = !_status.PcConfirmed;
        ConfirmationWaiting.IsVisible = _status.PcConfirmed;
    }

    private void RenderDetails()
    {
        DetailsPanel.IsVisible = DetailsToggle.IsChecked == true;
        if (!DetailsPanel.IsVisible)
        {
            return;
        }
        DetailsGrid.Children.Clear();
        foreach (DetailLine line in DetailsText.Lines(_status, _texts, CultureInfo.CurrentCulture))
        {
            var cell = new StackPanel { Spacing = 4 };
            cell.Children.Add(new TextBlock { Text = _texts.Text(line.LabelKey), Classes = { "label" } });
            cell.Children.Add(new TextBlock { Text = line.Value, FontSize = 13, Classes = { "figure" } });
            DetailsGrid.Children.Add(cell);
        }
    }

    private void ShowStage()
    {
        bool image = _state.Stage == Stage.Image;
        Preview.Active = IsVisible && image;
        Preview.IsVisible = image;
        PreviewWaiting.IsVisible = image && !Preview.Showing;
        CodeView.IsVisible = _state.Stage == Stage.Code && _pairing.Current is not null;
        ShowNotice();
        ConfirmationView.IsVisible = _state.Stage == Stage.Confirmation;
        bool cameraOff = _state.Stage == Stage.CameraOff;
        CameraOffView.IsVisible = cameraOff;
        if (cameraOff && _shownStage is not null && _shownStage != Stage.CameraOff)
        {
            Enter(CameraOffView);
        }
        if (!_state.ShowControls && _shownStage != _state.Stage)
        {
            Enter(StageBox);
        }
        _shownStage = _state.Stage;
    }

    private void ShowNotice()
    {
        WaitingNotice notice = CodeView.IsVisible ? _state.Notice : WaitingNotice.None;
        NoticeRow.IsVisible = notice != WaitingNotice.None;
        NoticePreview.Active = IsVisible && NoticeRow.IsVisible;
        NoticePreview.Muted = PreviewVeil.Visible(_state.Frozen, _overlay.DimPausedPreview);
        NoticePause.IsVisible = notice == WaitingNotice.VideoRunning;
        NoticePauseText.Text = _texts.Text(_state.Frozen ? "app.resume_picture" : "app.pause_picture");
        if (notice == _shownNotice)
        {
            return;
        }
        bool lastFrame = notice == WaitingNotice.LastFrame;
        NoticeTitle.Text = _texts.Text(lastFrame ? "app.last_frame_title" : "app.video_running_title");
        NoticeText.Text = _texts.Text(lastFrame ? "app.last_frame_text" : "app.video_running_text");
        NoticeStopText.Text = _texts.Text(lastFrame ? "app.last_frame_clear" : "app.video_running_stop");
        if (NoticeRow.IsVisible && !Motion.Reduced)
        {
            Enter(NoticeRow);
        }
        _shownNotice = notice;
    }

    private void OnNoticeStop(object? sender, RoutedEventArgs e)
    {
        if (_shownNotice == WaitingNotice.LastFrame)
        {
            _ = _client.ClearLastFrameAsync();
            return;
        }
        _ = _client.SetVideoSourceAsync(false);
    }

    private void FitBlock()
    {
        if (PreviewColumn is null)
        {
            return;
        }
        double width = ClientSize.Width;
        double height = ClientSize.Height;
        double preview = Math.Max(
            MinimumPreviewWidth,
            Math.Min(width - SideWidth, (height - ReservedHeight) / StageAspect));
        PreviewColumn.Width = preview;
        StageBox.Width = preview;
        StageBox.Height = preview * StageAspect;
        Block.Width = _state.ShowControls ? preview + SideWidth - BlockChrome : preview;
    }

    private void ShowSide(bool side)
    {
        ContentRow.ColumnDefinitions[1].Width = new GridLength(side ? SideColumnWidth : 0);
        ContentRow.ColumnSpacing = side ? SideSpacing : 0;
        StageBox.Background = side ? this.FindResource("Surface") as IBrush : Brushes.Transparent;
        FitBlock();
    }

    private static void Enter(Visual visual)
    {
        double offset = Motion.Reduced ? 0 : EnterOffset;
        var animation = new Animation
        {
            Duration = Motion.StateChange,
            Easing = Motion.EaseOut,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters = { new Setter(OpacityProperty, 0.0), new Setter(TranslateTransform.YProperty, offset) },
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters = { new Setter(OpacityProperty, 1.0), new Setter(TranslateTransform.YProperty, 0.0) },
                },
            },
        };
        visual.RenderTransform ??= new TranslateTransform();
        _ = animation.RunAsync(visual);
    }

    private void OnClockTick()
    {
        KeepPairingOpen();
        ConnectedText.IsVisible = _status.Live && _status.SessionStartedAt is not null;
        if (_status.SessionStartedAt is DateTimeOffset started)
        {
            ConnectedText.Text = TimeText.ConnectedFor(DateTimeOffset.UtcNow - started, _texts, CultureInfo.CurrentCulture);
        }
    }

    private void KeepPairingOpen()
    {
        if (_state.Stage != Stage.Code || !IsVisible)
        {
            return;
        }
        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (_pairing.Current is { } pairing)
        {
            QrExpires.Text = _texts.Text(
                "console.pairing_expires", "seconds", pairing.SecondsLeft(now).ToString(CultureInfo.CurrentCulture));
        }
        _pairing.Keep(_status.PairingExpiresAt, now);
    }

    private void OnPairingChanged()
    {
        Qr.Pairing = _pairing.Current;
        ShowStage();
    }

    private Geometry IconGeometry(string key) => (Geometry)this.FindResource(key)!;

    private void OnMinimize(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximize(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    private void OnStartWithWindows(object? sender, RoutedEventArgs e)
    {
        _startup.Set(!_startup.IsEnabled);
        StartWithWindows.IsChecked = _startup.IsEnabled;
    }

    private void OnDimPausedPreview(object? sender, RoutedEventArgs e)
    {
        _overlay.ChangeDimPausedPreview(!_overlay.DimPausedPreview);
        DimPausedPreview.IsChecked = _overlay.DimPausedPreview;
        Preview.Muted = PreviewVeil.Visible(_state.Frozen, _overlay.DimPausedPreview);
        NoticePreview.Muted = Preview.Muted;
    }

    private void OnHideFromCapture(object? sender, RoutedEventArgs e)
    {
        _overlay.ChangeHideFromCapture(!_overlay.HideFromCapture);
        HideFromCapture.IsChecked = _overlay.HideFromCapture;
    }

    private void ShowHotkey()
    {
        HotkeyValue.Text = _overlay.HotkeyRegistered ? _overlay.HotkeyText : _texts.Text("app.hotkey_taken");
        HotkeyCurrent.Text = _overlay.HotkeyText;
    }

    private void ShowPreviewRate()
    {
        PreviewRate rate = _overlay.PreviewRate;
        Preview.Rate = rate;
        NoticePreview.Rate = rate;
        RateFull.Classes.Set("selected", rate == PreviewRate.Full);
        RateHalf.Classes.Set("selected", rate == PreviewRate.Half);
        RateFullCheck.IsVisible = rate == PreviewRate.Full;
        RateHalfCheck.IsVisible = rate == PreviewRate.Half;
        PreviewRateValue.Text = _texts.Text(rate == PreviewRate.Half ? "app.preview_rate_half_short" : "app.preview_rate_full");
    }

    private void OnPreviewRate(object? sender, RoutedEventArgs e) => FlyoutBase.ShowAttachedFlyout(SettingsContent);

    private void OnPreviewRateOpened(object? sender, EventArgs e) =>
        (_overlay.PreviewRate == PreviewRate.Half ? RateHalf : RateFull).Focus();

    private void OnRateFull(object? sender, RoutedEventArgs e) => ChoosePreviewRate(PreviewRate.Full);

    private void OnRateHalf(object? sender, RoutedEventArgs e) => ChoosePreviewRate(PreviewRate.Half);

    private void ChoosePreviewRate(PreviewRate rate)
    {
        _overlay.ChangePreviewRate(rate);
        ShowPreviewRate();
        FlyoutBase.GetAttachedFlyout(SettingsContent)?.Hide();
    }

    private void OnHotkey(object? sender, RoutedEventArgs e)
    {
        HotkeyTaken.IsVisible = false;
        FlyoutBase.ShowAttachedFlyout(SettingsButton);
    }

    private void OnHotkeyCaptureOpened(object? sender, EventArgs e) => HotkeyCapture.Focus();

    private void OnHotkeyKey(object? sender, KeyEventArgs e)
    {
        e.Handled = true;
        if (e.Key == Key.Escape)
        {
            FlyoutBase.GetAttachedFlyout(SettingsButton)?.Hide();
            return;
        }
        if (HotkeyText(e.KeyModifiers, e.Key) is not { } text || Hotkey.Parse(text) is not { } hotkey)
        {
            return;
        }
        if (!_overlay.ChangeHotkey(hotkey))
        {
            HotkeyTaken.IsVisible = true;
            return;
        }
        ShowHotkey();
        FlyoutBase.GetAttachedFlyout(SettingsButton)?.Hide();
    }

    private static string? HotkeyText(KeyModifiers modifiers, Key key)
    {
        string name = key.ToString();
        string? keyText = key switch
        {
            >= Key.A and <= Key.Z => name,
            >= Key.D0 and <= Key.D9 => name[1..],
            >= Key.F1 and <= Key.F24 => name,
            _ => null,
        };
        if (keyText is null || modifiers == KeyModifiers.None)
        {
            return null;
        }
        List<string> parts = [];
        if (modifiers.HasFlag(KeyModifiers.Meta))
        {
            parts.Add("Win");
        }
        if (modifiers.HasFlag(KeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }
        if (modifiers.HasFlag(KeyModifiers.Alt))
        {
            parts.Add("Alt");
        }
        if (modifiers.HasFlag(KeyModifiers.Shift))
        {
            parts.Add("Shift");
        }
        parts.Add(keyText);
        return string.Join('+', parts);
    }

    private void OnDisconnect(object? sender, RoutedEventArgs e) => _ = _client.DisconnectAsync();

    private void OnConfirm(object? sender, RoutedEventArgs e) => _ = _client.ConfirmAsync();

    private void OnReject(object? sender, RoutedEventArgs e) => _ = _client.RejectAsync();

    private void OnBack(object? sender, RoutedEventArgs e) => _ = ChooseCameraAsync(Facing.Environment);

    private void OnFront(object? sender, RoutedEventArgs e) => _ = ChooseCameraAsync(Facing.User);

    private Task ChooseCameraAsync(Facing facing)
    {
        _videosChosen = false;
        Render();
        return _client.ChooseCameraAsync(facing, _status.VideoActive);
    }

    private void OnVideos(object? sender, RoutedEventArgs e) => ChooseVideos();

    internal void ChooseVideos()
    {
        _videosChosen = true;
        Render();
        if (_status.TimelineHasClips && !_status.VideoActive)
        {
            _ = _client.SetVideoSourceAsync(true);
        }
    }

    private void OnFreeze(object? sender, RoutedEventArgs e) =>
        _ = _client.ChangeControlsAsync("frozen", ConsoleClient.Json(!_state.Frozen));

    private void OnCameraOff(object? sender, RoutedEventArgs e) =>
        _ = _client.ChangeControlsAsync("cameraOff", ConsoleClient.Json(!_state.CameraOff));

    private void OnMirror(object? sender, RoutedEventArgs e) => _ = _client.ToggleMirrorAsync(_state.Mirror);

    private void OnDetails(object? sender, RoutedEventArgs e) => RenderDetails();

    private void OnShortcut(object? sender, KeyEventArgs e)
    {
        if (!Editor.IsVisible || e.KeyModifiers != KeyModifiers.None
            || FocusManager?.GetFocusedElement() is TextBox or Slider)
        {
            return;
        }
        e.Handled = Editor.HandleKey(e.Key);
    }
}
