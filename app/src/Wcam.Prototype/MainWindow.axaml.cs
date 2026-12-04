using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Wcam.Prototype;

public sealed partial class MainWindow : Window
{
    private const double StageAspect = 9.0 / 16.0;
    private const int QrModules = 25;
    private const int QrSeed = 1383;
    private bool _frontCamera;

    public MainWindow()
    {
        InitializeComponent();
        Stage.SizeChanged += (_, args) => Stage.Height = args.NewSize.Width * StageAspect;
        DrawFakeQr();
    }

    private void OnMinimize(object? sender, RoutedEventArgs args) => WindowState = WindowState.Minimized;

    private void OnMaximize(object? sender, RoutedEventArgs args) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object? sender, RoutedEventArgs args) => Close();

    private void OnNavigate(object? sender, RoutedEventArgs args)
    {
        if (sender is not RadioButton { IsChecked: true, Tag: string page })
        {
            return;
        }
        var isCamera = page == "Câmera";
        CameraPage.IsVisible = isCamera;
        OtherPage.IsVisible = !isCamera;
        OtherTitle.Text = page;
    }

    private void OnControlChanged(object? sender, RoutedEventArgs args) => UpdateState();

    private void OnSwitchCamera(object? sender, RoutedEventArgs args)
    {
        if (SwitchToggle.IsChecked != true)
        {
            return;
        }
        SwitchToggle.IsChecked = false;
        _frontCamera = !_frontCamera;
        FrameCaption.Text = _frontCamera ? "Câmera frontal" : "Câmera traseira";
    }

    private void OnDisconnect(object? sender, RoutedEventArgs args) => SetConnected(false);

    private void OnSimulateConnect(object? sender, RoutedEventArgs args) => SetConnected(true);

    private void SetConnected(bool connected)
    {
        FakeFrame.IsVisible = connected;
        QrView.IsVisible = !connected;
        Controls.IsEnabled = connected;
        DisconnectButton.IsEnabled = connected;
        PhoneName.Text = connected ? "iPhone" : "Nenhum celular";
        PhoneLine.Text = connected ? "Conectado há 12 min" : "Leia o QR code para conectar";
        TitleState.Text = connected ? "iPhone conectado" : "Esperando o celular";
        UpdateState();
    }

    private void UpdateState()
    {
        PausedVeil.IsVisible = CameraOffToggle.IsChecked == true;
        if (QrView.IsVisible)
        {
            ShowState("Sem celular", "MarkWaiting", "Muted", "Raised");
            return;
        }
        if (CameraOffToggle.IsChecked == true)
        {
            ShowState("Câmera desligada", "MarkOff", "Warning", "WarningTint");
            return;
        }
        if (VideoToggle.IsChecked == true)
        {
            ShowState("Vídeo", "MarkVideo", "Ink", "Raised");
            return;
        }
        if (FreezeToggle.IsChecked == true)
        {
            ShowState("Congelada", "MarkFrozen", "Ink", "Raised");
            return;
        }
        ShowState("Ao vivo", "MarkLive", "Data", "PositiveTint");
    }

    private void ShowState(string text, string mark, string ink, string tint)
    {
        var inkBrush = Brush(ink);
        StateText.Text = text;
        StateText.Foreground = inkBrush;
        StateMark.Foreground = inkBrush;
        StateMark.Data = (Geometry)Resource(mark);
        StatePill.Background = Brush(tint);
    }

    private void DrawFakeQr()
    {
        var random = new Random(QrSeed);
        var cell = QrCanvas.Width / QrModules;
        for (var row = 0; row < QrModules; row++)
        {
            for (var column = 0; column < QrModules; column++)
            {
                if (!IsQrModuleDark(row, column, random))
                {
                    continue;
                }
                var module = new Rectangle { Width = cell, Height = cell, Fill = Brushes.Black };
                Canvas.SetLeft(module, column * cell);
                Canvas.SetTop(module, row * cell);
                QrCanvas.Children.Add(module);
            }
        }
    }

    private static bool IsQrModuleDark(int row, int column, Random random)
    {
        var finder = FinderModule(row, column) ?? FinderModule(row, column - (QrModules - 7))
            ?? FinderModule(row - (QrModules - 7), column);
        if (finder is { } isDark)
        {
            return isDark;
        }
        var nearFinder = (row < 8 && column < 8) || (row < 8 && column >= QrModules - 8)
            || (row >= QrModules - 8 && column < 8);
        return !nearFinder && random.Next(2) == 0;
    }

    private static bool? FinderModule(int row, int column)
    {
        if (row is < 0 or > 6 || column is < 0 or > 6)
        {
            return null;
        }
        var ring = Math.Max(Math.Abs(row - 3), Math.Abs(column - 3));
        return ring != 2;
    }

    private IBrush Brush(string key) => (IBrush)Resource(key);

    private object Resource(string key) =>
        this.TryFindResource(key, ActualThemeVariant, out var value) && value is not null
            ? value
            : throw new InvalidOperationException($"Missing resource {key}");
}
