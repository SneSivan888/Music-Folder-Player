using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Media;
namespace MusicFolderPlayer;
public partial class CompactWindow : Window
{
 readonly MainWindow main;
 MainViewModel Model=>main.ViewModel;
 readonly TaskbarPlayback taskbar;
 bool layoutQueued,closed;
 public CompactWindow(MainWindow main){this.main=main;InitializeComponent();DataContext=Model;Drop+=main.OnDrop;DragOver+=main.OnDragOver;taskbar=new TaskbarPlayback(this,Model);Model.PropertyChanged+=OnModelChanged;Loaded+=(_,_)=>{ApplyTheme();FitArtwork();};StateChanged+=(_,_)=>{if(WindowState==WindowState.Normal)QueueFit();};var s=Model.Settings;if(double.IsFinite(s.CompactLeft)&&double.IsFinite(s.CompactTop)&&s.CompactLeft>=SystemParameters.VirtualScreenLeft&&s.CompactLeft<SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-80&&s.CompactTop>=SystemParameters.VirtualScreenTop&&s.CompactTop<SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-80){Left=s.CompactLeft;Top=s.CompactTop;}else WindowStartupLocation=WindowStartupLocation.CenterScreen;Closed+=(_,_)=>{closed=true;Model.PropertyChanged-=OnModelChanged;taskbar.Dispose();};}
 void OnModelChanged(object? sender,PropertyChangedEventArgs e){if(e.PropertyName==nameof(MainViewModel.CurrentCover))QueueFit();}
 void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
 {
  if (IsLoaded && WindowState == WindowState.Normal) QueueFit();
 }
 void QueueFit(){if(layoutQueued||closed)return;layoutQueued=true;Dispatcher.BeginInvoke(DispatcherPriority.Loaded,()=>{layoutQueued=false;if(!closed&&WindowState==WindowState.Normal)FitArtwork();});}
 public void FitArtwork()
 {
  if(CompactLayout.ActualWidth<=0||WindowState!=WindowState.Normal)return;
  double ratio=Model.CurrentCover is BitmapSource {PixelWidth:>0,PixelHeight:>0} b?(double)b.PixelWidth/b.PixelHeight:1;
  var area=CurrentWorkArea();
  ArtworkHost.Visibility = Model.Settings.CompactArtwork && Model.CurrentCover != null ? Visibility.Visible : Visibility.Collapsed;
  ArtButton.SetResourceReference(ForegroundProperty, Model.Settings.CompactArtwork ? "Accent" : "Muted");
  double deckHeight = 42 + Math.Ceiling(CompactLayout.ActualWidth * MiniDeck.DesiredSize.Height / MiniDeck.Width);
  double maxArtHeight = Math.Max(60, area.Height - deckHeight);
  double width = Math.Min(CompactLayout.ActualWidth, maxArtHeight * ratio);
  ArtworkHost.Width = width;
  ArtworkHost.Height = width / ratio;
  Height = deckHeight + (ArtworkHost.Visibility == Visibility.Visible ? Math.Ceiling(ArtworkHost.Height) : 0);
  Dispatcher.BeginInvoke(DispatcherPriority.Background,()=>{if(closed||WindowState!=WindowState.Normal)return;if(Top+ActualHeight>area.Bottom)Top=Math.Max(area.Top,area.Bottom-ActualHeight);if(Top<area.Top)Top=area.Top;});
 }
 Rect CurrentWorkArea()
 {
  var info=new MonitorInfo{Size=Marshal.SizeOf<MonitorInfo>()};
  if(GetMonitorInfo(MonitorFromWindow(new WindowInteropHelper(this).Handle,2),ref info)){var dpi=VisualTreeHelper.GetDpi(this);return new Rect(info.Work.Left/dpi.DpiScaleX,info.Work.Top/dpi.DpiScaleY,(info.Work.Right-info.Work.Left)/dpi.DpiScaleX,(info.Work.Bottom-info.Work.Top)/dpi.DpiScaleY);}
  return SystemParameters.WorkArea;
 }
 [StructLayout(LayoutKind.Sequential)]struct NativeRect{public int Left,Top,Right,Bottom;}
 [StructLayout(LayoutKind.Sequential)]struct MonitorInfo{public int Size;public NativeRect Monitor,Work;public uint Flags;}
 [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr hwnd,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Auto)]static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 public void ApplyTheme(){int dark=Model.Settings.LightTheme?0:1;DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,20,ref dark,4);}
 void OpenFiles(object sender, RoutedEventArgs e) => main.OnOpenFiles(this, e);
 void ToggleArtwork(object sender, RoutedEventArgs e)
 {
  Model.Settings.CompactArtwork = !Model.Settings.CompactArtwork;
  Model.Settings.Save();
  FitArtwork();
 }
 void MinimizePlayer(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
 void ClosePlayer(object sender, RoutedEventArgs e) => main.Close();
 void OnExpand(object sender,RoutedEventArgs e)=>Close();
 void OnPin(object sender,RoutedEventArgs e){Topmost=!Topmost;((Button)sender).SetResourceReference(ForegroundProperty,Topmost?"Accent":"Muted");}
 void OnClosing(object? sender,CancelEventArgs e){Model.IsSeeking=false;Model.Settings.CompactLeft=Left;Model.Settings.CompactTop=Top;main.ReturnFromCompact();}
 static bool IsInsideButton(DependencyObject source){while(source!=null){if(source is System.Windows.Controls.Button)return true;source=source is System.Windows.Media.Visual?System.Windows.Media.VisualTreeHelper.GetParent(source):LogicalTreeHelper.GetParent(source);}return false;}
 void OnKeyDown(object sender,KeyEventArgs e){if(e.Key==Key.O && Keyboard.Modifiers==ModifierKeys.Control){OpenFiles(sender,e);e.Handled=true;}else if(e.Key==Key.Escape){Close();e.Handled=true;}else if(e.Key==Key.Space&&e.OriginalSource is not System.Windows.Controls.Slider&&!(e.OriginalSource is DependencyObject source&&IsInsideButton(source))){Model.Toggle();e.Handled=true;}}
}
