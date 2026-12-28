using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

/// <summary>The tray icon and its menu.</summary>
class TrayApp : ApplicationContext
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunValue = "TimeoutTray";

    readonly NotifyIcon icon = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly ToolStripMenuItem screenStatus = new ToolStripMenuItem { Enabled = false };
    readonly ToolStripMenuItem sleepStatus = new ToolStripMenuItem { Enabled = false };
    readonly ToolStripMenuItem screenMenu;
    readonly ToolStripMenuItem sleepMenu;
    readonly ToolStripMenuItem startup;

    public TrayApp()
    {
        screenMenu = TimeoutMenu("Screen timeout", new uint[] { 1, 2, 3, 5, 10, 15, 30, 60, 0 },
            delegate(uint s) { PowerSettings.Screen = new Timeouts(s, s); });
        sleepMenu = TimeoutMenu("Sleep timeout", new uint[] { 5, 10, 15, 20, 30, 45, 60, 120, 0 },
            delegate(uint s) { PowerSettings.Sleep = new Timeouts(s, s); });

        ToolStripMenuItem presets = new ToolStripMenuItem("Presets");
        AddPreset(presets, "Work", 15, 60);
        AddPreset(presets, "Quick Off", 1, 5);
        AddPreset(presets, "Never Off", 0, 0);

        startup = Item("Start with Windows", ToggleStartup);

        menu.Items.AddRange(new ToolStripItem[] {
            screenStatus, sleepStatus, new ToolStripSeparator(),
            screenMenu, sleepMenu, presets, new ToolStripSeparator(),
            startup,
            Item("Open Windows Power Settings", delegate { Process.Start("ms-settings:powersleep"); }),
            new ToolStripSeparator(),
            Item("Exit", ExitThread)
        });
        menu.Opening += delegate { RefreshStatus(); };

        icon.Icon = DrawIcon();
        icon.ContextMenuStrip = menu;
        icon.MouseUp += delegate(object sender, MouseEventArgs e)
        {
            // NotifyIcon opens its menu only on right-click. This private method is the same
            // path, and it handles focus so the menu closes when the user clicks elsewhere.
            if (e.Button == MouseButtons.Left)
                typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(icon, null);
        };
        // Keeps the tooltip right when settings were changed outside this app.
        icon.MouseMove += delegate { if (!menu.Visible) RefreshStatus(); };
        RefreshStatus();
        icon.Visible = true;
    }

    protected override void ExitThreadCore()
    {
        icon.Visible = false;
        icon.Dispose();
        base.ExitThreadCore();
    }

    void RefreshStatus()
    {
        try
        {
            PowerStatus power = SystemInformation.PowerStatus;
            bool onBattery = power.PowerLineStatus == PowerLineStatus.Offline;
            bool hasBattery = (power.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0;
            Timeouts screen = PowerSettings.Screen, sleep = PowerSettings.Sleep;
            uint screenNow = onBattery ? screen.Battery : screen.PluggedIn;
            uint sleepNow = onBattery ? sleep.Battery : sleep.PluggedIn;

            screenStatus.Text = "Screen: " + Describe(screen, hasBattery);
            sleepStatus.Text = "Sleep: " + Describe(sleep, hasBattery);
            // Tooltips are limited to 63 characters, so show only the source in use.
            icon.Text = "Screen: " + Format(screenNow) + "\nSleep: " + Format(sleepNow);
            CheckActive(screenMenu, screenNow);
            CheckActive(sleepMenu, sleepNow);
        }
        catch (Win32Exception ex)
        {
            screenStatus.Text = "Cannot read power settings";
            sleepStatus.Text = ex.Message;
            icon.Text = "TimeoutTray: cannot read power settings";
            CheckActive(screenMenu, null);
            CheckActive(sleepMenu, null);
        }
        startup.Checked = StartsWithWindows();
    }

    static void CheckActive(ToolStripMenuItem parent, uint? seconds)
    {
        foreach (ToolStripMenuItem item in parent.DropDownItems)
            item.Checked = seconds.HasValue && (uint)item.Tag == seconds.Value;
    }

    internal static string Describe(Timeouts t, bool hasBattery)
    {
        return t.PluggedIn == t.Battery || !hasBattery
            ? Format(t.PluggedIn)
            : Format(t.PluggedIn) + " plugged in, " + Format(t.Battery) + " on battery";
    }

    internal static string Format(uint seconds)
    {
        if (seconds == 0) return "Never";
        if (seconds == 60) return "1 minute";
        return (seconds / 60.0).ToString("0.##") + " minutes";
    }

    ToolStripMenuItem TimeoutMenu(string text, uint[] minutes, Action<uint> apply)
    {
        ToolStripMenuItem parent = new ToolStripMenuItem(text);
        foreach (uint m in minutes)
        {
            uint seconds = m * 60;
            ToolStripMenuItem item = Item(Format(seconds), delegate { apply(seconds); });
            item.Tag = seconds;
            parent.DropDownItems.Add(item);
        }
        return parent;
    }

    void AddPreset(ToolStripMenuItem parent, string name, uint screenMinutes, uint sleepMinutes)
    {
        uint screen = screenMinutes * 60, sleep = sleepMinutes * 60;
        string text = name + " (screen " + Format(screen).ToLower() + ", sleep " + Format(sleep).ToLower() + ")";
        parent.DropDownItems.Add(Item(text, delegate
        {
            PowerSettings.Screen = new Timeouts(screen, screen);
            PowerSettings.Sleep = new Timeouts(sleep, sleep);
        }));
    }

    /// <summary>A menu item that reports failures (such as a group policy block) to the user.</summary>
    ToolStripMenuItem Item(string text, Action action)
    {
        return new ToolStripMenuItem(text, null, delegate
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "TimeoutTray", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            RefreshStatus();
        });
    }

    static string StartupCommand
    {
        get { return "\"" + Application.ExecutablePath + "\""; }
    }

    static bool StartsWithWindows()
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
            return key != null && StartupCommand.Equals(key.GetValue(RunValue) as string, StringComparison.OrdinalIgnoreCase);
    }

    static void ToggleStartup()
    {
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (StartsWithWindows()) key.DeleteValue(RunValue, false);
            else key.SetValue(RunValue, StartupCommand);
        }
    }

    /// <summary>White power symbol on a blue disc, readable on light and dark taskbars.</summary>
    static Icon DrawIcon()
    {
        int size = SystemInformation.SmallIconSize.Width;
        using (Bitmap bitmap = new Bitmap(size, size))
        {
            using (Graphics g = Graphics.FromImage(bitmap))
            using (Brush blue = new SolidBrush(Color.FromArgb(0, 120, 212)))
            using (Pen white = new Pen(Color.White, size / 9f))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillEllipse(blue, 0, 0, size - 1, size - 1);
                float c = (size - 1) / 2f, r = size * 0.26f;
                g.DrawArc(white, c - r, c - r, 2 * r, 2 * r, -50, 280);
                g.DrawLine(white, c, size * 0.16f, c, c);
            }
            // The handle lives as long as the process, so it is never destroyed.
            return Icon.FromHandle(bitmap.GetHicon());
        }
    }
}
