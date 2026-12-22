using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace MusicFolderPlayer;

public partial class PlayerDeck : UserControl
{
    public static readonly DependencyProperty MiniProperty =
        DependencyProperty.Register(nameof(Mini), typeof(bool), typeof(PlayerDeck));
    public bool Mini { get => (bool)GetValue(MiniProperty); set => SetValue(MiniProperty, value); }
    public event RoutedEventHandler? FilesRequested;
    MainViewModel Model => (MainViewModel)DataContext;
    public PlayerDeck() => InitializeComponent();
    void OpenFiles(object sender, RoutedEventArgs e) => FilesRequested?.Invoke(this, e);

    void OnSeekStart(object sender, MouseButtonEventArgs e) => Model.IsSeeking = true;
    void OnSeekEnd(object sender, MouseButtonEventArgs e) => CommitSeek();
    void OnSeekCompleted(object sender, DragCompletedEventArgs e) => CommitSeek();
    void OnSeekLost(object sender, MouseEventArgs e) => CommitSeek();
    void OnSeekKey(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Left or Key.Right or Key.Home or Key.End or Key.Up or Key.Down or Key.PageUp or Key.PageDown)
            Model.Seek(Seek.Value);
    }
    void CommitSeek()
    {
        if (!Model.IsSeeking) return;
        Model.IsSeeking = false;
        Model.Seek(Seek.Value);
    }
}
