using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace MusicFolderPlayer;

public partial class EqualizerPanel : UserControl
{
    MainViewModel Model => (MainViewModel)DataContext;
    public EqualizerPanel() => InitializeComponent();
    void Toggle(object sender, RoutedEventArgs e) => Model.EqualizerEnabled = !Model.EqualizerEnabled;
    void ShowMenu(object sender, RoutedEventArgs e)
    {
        if (sender is Button {ContextMenu: { } menu} button)
        {
            menu.PlacementTarget = button;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }
    }
    void Preset(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string name }) Model.SetPreset(name);
    }
    void ResetBand(object sender, MouseButtonEventArgs e)
    {
        ((Slider)sender).Value = 0;
        e.Handled = true;
    }
}
