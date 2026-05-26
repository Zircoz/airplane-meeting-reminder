using System.Drawing;
using System.Windows;
using System.Windows.Forms;

namespace MeetingReminder;

public class TrayIconController : IDisposable
{
  private readonly NotifyIcon _notifyIcon;
  private readonly AppController _controller;

  public TrayIconController(AppController controller)
  {
    _controller = controller;

    _notifyIcon = new NotifyIcon
    {
      Text = "MeetingReminder",
      Visible = true,
      Icon = LoadIcon()
    };

    _notifyIcon.DoubleClick += (_, _) => Dispatch(_controller.TestAirplane);

    BuildContextMenu();
  }

  private void BuildContextMenu()
  {
    var menu = new ContextMenuStrip();

    var speedMenu = new ToolStripMenuItem("Plane speed");
    ToolStripMenuItem MakeSpeedItem(string label, double speed)
    {
      var item = new ToolStripMenuItem(label, null, (_, _) => Dispatch(() => _controller.FlightDuration = speed));
      item.Checked = Math.Abs(_controller.FlightDuration - speed) < 0.01;
      return item;
    }
    var slow = MakeSpeedItem("Slow", AppController.SlowSpeed);
    var normal = MakeSpeedItem("Normal", AppController.NormalSpeed);
    var fast = MakeSpeedItem("Fast", AppController.FastSpeed);
    speedMenu.DropDownItems.AddRange([slow, normal, fast]);

    speedMenu.DropDownOpened += (_, _) =>
    {
      slow.Checked = Math.Abs(_controller.FlightDuration - AppController.SlowSpeed) < 0.01;
      normal.Checked = Math.Abs(_controller.FlightDuration - AppController.NormalSpeed) < 0.01;
      fast.Checked = Math.Abs(_controller.FlightDuration - AppController.FastSpeed) < 0.01;
    };

    var alertMenu = new ToolStripMenuItem("Alert timing");
    ToolStripMenuItem MakeAlertItem(string label, int minutes)
    {
      var item = new ToolStripMenuItem(label, null, (_, _) => Dispatch(() => _controller.AlertMinutesBefore = minutes));
      item.Checked = _controller.AlertMinutesBefore == minutes;
      return item;
    }
    var alert15 = MakeAlertItem("15 min before", AppController.Alert15Min);
    var alert10 = MakeAlertItem("10 min before", AppController.Alert10Min);
    var alert5 = MakeAlertItem("5 min before", AppController.Alert5Min);
    alertMenu.DropDownItems.AddRange([alert15, alert10, alert5]);

    alertMenu.DropDownOpened += (_, _) =>
    {
      alert15.Checked = _controller.AlertMinutesBefore == AppController.Alert15Min;
      alert10.Checked = _controller.AlertMinutesBefore == AppController.Alert10Min;
      alert5.Checked = _controller.AlertMinutesBefore == AppController.Alert5Min;
    };

    var heightMenu = new ToolStripMenuItem("Flight height");
    ToolStripMenuItem MakeHeightItem(string label, double ratio)
    {
      var item = new ToolStripMenuItem(label, null, (_, _) => Dispatch(() => _controller.FlightHeightRatio = ratio));
      item.Checked = Math.Abs(_controller.FlightHeightRatio - ratio) < 0.001;
      return item;
    }
    var high = MakeHeightItem("High", AppController.HeightHigh);
    var middle = MakeHeightItem("Middle", AppController.HeightMiddle);
    var low = MakeHeightItem("Low", AppController.HeightLow);
    heightMenu.DropDownItems.AddRange([high, middle, low]);

    heightMenu.DropDownOpened += (_, _) =>
    {
      high.Checked = Math.Abs(_controller.FlightHeightRatio - AppController.HeightHigh) < 0.001;
      middle.Checked = Math.Abs(_controller.FlightHeightRatio - AppController.HeightMiddle) < 0.001;
      low.Checked = Math.Abs(_controller.FlightHeightRatio - AppController.HeightLow) < 0.001;
    };

    menu.Items.Add(speedMenu);
    menu.Items.Add(alertMenu);
    menu.Items.Add(heightMenu);
    menu.Items.Add(new ToolStripSeparator());

    menu.Items.Add(new ToolStripMenuItem("Test airplane", null,
        (_, _) => Dispatch(_controller.TestAirplane)));

    var loggingMenu = new ToolStripMenuItem("Logging");
    var enableLoggingItem = new ToolStripMenuItem("Enable logging")
    {
      Checked = _controller.LoggingEnabled,
      CheckOnClick = true
    };
    enableLoggingItem.Click += (_, _) => Dispatch(() => _controller.LoggingEnabled = enableLoggingItem.Checked);

    var openLogItem = new ToolStripMenuItem("Open log file", null,
        (_, _) => Dispatch(Logger.OpenLogFile));

    loggingMenu.DropDownOpened += (_, _) =>
    {
      enableLoggingItem.Checked = _controller.LoggingEnabled;
    };
    loggingMenu.DropDownItems.Add(enableLoggingItem);
    loggingMenu.DropDownItems.Add(openLogItem);
    menu.Items.Add(loggingMenu);

    menu.Items.Add(new ToolStripSeparator());

    menu.Items.Add(new ToolStripMenuItem("Quit MeetingReminder", null,
        (_, _) => Dispatch(System.Windows.Application.Current.Shutdown)));

    _notifyIcon.ContextMenuStrip = menu;
  }

  private static void Dispatch(Action action) =>
      System.Windows.Application.Current.Dispatcher.Invoke(action);

  private static Icon LoadIcon()
  {
    var uri = new Uri("pack://application:,,,/Assets/icon_32.png");
    var sri = System.Windows.Application.GetResourceStream(uri)!;
    using var bitmap = new Bitmap(sri.Stream);
    return Icon.FromHandle(bitmap.GetHicon());
  }

  public void Dispose()
  {
    _notifyIcon.Visible = false;
    _notifyIcon.Dispose();
  }
}
