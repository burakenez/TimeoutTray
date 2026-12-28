using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

/// <summary>A timeout in seconds for each power source. 0 means never.</summary>
struct Timeouts
{
    public uint PluggedIn;
    public uint Battery;

    public Timeouts(uint pluggedIn, uint battery)
    {
        PluggedIn = pluggedIn;
        Battery = battery;
    }
}

/// <summary>Reads and writes timeouts in the active Windows power plan.</summary>
static class PowerSettings
{
    static readonly Guid VideoSubgroup = new Guid("7516b95f-f776-4464-8c53-06167f40cc99");
    static readonly Guid VideoIdle = new Guid("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e");
    static readonly Guid SleepSubgroup = new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20");
    static readonly Guid StandbyIdle = new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da");

    public static Timeouts Screen
    {
        get { return Read(VideoSubgroup, VideoIdle); }
        set { Write(VideoSubgroup, VideoIdle, value); }
    }

    public static Timeouts Sleep
    {
        get { return Read(SleepSubgroup, StandbyIdle); }
        set { Write(SleepSubgroup, StandbyIdle, value); }
    }

    static Timeouts Read(Guid subgroup, Guid setting)
    {
        Guid scheme = ActiveScheme();
        Timeouts t;
        Check(PowerReadACValueIndex(IntPtr.Zero, ref scheme, ref subgroup, ref setting, out t.PluggedIn));
        Check(PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref subgroup, ref setting, out t.Battery));
        return t;
    }

    static void Write(Guid subgroup, Guid setting, Timeouts t)
    {
        Guid scheme = ActiveScheme();
        Check(PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref subgroup, ref setting, t.PluggedIn));
        Check(PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref subgroup, ref setting, t.Battery));
        // Windows only applies edited values once the plan is activated again.
        Check(PowerSetActiveScheme(IntPtr.Zero, ref scheme));
    }

    static Guid ActiveScheme()
    {
        IntPtr p;
        Check(PowerGetActiveScheme(IntPtr.Zero, out p));
        try { return (Guid)Marshal.PtrToStructure(p, typeof(Guid)); }
        finally { LocalFree(p); }
    }

    static void Check(uint error)
    {
        if (error != 0) throw new Win32Exception((int)error);
    }

    [DllImport("powrprof.dll")]
    static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);
    [DllImport("powrprof.dll")]
    static extern uint PowerSetActiveScheme(IntPtr root, ref Guid scheme);
    [DllImport("powrprof.dll")]
    static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid subgroup, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")]
    static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid subgroup, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")]
    static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid scheme, ref Guid subgroup, ref Guid setting, uint value);
    [DllImport("powrprof.dll")]
    static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid scheme, ref Guid subgroup, ref Guid setting, uint value);
    [DllImport("kernel32.dll")]
    static extern IntPtr LocalFree(IntPtr p);
}
