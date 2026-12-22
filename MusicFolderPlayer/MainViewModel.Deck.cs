namespace MusicFolderPlayer;

public sealed partial class MainViewModel
{
    public IReadOnlyList<EqualizerBand> Bands { get; private set; } = [];
    public RepeatMode Repeat => Settings.Repeat;
    public string SampleRateText => Current is { SampleRate: > 0 } track ? (track.SampleRate / 1000d).ToString("0.#") : "–";
    public string ChannelText => Current?.Channels switch
    {
        1 => "MONO", 2 => "STEREO", > 2 => $"{Current.Channels} CH", _ => "– – –"
    };
    public string ClockText => Settings.TimeRemaining ? "−" + Clock(Duration - Position) : Clock(Position);
    public string TrackDisplay
    {
        get
        {
            if (Current == null) return CurrentTitle;
            string artist = Current.Artist == "Neznámý interpret" ? "" : Current.Artist + "  -  ";
            return $"{navigator.Index + 1}. {artist}{Current.Title}  ({Clock(Current.Duration.TotalSeconds)})";
        }
    }
    public Command ChangeTimeCommand => new(_ =>
    {
        Settings.TimeRemaining = !Settings.TimeRemaining;
        Notify(nameof(ClockText));
        SaveSoon();
    });

    static string Clock(double seconds)
    {
        int whole = (int)Math.Max(0, seconds);
        return $"{whole / 60:00}:{whole % 60:00}";
    }

    public Command PlayCommand => new(_ =>
    {
        if (loadingAudio) return;
        if (SelectedTrack != null && SelectedTrack != Current && !AlbumView) PlaySelected();
        else if (!Audio.Playing) Toggle();
        else Seek(0);
    });
    public Command PauseCommand => new(_ => { if (!loadingAudio && Audio.Loaded) Toggle(); });
    public Command StopCommand => new(_ =>
    {
        if (loadingAudio || !Audio.Loaded) return;
        if (Audio.Playing) Audio.Pause();
        Seek(0);
        Status = "Zastaveno";
        Notify(nameof(PlayLabel));
        PlaybackChanged?.Invoke();
    });

    static double Limit(double value, double maximum) =>
        double.IsFinite(value) ? Math.Clamp(value, -maximum, maximum) : 0;

    void InitializeDeck()
    {
        if (!Settings.ClassicPaletteInitialized)
        {
            Settings.Violet = false;
            Settings.LightTheme = false;
            Settings.ClassicPaletteInitialized = true;
        }
        Settings.Balance = Limit(Settings.Balance, 1);
        Settings.Preamp = Limit(Settings.Preamp, 12);
        if (Settings.EqualizerGains?.Length != Equalizer.Frequencies.Count)
            Settings.EqualizerGains = new double[Equalizer.Frequencies.Count];
        Bands = Equalizer.Frequencies.Select((frequency, index) =>
            new EqualizerBand(frequency, Limit(Settings.EqualizerGains[index], 12), ApplySound)).ToArray();
        ApplySound();
    }

    public bool EqualizerEnabled
    {
        get => Settings.EqualizerEnabled;
        set { Settings.EqualizerEnabled = value; Notify(); ApplySound(); }
    }
    public double Preamp
    {
        get => Settings.Preamp;
        set { Settings.Preamp = Limit(value, 12); Notify(); ApplySound(); }
    }
    public double Balance
    {
        get => Settings.Balance;
        set { Settings.Balance = Limit(value, 1); Notify(); ApplySound(); }
    }

    bool settingPreset;
    void ApplySound()
    {
        if (settingPreset) return;
        Settings.EqualizerGains = Bands.Select(b => b.Gain).ToArray();
        Audio.Equalizer.Configure(Settings);
        Notify(nameof(EqualizerCurve));
        SaveSoon();
    }

    public System.Windows.Media.PointCollection EqualizerCurve => new(
        Bands.Select((b, i) => new System.Windows.Point(i * 20, 13 - b.Gain)));

    public void SetPreset(string preset)
    {
        (double level, double[] gains) = preset switch
        {
            "Rock" => (-5, new double[] { 4, 3, 1, -2, -3, 1, 3, 4, 3, 2 }),
            "Bass" => (-6, new double[] { 6, 5, 3, 1, 0, 0, 0, 0, 0, 0 }),
            "Voice" => (-4, new double[] { -4, -2, 0, 2, 3, 4, 2, 0, -1, -2 }),
            "Dance" => (-5, new double[] { 5, 4, 1, 0, -2, 0, 2, 4, 3, 2 }),
            _ => (0, new double[10])
        };
        settingPreset = true;
        Preamp = level;
        for (int i = 0; i < Bands.Count; i++) Bands[i].Gain = gains[i];
        settingPreset = false;
        EqualizerEnabled = true;
    }
}
