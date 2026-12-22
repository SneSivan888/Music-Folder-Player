using MusicFolderPlayer;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class ClassicTests
{
    static int failed;
    static void Check(bool ok, string name)
    {
        if (!ok) failed++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
    }

    static void TestEqualizer()
    {
        var settings = new Settings();
        var eq = new Equalizer();
        var tone = new SignalGenerator(44100, 2) { Frequency = 1000, Gain = .1, Type = SignalGeneratorType.Sin };
        var processor = eq.Process(tone);
        var buffer = new float[44100];
        double Level(int channel)
        {
            processor.Read(buffer, 0, buffer.Length);
            return Enumerable.Range(8000, 10000).Average(i => Math.Abs(buffer[i * 2 + channel]));
        }

        double reference = Level(0);
        settings.EqualizerGains[4] = 6;
        eq.Configure(settings);
        Check(Math.Abs(Level(0) - reference) < .001, "Disabled EQ preserves input");
        settings.EqualizerEnabled = true;
        eq.Configure(settings);
        Check(Math.Abs(Level(0) / reference - 2) < .04, "1 kHz band applies +6 dB during playback");
        settings.Preamp = -6;
        eq.Configure(settings);
        Check(Math.Abs(Level(0) / reference - 1) < .04, "Preamp offsets band gain");
        settings.Balance = 1;
        eq.Configure(settings);
        Check(Level(0) == 0 && Level(1) > .05, "Right balance attenuates only the left channel");
        settings.EqualizerGains[9] = 12;
        eq.Configure(settings);
        var mono = eq.Process(new SignalGenerator(8000, 1));
        mono.Read(buffer, 0, buffer.Length);
        Check(buffer.All(float.IsFinite), "Bands above Nyquist are skipped for low rate audio");
    }

    public static int Run()
    {
        TestEqualizer();
        var dir = Path.Combine(AppContext.BaseDirectory, "classic-results", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        Environment.SetEnvironmentVariable("MUSIC_FOLDER_PLAYER_DATA", Path.Combine(dir, "Settings"));
        var music = Path.Combine(dir, "Mix 2026");
        Directory.CreateDirectory(music);
        string file = Path.Combine(music, "Na cestě.wav");
        using (var wav = new WaveFileWriter(file, new WaveFormat(44100, 16, 2)))
        {
            var silence = new byte[44100 * 4];
            for (int i = 0; i < 32; i++) wav.Write(silence, 0, silence.Length);
        }
        new Settings { Width = 990, Height = 640, LightTheme = true, LastFolder = music, Roots = [music] }.Save();
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown, CreateMainWindowOnStartup = false };
        app.InitializeComponent();
        app.Startup += async (_, _) =>
        {
            MainWindow? main = null;
            try
            {
                main = new MainWindow();
                main.Show();
                var vm = main.ViewModel;
                await WaitFor(() => vm.Tracks.Count == 1 && !vm.AlbumView);
                Check(!vm.Settings.LightTheme && !vm.EqualizerEnabled, "Dark defaults on upgrade, sound bypassed");
                var track = vm.Tracks.Single();
                vm.StartQueue([track], 0, music);
                await WaitFor(() => vm.Audio.Playing);
                Check(vm.ChannelText == "STEREO" && track.SampleRate == 44100 && track.Bitrate > 0, "Display uses source stream metadata");
                var visualizer = LayoutTests.Descendants(main).OfType<MusicVisualizer>().Single();
                Check(visualizer.IsAnimating && visualizer.ActualWidth > 35 && visualizer.ActualHeight >= 20, "Visible display starts and occupies space during playback");
                vm.VisualizationMode=2;
                Check(!visualizer.IsAnimating, "Disabled display stops updates");
                vm.VisualizationMode=1;
                main.WindowState=WindowState.Minimized;
                await Task.Delay(150);
                Check(!visualizer.IsAnimating, "Minimizing stops display updates");
                main.WindowState=WindowState.Normal;
                vm.VisualizationMode=0;
                await Task.Delay(150);
                Check(visualizer.IsAnimating, "Restoring resumes the display");
                vm.Seek(9);
                vm.PauseCommand.Execute(null);
                Check(!vm.Audio.Playing && vm.Position >= 9, "Pause retains position");
                Check(!visualizer.IsAnimating, "Paused display sleeps");
                vm.ChangeTimeCommand.Execute(null);
                Check(vm.ClockText.StartsWith("−00:"), "Clock switches to remaining time");
                vm.ChangeTimeCommand.Execute(null);
                vm.StopCommand.Execute(null);
                Check(vm.Audio.Position == TimeSpan.Zero && !vm.Audio.Playing, "Stop rewinds the loaded track");
                vm.PlayCommand.Execute(null);
                Check(vm.Audio.Playing, "Play after Stop restarts playback");
                var panel = LayoutTests.Descendants(main).OfType<EqualizerPanel>().Single();
                Check(!panel.IsVisible, "Equalizer drawer starts closed");
                vm.ToggleEqualizerPanelCommand.Execute(null);
                Check(panel.IsVisible, "Equalizer drawer can be opened");
                vm.SetPreset("Rock");
                vm.Balance = .25;
                main.UpdateLayout();
                await Task.Delay(150);
                var sliders = LayoutTests.Descendants(main).OfType<Slider>().Where(s => s.Orientation == Orientation.Vertical).ToList();
                Check(sliders.Count == 11 && sliders[1].Value == 4 && sliders[0].Value == -5, "Preset reaches all ten faders and preamp");
                sliders[1].Value = 7;
                Check(vm.Bands[0].Gain == 7, "Fader updates model");
                Capture(main, Path.Combine(dir, "main.png"));
                main.EnterCompact();
                await Task.Delay(250);
                var mini = app.Windows.OfType<CompactWindow>().Single();
                Check(!visualizer.IsAnimating && LayoutTests.Descendants(mini).OfType<MusicVisualizer>().Single().IsAnimating,
                    "Only the visible deck analyzes audio in mini mode");
                var host = (Border)mini.FindName("ArtworkHost");
                Check(!host.IsVisible, "Compact deck hides missing artwork");
                Capture(mini, Path.Combine(dir, "mini.png"));
                var before = mini.ActualHeight;
                Console.WriteLine($"Before {mini.ActualWidth} x {mini.ActualHeight} target {mini.Width}");
                mini.Width = 440;
                await Task.Delay(400);
                Console.WriteLine($"After {mini.ActualWidth} x {mini.ActualHeight} target {mini.Width}");
                Check(mini.ActualWidth == 440 && mini.ActualHeight > before + 15, "Mini deck scales with window width");
                mini.Close();
                await Task.Delay(150);
                Check(visualizer.IsAnimating, "Closing mini restarts only the main display");
                main.Close();
                main = null;
                var restored = Settings.Load();
                Check(restored.EqualizerEnabled && restored.EqualizerGains[0] == 7 && restored.Balance == .25, "Equalizer and balance saved");
            }
            catch (Exception ex) { Check(false, ex.ToString()); }
            finally { main?.Close(); app.Shutdown(); }
        };
        app.Run();
        Console.WriteLine("Screenshots: " + dir);
        return failed == 0 ? 0 : 1;
    }

    static async Task WaitFor(Func<bool> ready)
    {
        for (int i = 0; i < 150; i++) { if (ready()) return; await Task.Delay(40); }
        throw new TimeoutException();
    }

    static void Capture(Window window, string path)
    {
        window.UpdateLayout();
        var image = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        image.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var output = File.Create(path);
        encoder.Save(output);
    }
}
