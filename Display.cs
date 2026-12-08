using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;

internal static class Display
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct Source { public long Adapter; public uint Id, Mode, Status; }
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct Target
    {
        public long Adapter;
        public uint Id, Mode, Technology, Rotation, Scaling, RateNumerator, RateDenominator, Ordering;
        public int Available;
        public uint Status;
    }
    // Adapter LUID has 4-byte alignment in the Windows ABI.
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct PathInfo { public Source From; public Target To; public uint Flags; }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct Header { public uint Type, Size; public long Adapter; public uint Id; }
    [StructLayout(LayoutKind.Sequential, Pack = 4, CharSet = CharSet.Unicode)]
    private struct SourceName
    {
        public Header Header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
    }
    [StructLayout(LayoutKind.Sequential, Pack = 4, CharSet = CharSet.Unicode)]
    private struct TargetName
    {
        public Header Header;
        public uint Flags, Technology;
        public ushort Manufacturer, Product;
        public uint Connector;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DevicePath;
    }

    internal sealed class Monitor
    {
        public string Source, Id, Name;
        public PathInfo Path;
        public override string ToString() { return Name + "  ·  " + Source.Replace(@"\\.\", ""); }
    }

    public static Monitor[] Active()
    {
        const uint activeOnly = 2;
        for (int attempt = 0; attempt < 4; attempt++)
        {
            uint paths, modes;
            Check(GetDisplayConfigBufferSizes(activeOnly, out paths, out modes));
            var data = new PathInfo[paths];
            var buffer = Marshal.AllocHGlobal(checked((int)modes * 64));
            try
            {
                int result = QueryDisplayConfig(activeOnly, ref paths, data, ref modes, buffer, IntPtr.Zero);
                if (result == 122) continue;
                Check(result);
                return data.Take((int)paths).Select(Describe).ToArray();
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
        throw new InvalidOperationException("显示器连接正在变化，请重试。");
    }

    private static Monitor Describe(PathInfo path)
    {
        var source = new SourceName { Header = new Header {
            Type = 1, Size = 84, Adapter = path.From.Adapter, Id = path.From.Id } };
        var target = new TargetName { Header = new Header {
            Type = 2, Size = 420, Adapter = path.To.Adapter, Id = path.To.Id } };
        Check(ReadSource(ref source));
        Check(ReadTarget(ref target));
        return new Monitor { Source = source.Name, Id = target.DevicePath,
            Name = string.IsNullOrWhiteSpace(target.Name) ? "显示器" : target.Name, Path = path };
    }

    public static void Single(string id, bool validateOnly = false)
    {
        var active = Active();
        var monitor = active.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
        if (monitor == null || string.IsNullOrEmpty(id))
            throw new InvalidOperationException("目标显示器当前不可用。请先扩展显示，再确认要保留的屏幕。");
        if (active.Length == 1) return;
        var path = monitor.Path;
        path.From.Mode = uint.MaxValue;
        path.To.Mode = uint.MaxValue;
        path.Flags = 1;
        var paths = new[] { path };
        const uint supplied = 0x20, allowChanges = 0x400;
        const uint validate = 0x40, apply = 0x80;
        Check(SetDisplayConfig(1, paths, 0, IntPtr.Zero,
            supplied | allowChanges | (validateOnly ? validate : apply)));
    }

    public static void Extend() { Check(SetDisplayConfig(0, null, 0, IntPtr.Zero, 4 | 0x80)); }

    public static void CheckAbi()
    {
        if (Marshal.SizeOf(typeof(Source)) != 20 || Marshal.SizeOf(typeof(Target)) != 48 ||
            Marshal.SizeOf(typeof(PathInfo)) != 72 || Marshal.SizeOf(typeof(SourceName)) != 84 ||
            Marshal.SizeOf(typeof(TargetName)) != 420)
            throw new InvalidOperationException("Windows display structures have unexpected sizes.");
    }

    private static void Check(int result) { if (result != 0) throw new Win32Exception(result); }

    [DllImport("user32.dll")]
    private static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
    [DllImport("user32.dll")]
    private static extern int QueryDisplayConfig(uint flags, ref uint paths, [Out] PathInfo[] data,
        ref uint modes, IntPtr modeData, IntPtr topology);
    [DllImport("user32.dll")]
    private static extern int SetDisplayConfig(uint paths, [In] PathInfo[] data, uint modes, IntPtr modeData, uint flags);
    [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")]
    private static extern int ReadSource(ref SourceName request);
    [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")]
    private static extern int ReadTarget(ref TargetName request);
}

