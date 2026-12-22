using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MusicFolderPlayer;

internal static class FileAssociations
{
    const string AppName = "Music Folder Player";
    const string ProgId = "MusicFolderPlayer.Audio";
    const string Capabilities = @"Software\MusicFolderPlayer\Capabilities";
    const string ApplicationKey = @"Software\Classes\Applications\MusicFolderPlayer.exe";
    const string OpenCommand = @"\shell\open\command";

    public static void OpenSettings()
    {
        RegisterCurrentCopy();
        Process.Start(new ProcessStartInfo("ms-settings:defaultapps?registeredAppUser=" + Uri.EscapeDataString(AppName))
        { UseShellExecute = true });
    }

    static string CurrentExecutable()
    {
        string exe = Environment.ProcessPath ?? throw new IOException("Cesta k aplikaci není dostupná.");
        if (!Path.GetFileName(exe).Equals("MusicFolderPlayer.exe", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Pro registraci spusť MusicFolderPlayer.exe.");
        return exe;
    }

    static string DocumentIconPath => Path.Combine(Settings.DirectoryPath, "audio-document-v1.ico");
    static string CommandFor(string exe) => $"\"{exe}\" \"%1\"";
    static string IconFor(string path) => $"\"{path}\",0";

    public static void RefreshExistingRegistration()
    {
        string exe = CurrentExecutable();
        using var root = Registry.CurrentUser;
        string? Read(string key)
        {
            using var entry = root.OpenSubKey(key);
            return entry?.GetValue(null) as string;
        }
        const string documentKey = @"Software\Classes\" + ProgId;
        string? application = Read(ApplicationKey + OpenCommand);
        string? document = Read(documentKey + OpenCommand);
        if (application == null && document == null) return;

        string command = CommandFor(exe);
        string icon = IconFor(DocumentIconPath);
        if (string.Equals(application, command, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(document, command, StringComparison.OrdinalIgnoreCase) &&
            Read(documentKey + @"\DefaultIcon") == icon && Read(ApplicationKey + @"\DefaultIcon") == icon &&
            File.Exists(DocumentIconPath)) return;
        RegisterCurrentCopy();
    }

    public static void RegisterCurrentCopy()
    {
        string exe = CurrentExecutable();
        Directory.CreateDirectory(Settings.DirectoryPath);
        string temporary = DocumentIconPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using var source = typeof(FileAssociations).Assembly.GetManifestResourceStream("MusicFolderPlayer.AudioDocument.ico")
                ?? throw new IOException("Chybí ikona hudebních souborů.");
            using (var destination = File.Create(temporary)) source.CopyTo(destination);
            File.Move(temporary, DocumentIconPath, true);
        }
        finally { File.Delete(temporary); }
        using var root = Registry.CurrentUser;
        WriteRegistration(root, exe, DocumentIconPath);
        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
    }

    internal static void WriteRegistration(RegistryKey root, string exe, string documentIcon)
    {
        const string classes = @"Software\Classes\";
        string command = CommandFor(exe);
        string icon = IconFor(documentIcon);
        void Set(string key, string? name, string value)
        {
            using var entry = root.CreateSubKey(key);
            entry.SetValue(name, value, RegistryValueKind.String);
        }
        Set(classes + ProgId, null, "Hudební soubor");
        Set(classes + ProgId + @"\DefaultIcon", null, icon);
        Set(classes + ProgId + @"\shell\open\command", null, command);
        const string application = ApplicationKey;
        Set(application, "FriendlyAppName", AppName);
        Set(application + @"\DefaultIcon", null, icon);
        Set(application + @"\shell\open\command", null, command);
        Set(Capabilities, "ApplicationName", AppName);
        Set(Capabilities, "ApplicationDescription", "Přehrávání hudebních souborů a složek");
        Set(Capabilities, "ApplicationIcon", IconFor(exe));
        foreach (string extension in LibraryService.Extensions)
        {
            Set(Capabilities + @"\FileAssociations", extension, ProgId);
            Set(application + @"\SupportedTypes", extension, "");
            using var candidates = root.CreateSubKey(classes + extension + @"\OpenWithProgids");
            candidates.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
        }
        Set(@"Software\RegisteredApplications", AppName, Capabilities);
    }

    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);
}
