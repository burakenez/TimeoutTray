using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

/// <summary>Reads and writes the current user's Windows screen saver settings.</summary>
static class ScreenSaver
{
    const string DesktopKey = @"HKEY_CURRENT_USER\Control Panel\Desktop";
    const string PathValue = "SCRNSAVE.EXE";
    const uint GetTimeout = 0x0E, SetTimeout = 0x0F, GetActive = 0x10, SetActive = 0x11;
    const uint SaveAndNotify = 3;
    const uint DefaultTimeout = 600;

    /// <summary>The selected .scr file, or null if there is none.</summary>
    public static string Selected
    {
        get
        {
            string path = Registry.GetValue(DesktopKey, PathValue, null) as string;
            // Windows may store a short path (PHOTOS~1.SCR), which GetFullPath expands.
            return string.IsNullOrEmpty(path) ? null : Path.GetFullPath(path);
        }
        set { Registry.SetValue(DesktopKey, PathValue, value); }
    }

    public static bool Enabled
    {
        get { return Selected != null && Get(GetActive) != 0; }
        set
        {
            if (value)
            {
                // Without a file and a timeout, Windows would never start the screen saver.
                if (Selected == null) Selected = Path.Combine(Environment.SystemDirectory, "scrnsave.scr");
                if (Timeout == 0) Timeout = DefaultTimeout;
            }
            Check(SystemParametersInfo(SetActive, value ? 1u : 0u, IntPtr.Zero, SaveAndNotify));
        }
    }

    /// <summary>Idle time in seconds.</summary>
    public static uint Timeout
    {
        get { return Get(GetTimeout); }
        set { Check(SystemParametersInfo(SetTimeout, value, IntPtr.Zero, SaveAndNotify)); }
    }

    public static string[] Installed()
    {
        return Directory.GetFiles(Environment.SystemDirectory, "*.scr");
    }

    public static string Name(string path)
    {
        string description = File.Exists(path) ? FileVersionInfo.GetVersionInfo(path).FileDescription : null;
        return string.IsNullOrWhiteSpace(description)
            ? Path.GetFileNameWithoutExtension(path)
            : description.Replace(" Screen Saver", "");
    }

    static uint Get(uint action)
    {
        uint value;
        Check(SystemParametersInfo(action, 0, out value, 0));
        return value;
    }

    static void Check(bool success)
    {
        if (!success) throw new Win32Exception();
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SystemParametersInfo(uint action, uint param, IntPtr value, uint flags);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SystemParametersInfo(uint action, uint param, out uint value, uint flags);
}
