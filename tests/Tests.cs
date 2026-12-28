using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

/// <summary>
/// Drives the real tray menu against the real power plan and screen saver settings, then restores the original values.
/// Results are cross-checked with powercfg rather than with the app's own reader.
/// </summary>
static class Tests
{
    const string RunKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run";
    const string DesktopKey = @"HKEY_CURRENT_USER\Control Panel\Desktop";
    static readonly string[] SaverValues = { "SCRNSAVE.EXE", "ScreenSaveActive", "ScreenSaveTimeOut" };
    const int TrayMessage = 0x800, LeftUp = 0x202, RightUp = 0x205;

    [STAThread]
    static int Main(string[] args)
    {
        Timeouts screen = PowerSettings.Screen, sleep = PowerSettings.Sleep;
        object run = Registry.GetValue(RunKey, "TimeoutTray", null);
        object[] saver = SaverValues.Select(v => Registry.GetValue(DesktopKey, v, null)).ToArray();
        bool saverEnabled = ScreenSaver.Enabled;
        uint saverTimeout = ScreenSaver.Timeout;
        try
        {
            Formatting();
            Menu(args.Length > 0 ? args[0] : null);
            Console.WriteLine("All tests passed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("FAILED: " + ex);
            return 1;
        }
        finally
        {
            PowerSettings.Screen = screen;
            PowerSettings.Sleep = sleep;
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            {
                if (run == null) key.DeleteValue("TimeoutTray", false);
                else key.SetValue("TimeoutTray", run);
            }
            ScreenSaver.Enabled = saverEnabled;
            ScreenSaver.Timeout = saverTimeout;
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Desktop"))
                for (int i = 0; i < SaverValues.Length; i++)
                {
                    if (saver[i] == null) key.DeleteValue(SaverValues[i], false);
                    else key.SetValue(SaverValues[i], saver[i]);
                }
        }
    }

    static void Formatting()
    {
        Equal("Never", TrayApp.Format(0));
        Equal("1 minute", TrayApp.Format(60));
        Equal((1.5).ToString() + " minutes", TrayApp.Format(90));
        Equal("120 minutes", TrayApp.Format(7200));
        Equal("Never plugged in, 10 minutes on battery", TrayApp.Describe(new Timeouts(0, 600), true));
        Equal("Never", TrayApp.Describe(new Timeouts(0, 600), false));
        Equal("10 minutes", TrayApp.Describe(new Timeouts(600, 600), true));
    }

    static void Menu(string screenshot)
    {
        TrayApp app = new TrayApp();
        NotifyIcon icon = (NotifyIcon)Field(app, "icon");
        ContextMenuStrip menu = icon.ContextMenuStrip;
        IntPtr window = ((NativeWindow)Field(icon, "window")).Handle;
        ToolStripMenuItem screenMenu = Find(menu.Items, "Screen timeout");
        ToolStripMenuItem sleepMenu = Find(menu.Items, "Sleep timeout");
        ToolStripMenuItem presets = Find(menu.Items, "Presets");

        foreach (int click in new[] { LeftUp, RightUp })
        {
            // Changed behind the menu's back: opening it must pick up the new value.
            uint seconds = click == LeftUp ? 120u : 180u;
            PowerSettings.Screen = new Timeouts(seconds, seconds);
            SendMessage(window, TrayMessage, IntPtr.Zero, (IntPtr)click);
            Equal(true, menu.Visible);
            Equal("Screen: " + TrayApp.Format(seconds), menu.Items[0].Text);
            Equal(TrayApp.Format(seconds), Checked(screenMenu));
            menu.Close();
        }

        bool dark = 0.Equals(Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 1));
        Equal(dark && !SystemInformation.HighContrast, menu.Renderer is DarkRenderer);
        Equal(menu.Renderer, screenMenu.DropDown.Renderer);

        foreach (ToolStripMenuItem item in screenMenu.DropDownItems.Cast<ToolStripMenuItem>().ToArray())
        {
            item.PerformClick();
            Equal(item.Text, Checked(screenMenu));
            PlanIs("SUB_VIDEO", "VIDEOIDLE", (uint)item.Tag);
        }
        foreach (ToolStripMenuItem item in sleepMenu.DropDownItems.Cast<ToolStripMenuItem>().ToArray())
        {
            item.PerformClick();
            Equal(item.Text, Checked(sleepMenu));
            PlanIs("SUB_SLEEP", "STANDBYIDLE", (uint)item.Tag);
        }

        Preset(presets, "Work", 900, 3600);
        Preset(presets, "Never Off", 0, 0);
        Preset(presets, "Quick Off", 60, 300);
        Equal("Screen: 1 minute\nSleep: 5 minutes", icon.Text);

        Saver(menu);

        ToolStripMenuItem startup = Find(menu.Items, "Start with Windows");
        bool before = startup.Checked;
        startup.PerformClick();
        Equal(!before, startup.Checked);
        Equal(!before, Registry.GetValue(RunKey, "TimeoutTray", null) != null);
        startup.PerformClick();
        Equal(before, startup.Checked);

        if (screenshot != null)
        {
            menu.Show(100, 100);
            screenMenu.Select();
            screenMenu.ShowDropDown();
            Application.DoEvents();
            ToolStripDropDown sub = screenMenu.DropDown;
            using (Bitmap b = new Bitmap(menu.Width + sub.Width + 40, Math.Max(menu.Height, sub.Height)))
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.Gray);
                menu.DrawToBitmap(b, new Rectangle(Point.Empty, menu.Size));
                sub.DrawToBitmap(b, new Rectangle(new Point(menu.Width, 0), sub.Size));
                g.DrawIcon(icon.Icon, menu.Width + sub.Width + 10, 10);
                b.Save(screenshot);
            }
            menu.Close();
        }

        bool exited = false;
        app.ThreadExit += delegate { exited = true; };
        Find(menu.Items, "Exit").PerformClick();
        Equal(true, exited);
    }

    static void Saver(ContextMenuStrip menu)
    {
        ToolStripMenuItem use = Find(menu.Items, "Use screen saver");
        ToolStripMenuItem select = Find(menu.Items, "Select screen saver");
        ToolStripMenuItem timeout = Find(menu.Items, "Screen saver timeout");

        // Turning it on with nothing configured must give a screen saver that really starts.
        ScreenSaver.Enabled = false;
        ScreenSaver.Timeout = 0;
        Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true).DeleteValue("SCRNSAVE.EXE", false);
        use.PerformClick();
        Equal(true, use.Checked);
        Equal("Screen saver: Blank, 10 minutes", menu.Items[2].Text);

        foreach (ToolStripMenuItem item in timeout.DropDownItems.Cast<ToolStripMenuItem>().ToArray())
        {
            item.PerformClick();
            Equal(item.Text, Checked(timeout));
            Equal(item.Tag.ToString(), Registry.GetValue(DesktopKey, "ScreenSaveTimeOut", null));
        }

        use.PerformClick();
        Equal(false, use.Checked);
        Equal("0", Registry.GetValue(DesktopKey, "ScreenSaveActive", null));
        Equal("Screen saver: Off", menu.Items[2].Text);

        // Selecting one turns the screen saver on.
        foreach (ToolStripMenuItem item in select.DropDownItems.Cast<ToolStripMenuItem>().ToArray())
        {
            item.PerformClick();
            Equal(item.Text, Checked(select));
            Equal(true, use.Checked);
            Equal(item.Tag, Registry.GetValue(DesktopKey, "SCRNSAVE.EXE", null));
            Equal("1", Registry.GetValue(DesktopKey, "ScreenSaveActive", null));
        }

        // A missing file must not break the menu.
        ScreenSaver.Selected = @"C:\missing\Gone.scr";
        use.PerformClick();
        use.PerformClick();
        Equal("Screen saver: Gone, 60 minutes", menu.Items[2].Text);
    }

    static void Preset(ToolStripMenuItem presets, string name, uint screen, uint sleep)
    {
        Find(presets.DropDownItems, name).PerformClick();
        PlanIs("SUB_VIDEO", "VIDEOIDLE", screen);
        PlanIs("SUB_SLEEP", "STANDBYIDLE", sleep);
    }

    static void PlanIs(string subgroup, string setting, uint seconds)
    {
        ProcessStartInfo info = new ProcessStartInfo("powercfg", "/query SCHEME_CURRENT " + subgroup + " " + setting);
        info.UseShellExecute = false;
        info.RedirectStandardOutput = true;
        using (Process p = Process.Start(info))
        {
            // The last two hex values are plugged in and battery, in every display language.
            string[] hex = Regex.Matches(p.StandardOutput.ReadToEnd(), "0x([0-9a-f]{8})")
                .Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
            Equal(seconds, Convert.ToUInt32(hex[hex.Length - 2], 16));
            Equal(seconds, Convert.ToUInt32(hex[hex.Length - 1], 16));
        }
    }

    static ToolStripMenuItem Find(ToolStripItemCollection items, string prefix)
    {
        return items.OfType<ToolStripMenuItem>().Single(i => i.Text.StartsWith(prefix));
    }

    static string Checked(ToolStripMenuItem parent)
    {
        return parent.DropDownItems.Cast<ToolStripMenuItem>().Single(i => i.Checked).Text;
    }

    static object Field(object target, string name)
    {
        return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    static void Equal<T>(T expected, T actual)
    {
        if (!Equals(expected, actual)) throw new Exception("expected <" + expected + ">, got <" + actual + ">");
    }

    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr window, int message, IntPtr w, IntPtr l);
}
