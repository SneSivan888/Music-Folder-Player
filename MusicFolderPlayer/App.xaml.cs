using System.IO;
using System.Windows;

namespace MusicFolderPlayer;

public partial class App : Application
{
    public bool CreateMainWindowOnStartup { get; set; } = true;
    PlayerInstance? instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            Log(args.Exception);
            MessageBox.Show(args.Exception.Message, "Music Folder Player");
            args.Handled = true;
        };
        base.OnStartup(e);
        if (!CreateMainWindowOnStartup) return;

        if (e.Args is ["--register-file-types"])
        {
            try { FileAssociations.RegisterCurrentCopy(); Shutdown(0); }
            catch (Exception ex) { Log(ex); Shutdown(1); }
            return;
        }

        var files = e.Args.Select(path => Path.IsPathFullyQualified(path) ? path : Path.Combine(Environment.CurrentDirectory, path)).ToArray();
        instance = new PlayerInstance();
        if (!instance.IsFirst)
        {
            try { instance.Forward(files); }
            catch (Exception ex)
            {
                Log(ex);
                MessageBox.Show("Otevřený přehrávač neodpověděl. Zkus soubor otevřít znovu.", "Music Folder Player");
            }
            Shutdown();
            return;
        }

        var window = new MainWindow();
        window.StartupFiles = files;
        instance.FilesReceived += window.ReceiveFiles;
        if (Environment.GetEnvironmentVariable("MUSIC_FOLDER_PLAYER_DATA") == null)
        {
            try { FileAssociations.RefreshExistingRegistration(); }
            catch (Exception ex)
            {
                Log(ex);
                window.RegistrationNotice = "Windows neaktualizoval otevírání skladeb. Použij nabídku ⋯ → Výchozí přehrávač ve Windows…";
            }
        }
        window.Show();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        instance?.Dispose();
        base.OnExit(e);
    }
    public static void Log(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(Settings.DirectoryPath);
            File.AppendAllText(Path.Combine(Settings.DirectoryPath, "errors.log"), $"{DateTime.Now:u} {ex}\n");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        foreach (var window in Windows.OfType<MainWindow>()) window.ViewModel.SavePlayback();
        base.OnSessionEnding(e);
    }
}
