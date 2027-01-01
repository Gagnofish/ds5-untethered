// SPDX-License-Identifier: GPL-3.0-or-later
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Kopru.Core.Bridge;

internal static class Program
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Device
    {
        public ushort Page, Usage;
        public uint Flags;
        public nint Target;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRegisteredRawInputDevices([Out] Device[] devices, ref uint count, uint size);

    // Ask Windows about this process only. Never inspect input data or generate events.
    private static void Check(Window window, string phase, bool expected)
    {
        nint hwnd = window.TryGetPlatformHandle()?.Handle ?? 0;
        if (hwnd == 0) throw new Exception("Missing HWND at " + phase);
        Device[] devices = new Device[32];
        uint count = (uint)devices.Length;
        uint result = GetRegisteredRawInputDevices(devices, ref count, (uint)Marshal.SizeOf<Device>());
        if (result == uint.MaxValue) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        foreach (int usage in new[] { 2, 6 })
        {
            var matches = devices.Take((int)result).Where(d => d.Page == 1 && d.Usage == usage).ToArray();
            if (matches.Length != (expected ? 1 : 0) || matches.Any(d => d.Target != hwnd || d.Flags != 0x100))
                throw new Exception($"Unexpected registration for usage {usage} at {phase}");
        }
        Console.WriteLine($"{phase} passed. Window visible = {window.IsVisible}, keyboard and mouse INPUTSINK = {expected}");
    }

    [STAThread]
    public static void Main()
    {
        AppBuilder.Configure<Application>().UsePlatformDetect().SetupWithoutStarting();
        var window = new Window { Width = 320, Height = 180, Title = "Feedback registration check" };
        var type = typeof(Kopru.App.App).Assembly.GetType("Kopru.App.Services.KeyboardMouseFeedback", true)!;
        var feedback = Activator.CreateInstance(type, window, Array.Empty<BridgeHost>())!;
        var enable = type.GetMethod("SetEnabled")!.CreateDelegate<Action<bool>>(feedback);
        try
        {
            Check(window, "Default", false);
            enable(true);
            Check(window, "Startup before Show", true);
            window.Show();
            Check(window, "Shown", true);
            window.Hide();
            enable(true);
            Check(window, "Hidden in tray", true);
            window.Show();
            Check(window, "Restored", true);
            window.Hide();
            enable(false);
            Check(window, "Disabled while hidden", false);
            enable(true);
            Check(window, "Re-enabled while hidden", true);
        }
        finally
        {
            enable(false);
            Check(window, "Shutdown", false);
            window.Close();
        }
    }
}
