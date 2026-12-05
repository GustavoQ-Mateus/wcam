using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Wcam.App;

public sealed partial class MainWindow : Window
{
    private const double StageAspect = 9.0 / 16.0;
    private const double StackedBelowWidth = 820;
    private const double ControlsWidth = 300;
    private const double ColumnGap = 32;
    private static readonly TimeSpan CountdownInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan PairingDrift = TimeSpan.FromSeconds(2);
    private readonly DispatcherTimer _countdown;
    private Localization _texts = null!;
    private ConsoleClient _client = null!;
    private StartupRegistration _startup = null!;
    private AgentLifecycle _lifecycle = AgentLifecycle.Starting;
    private AgentStatus _status = AgentStatus.Unknown;
    private ScreenState _state = MainScreen.From(AgentLifecycle.Starting, AgentStatus.Unknown, false);
    private Pairing? _pairing;
    private bool _openingPairing;
    private bool _videosChosen;
    private string _layout = string.Empty;

    public MainWindow()
    {
        InitializeComponent();
        _countdown = new DispatcherTimer { Interval = CountdownInterval };
        _countdown.Tick += (_, _) => KeepPairingOpen();
        PreviewColumn.SizeChanged += (_, _) => FitStage();
        Scroller.SizeChanged += (_, _) => FitStage();
        StatusStrip.SizeChanged += (_, _) => FitStage();
        ContentGrid.SizeChanged += (_, _) => Arrange();
        Preview.ShowingChanged += _ => ShowStage();
    }

    internal bool AllowClose { get; set; }

    internal void Connect(Localization texts, ConsoleClient client, StartupRegistration startup)
    {
        _texts = texts;
        _client = client;
        _startup = startup;
        ApplyTexts();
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
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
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
        SetName(MinimizeButton, "app.window_minimize");
        SetName(MaximizeButton, "app.window_maximize");
        SetName(CloseButton, "app.window_close");
        DisconnectText.Text = _texts.Text("controls.disconnect");
        CameraOffText.Text = _texts.Text("app.preview_camera_off");
        PreviewWaiting.Text = _texts.Text("console.preview_waiting");
        QrTitle.Text = _texts.Text("app.qr_title");
        QrText.Text = _texts.Text("app.qr_text");
        ConfirmText.Text = _texts.Text("console.confirm");
        RejectText.Text = _texts.Text("console.reject");
        ConfirmationHint.Text = _texts.Text("console.confirm_hint");
        ConfirmationWaiting.Text =
            $"{_texts.Text("console.confirmation_phone")}: {_texts.Text("console.confirmation_waiting")}";
        TimelineEmpty.Text = _texts.Text("console.timeline_empty");
        SourceLabel.Text = _texts.Text("app.source");
        BackText.Text = _texts.Text("camera.back");
        FrontText.Text = _texts.Text("camera.front");
        VideosText.Text = _texts.Text("app.source_videos");
        PictureLabel.Text = _texts.Text("app.picture");
        FreezeText.Text = _texts.Text("app.freeze");
        CameraOffToggleText.Text = _texts.Text("controls.camera_off");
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
        _state = MainScreen.From(_lifecycle, _status, _videosChosen);
        Indicator.Mark = _state.Mark;
        StatusTitle.Text = _texts.Text(_state.TitleKey);
        StatusText.Text = _texts.Text(_state.TextKey);
        DisconnectButton.IsVisible = _state.CanDisconnect;
        ControlsColumn.IsVisible = _state.ShowControls;
        Arrange();
        RenderControls();
        RenderConfirmation();
        RenderDetails();
        TimelineEmpty.IsVisible = _state.ShowTimeline && !_status.TimelineHasClips;
        ShowStage();
        KeepPairingOpen();
        _countdown.IsEnabled = IsVisible && _state.Stage == Stage.Code;
    }

    private void RenderControls()
    {
        BackOption.IsChecked = _state.Source == Source.Back;
        FrontOption.IsChecked = _state.Source == Source.Front;
        VideosOption.IsChecked = _state.Source == Source.Videos;
        BackOption.IsEnabled = _state.CanChooseCamera;
        FrontOption.IsEnabled = _state.CanChooseCamera;
        FreezeToggle.IsChecked = _state.Frozen;
        FreezeToggle.IsEnabled = _state.CanFreeze;
        CameraOffToggle.IsChecked = _state.CameraOff;
        CameraOffToggle.IsEnabled = _state.CanTurnCameraOff;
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
        CameraOffView.IsVisible = _state.Stage == Stage.CameraOff;
        CodeView.IsVisible = _state.Stage == Stage.Code && _pairing is not null;
        ConfirmationView.IsVisible = _state.Stage == Stage.Confirmation;
    }

    private void Arrange()
    {
        bool stacked = ContentGrid.Bounds.Width < StackedBelowWidth;
        bool beside = !stacked && ControlsColumn.IsVisible;
        string layout = $"{beside}|{stacked}";
        if (layout == _layout)
        {
            return;
        }
        _layout = layout;
        ContentGrid.ColumnDefinitions[1].Width = new GridLength(beside ? ControlsWidth : 0);
        ContentGrid.ColumnSpacing = beside ? ColumnGap : 0;
        ContentGrid.RowSpacing = stacked && ControlsColumn.IsVisible ? ColumnGap : 0;
        Grid.SetColumn(ControlsColumn, stacked ? 0 : 1);
        Grid.SetRow(ControlsColumn, stacked ? 1 : 0);
    }

    private void FitStage()
    {
        Thickness margin = ((Grid)Scroller.Content!).Margin;
        double available = Scroller.Viewport.Height - margin.Top - margin.Bottom - StatusStrip.Bounds.Height
            - ((Grid)Scroller.Content!).RowSpacing;
        double width = Math.Min(PreviewColumn.Bounds.Width, Math.Max(available, 0) / StageAspect);
        StageBox.Width = width;
        StageBox.Height = width * StageAspect;
    }

    private void KeepPairingOpen()
    {
        if (_state.Stage != Stage.Code || !IsVisible)
        {
            return;
        }
        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (_pairing is not null)
        {
            QrExpires.Text = _texts.Text("console.pairing_expires", "seconds", _pairing.SecondsLeft(now).ToString(CultureInfo.CurrentCulture));
        }
        if (!PairingNeedsRenewal(now) || _openingPairing)
        {
            return;
        }
        _ = OpenPairingAsync();
    }

    private bool PairingNeedsRenewal(DateTimeOffset now)
    {
        if (_pairing is null || _pairing.SecondsLeft(now) == 0)
        {
            return true;
        }
        DateTimeOffset? open = _status.PairingExpiresAt;
        return open is null || (open.Value - _pairing.ExpiresAt).Duration() > PairingDrift;
    }

    private async Task OpenPairingAsync()
    {
        _openingPairing = true;
        try
        {
            Pairing? pairing = await _client.OpenPairingAsync(CancellationToken.None);
            if (pairing is not null)
            {
                _pairing = pairing;
                Qr.Pairing = pairing;
            }
        }
        finally
        {
            _openingPairing = false;
            ShowStage();
        }
    }

    private void OnMinimize(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximize(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    private void OnStartWithWindows(object? sender, RoutedEventArgs e)
    {
        _startup.Set(!_startup.IsEnabled);
        StartWithWindows.IsChecked = _startup.IsEnabled;
    }

    private void OnDisconnect(object? sender, RoutedEventArgs e) => _ = _client.DisconnectAsync();

    private void OnConfirm(object? sender, RoutedEventArgs e) => _ = _client.ConfirmAsync();

    private void OnReject(object? sender, RoutedEventArgs e) => _ = _client.RejectAsync();

    private void OnBack(object? sender, RoutedEventArgs e) => _ = ChooseCameraAsync(Facing.Environment);

    private void OnFront(object? sender, RoutedEventArgs e) => _ = ChooseCameraAsync(Facing.User);

    private async Task ChooseCameraAsync(Facing facing)
    {
        _videosChosen = false;
        Render();
        if (_status.VideoActive)
        {
            await _client.SetVideoSourceAsync(false);
        }
        await _client.ChangeControlsAsync("facing", facing == Facing.User ? "\"user\"" : "\"environment\"");
    }

    private void OnVideos(object? sender, RoutedEventArgs e)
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

    private void OnDetails(object? sender, RoutedEventArgs e) => RenderDetails();
}
