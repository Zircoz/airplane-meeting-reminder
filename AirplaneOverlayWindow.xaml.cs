using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MeetingReminder;

public partial class AirplaneOverlayWindow : Window
{
    private const int GWL_EXSTYLE       = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_LAYERED     = 0x00080000;

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    public AirplaneOverlayWindow(string meetingTitle, int minutesUntil, double flightDuration, double flightHeightRatio)
    {
        InitializeComponent();

        var screen = System.Windows.Forms.Screen.PrimaryScreen!;
        var sf = screen.Bounds;
        const double windowHeight = 220;

        Left   = sf.Left;
        Top    = sf.Top + sf.Height * flightHeightRatio;
        Width  = sf.Width;
        Height = windowHeight;

        RootCanvas.Width  = sf.Width;
        RootCanvas.Height = windowHeight;

        BannerText.Text = $"{meetingTitle} in {minutesUntil} min";

        // Make the window click-through as soon as the HWND exists
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            SetWindowLong(hwnd, GWL_EXSTYLE,
                GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_TRANSPARENT | WS_EX_LAYERED);
        };

        Loaded += (_, _) => StartAnimation(sf.Width, flightDuration);
    }

    private void StartAnimation(double screenWidth, double flightDuration)
    {
        // Fly from off-left to off-right
        var flyAnim = new DoubleAnimation(-650, screenWidth + 50,
            new Duration(TimeSpan.FromSeconds(flightDuration)));

        // Fade out in the last 0.6 seconds
        var fadeAnim = new DoubleAnimation(1.0, 0.0,
            new Duration(TimeSpan.FromSeconds(0.6)))
        {
            BeginTime = TimeSpan.FromSeconds(Math.Max(0, flightDuration - 0.6))
        };
        fadeAnim.Completed += (_, _) => Close();

        PanelTranslate.BeginAnimation(TranslateTransform.XProperty, flyAnim);
        AirplanePanel.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
    }
}
