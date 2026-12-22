using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Windows.Interop;

namespace MusicFolderPlayer;

// A message-only window keeps shell activations on the original WPF dispatcher,
// including while the main window is hidden behind the mini player.
internal sealed class PlayerInstance : IDisposable
{
    const int CopyData = 0x004A;
    static readonly IntPtr MessageOnly = new(-3);
    readonly string name;
    readonly Mutex mutex;
    readonly HwndSource? receiver;
    public bool IsFirst { get; }
    public event Action<string[]>? FilesReceived;

    public PlayerInstance()
    {
        string identity = $"{WindowsIdentity.GetCurrent().User}|{Process.GetCurrentProcess().SessionId}|{Environment.ProcessPath}|{Settings.DirectoryPath}";
        name = "MusicFolderPlayer." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        mutex = new Mutex(false, @"Local\" + name, out bool created);
        IsFirst = created;
        if (!created) return;
        receiver = new HwndSource(new HwndSourceParameters(name)
        {
            ParentWindow = MessageOnly, Width = 0, Height = 0, WindowStyle = 0
        });
        receiver.AddHook(Receive);
    }

    public void Forward(string[] files)
    {
        var timer = Stopwatch.StartNew();
        IntPtr window;
        while ((window = FindWindowEx(MessageOnly, IntPtr.Zero, null, name)) == IntPtr.Zero)
        {
            if (timer.ElapsedMilliseconds > 4000) throw new IOException("Přehrávač není připraven.");
            Thread.Sleep(40);
        }
        string json = JsonSerializer.Serialize(files);
        IntPtr text = Marshal.StringToHGlobalUni(json);
        try
        {
            var packet = new Packet { Tag = 1, Length = json.Length * 2, Data = text };
            if (SendMessageTimeout(window, CopyData, IntPtr.Zero, ref packet, 2, 5000, out var accepted) == IntPtr.Zero || accepted == IntPtr.Zero)
                throw new IOException("Přehrávač požadavek nepřijal.");
        }
        finally { Marshal.FreeHGlobal(text); }
    }

    IntPtr Receive(IntPtr hwnd, int message, IntPtr sender, IntPtr data, ref bool handled)
    {
        if (message != CopyData || data == IntPtr.Zero) return IntPtr.Zero;
        handled = true;
        var packet = Marshal.PtrToStructure<Packet>(data);
        if (packet.Tag != 1 || packet.Data == IntPtr.Zero || packet.Length is <= 0 or > 524288 || packet.Length % 2 != 0)
            return IntPtr.Zero;
        try
        {
            string json = Marshal.PtrToStringUni(packet.Data, packet.Length / 2)!;
            var files = JsonSerializer.Deserialize<string[]>(json);
            if (files == null || files.Any(p => string.IsNullOrEmpty(p) || !Path.IsPathFullyQualified(p))) return IntPtr.Zero;
            receiver!.Dispatcher.InvokeAsync(() => FilesReceived?.Invoke(files));
            return new IntPtr(1);
        }
        catch (JsonException) { return IntPtr.Zero; }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Packet { public nuint Tag; public int Length; public IntPtr Data; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string? className, string title);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessageTimeout(IntPtr hwnd, int msg, IntPtr sender, ref Packet data, uint flags, uint timeout, out IntPtr result);

    public void Dispose()
    {
        receiver?.Dispose();
        mutex.Dispose();
    }
}
