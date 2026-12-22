using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace MusicFolderPlayer;

public sealed class MusicVisualizer : FrameworkElement
{
    readonly DispatcherTimer timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(40) };
    readonly float[] levels = new float[32], spectrum = new float[32], wave = new float[256];
    MainViewModel? model;
    Window? window;
    public bool IsAnimating => timer.IsEnabled;

    public MusicVisualizer()
    {
        ClipToBounds = true;
        SetResourceReference(AccentProperty, "Accent");
        timer.Tick += (_, _) => Tick();
        Loaded += (_, _) => Attach(DataContext as MainViewModel);
        Unloaded += (_, _) => Attach(null);
        DataContextChanged += (_, e) => { if (IsLoaded) Attach(e.NewValue as MainViewModel); };
        IsVisibleChanged += UpdateTimer;
    }

    static readonly DependencyProperty AccentProperty = DependencyProperty.Register(
        "Accent", typeof(Brush), typeof(MusicVisualizer),
        new FrameworkPropertyMetadata(Brushes.Teal, FrameworkPropertyMetadataOptions.AffectsRender));

    void Attach(MainViewModel? next)
    {
        if (window != null) window.StateChanged -= OnStateChanged;
        if (model != null) model.PropertyChanged -= OnChanged;
        SetActive(false);
        model = next;
        window = next == null ? null : Window.GetWindow(this);
        if (window != null) window.StateChanged += OnStateChanged;
        if (model != null) model.PropertyChanged += OnChanged;
        UpdateTimer();
    }

    void OnStateChanged(object? sender, EventArgs e) => UpdateTimer();
    void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.PlayLabel) or nameof(MainViewModel.VisualizationMode))
            UpdateTimer();
    }

    void SetActive(bool active)
    {
        if (active == IsAnimating) return;
        model?.Audio.SetVisualizationActive(active);
        timer.IsEnabled = active;
    }

    void UpdateTimer(object? sender = null, DependencyPropertyChangedEventArgs e = default)
    {
        SetActive(IsVisible && window?.WindowState != WindowState.Minimized &&
                  model is { IsPlaying: true, VisualizationMode: 0 or 1 });
        if (!IsAnimating) { Array.Clear(levels); Array.Clear(wave); }
        InvalidateVisual();
    }

    void Tick()
    {
        if (model == null || !model.IsPlaying) { UpdateTimer(); return; }
        if (model.VisualizationMode == 0)
        {
            model.Audio.ReadFrame(spectrum, []);
            for (int i = 0; i < levels.Length; i++)
                levels[i] = Math.Max(spectrum[i], levels[i] * 0.81f);
        }
        else model.Audio.ReadFrame([], wave);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 1 || ActualHeight < 1 || model == null || model.VisualizationOff) return;
        var accent = (Brush)GetValue(AccentProperty);
        if (model.VisualizationMode == 1)
        {
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(new Point(0, ActualHeight / 2), false, false);
                for (int i = 0; i < wave.Length; i++)
                    ctx.LineTo(new Point(i * ActualWidth / (wave.Length - 1), ActualHeight * (.5 - wave[i] * .45)), true, false);
            }
            geometry.Freeze();
            dc.DrawGeometry(null, new Pen(accent, 1.4), geometry);
            return;
        }
        double step = ActualWidth / levels.Length;
        for (int i = 0; i < levels.Length; i++)
        {
            double height = Math.Max(2, levels[i] * ActualHeight);
            dc.DrawRoundedRectangle(accent, null,
                new Rect(i * step, (ActualHeight - height) / 2, Math.Max(1, step - 1.4), height), 1, 1);
        }
    }
}
