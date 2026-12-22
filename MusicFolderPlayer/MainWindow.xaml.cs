using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
namespace MusicFolderPlayer;
public partial class MainWindow : Window
{
 public MainViewModel ViewModel { get; }=new();
 CancellationTokenSource? searchCancellation;
 SystemMediaService? systemMedia;
 public bool MediaIntegrationAvailable => systemMedia!=null;
 HwndSource? source;
 TaskbarPlayback? taskbarPlayback;
 CompactWindow? compact;
 internal string[] StartupFiles { get; set; } = [];
 internal string? RegistrationNotice { get; set; }
 bool libraryReady;
 bool loadingStarted;
 bool exiting;
 readonly HashSet<AlbumCard> loadingCovers=[];
 readonly SemaphoreSlim coverSlots=new(3,3);
 readonly Dictionary<FolderNode,int> visibleFolders=[];
 readonly HashSet<FolderNode> loadingFolderCovers=[];
 public MainWindow()
 {
  InitializeComponent();DataContext=ViewModel;taskbarPlayback=new TaskbarPlayback(this,ViewModel);ViewModel.FolderThumbnailsChanged+=QueueFolderCovers;
  var s=ViewModel.Settings;Width=Math.Clamp(s.Width,MinWidth,SystemParameters.VirtualScreenWidth);Height=Math.Clamp(s.Height,MinHeight,SystemParameters.VirtualScreenHeight);
  FolderColumn.Width=new GridLength(double.IsFinite(s.FolderPanelWidth)?Math.Clamp(s.FolderPanelWidth,240,10000):260);
  if(double.IsFinite(s.Left)&&double.IsFinite(s.Top)&&s.Left+Width>SystemParameters.VirtualScreenLeft&&s.Left<SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth&&s.Top+Height>SystemParameters.VirtualScreenTop&&s.Top<SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight) {Left=s.Left;Top=s.Top;} else WindowStartupLocation=WindowStartupLocation.CenterScreen;
  if(s.Maximized)WindowState=WindowState.Maximized;ApplyTheme();
 }
 async void OnLoaded(object sender,RoutedEventArgs e)
 {
  if (loadingStarted) return;
  loadingStarted=true;
  ApplyTheme();
  source=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);source?.AddHook(WindowProc);
  try {systemMedia=new SystemMediaService(this,ViewModel);}catch(Exception ex){App.Log(ex);}
  await ViewModel.Initialize(restorePlayback: false);
  libraryReady = true;
  if (StartupFiles.Length > 0) await ViewModel.OpenAudioFiles(StartupFiles);
  else await ViewModel.RestorePlayback();
  ViewModel.FolderLayout.Reflow(FolderGallery.ActualWidth);
  await Dispatcher.InvokeAsync(()=>{FolderGallery.UpdateLayout();if(VisualChild<ScrollViewer>(FolderGallery) is {} scroll&&double.IsFinite(ViewModel.Settings.FolderScrollOffset))scroll.ScrollToVerticalOffset(Math.Max(0,ViewModel.Settings.FolderScrollOffset));},System.Windows.Threading.DispatcherPriority.ContextIdle);
  if(ViewModel.Settings.Compact)EnterCompact();
  if (RegistrationNotice != null) ViewModel.Status = RegistrationNotice;
 }
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 async void OnAdd(object sender,RoutedEventArgs e) {var dialog=new OpenFolderDialog {Title="Vyber hlavní adresář s hudbou",Multiselect=true};if(dialog.ShowDialog(this)==true)foreach(var p in dialog.FolderNames)await ViewModel.AddRoot(p);}
 internal async void OnDrop(object sender, DragEventArgs e)
 {
  if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
  foreach (var folder in paths.Where(Directory.Exists)) await ViewModel.AddRoot(folder);
  var files = paths.Where(p => !Directory.Exists(p)).ToArray();
  if (files.Length > 0) ReceiveFiles(files);
 }

 internal async void ReceiveFiles(string[] files)
 {
  if (exiting) return;
  Window visible = compact is null ? this : compact;
  if (visible.WindowState == WindowState.Minimized) visible.WindowState = WindowState.Normal;
  visible.Activate();
  if (files.Length == 0) return;
  if (!libraryReady) StartupFiles = files;
  else await ViewModel.OpenAudioFiles(files);
 }

 internal void OnOpenFiles(object sender, RoutedEventArgs e)
 {
  var patterns = string.Join(";", LibraryService.Extensions.Order().Select(ext => "*" + ext));
  var dialog = new OpenFileDialog { Title = "Otevřít hudbu", Filter = $"Hudební soubory|{patterns}", Multiselect = true };
  if (dialog.ShowDialog((Window?)compact ?? this) == true) ReceiveFiles(dialog.FileNames);
 }

 void OnDefaultPlayer(object sender, RoutedEventArgs e)
 {
  try { FileAssociations.OpenSettings(); }
  catch (Exception ex) { App.Log(ex); MessageBox.Show(this, ex.Message, "Výchozí přehrávač"); }
 }
 internal void OnDragOver(object sender,DragEventArgs e) {e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;}
 async void OnFolderTileClick(object sender,MouseButtonEventArgs e)
 {
  if(Ancestor<ToggleButton>(e.OriginalSource as DependencyObject)!=null)return;
  if(sender is FrameworkElement {DataContext:FolderNode node} tile){tile.Focus();ViewModel.SelectedFolder=node;e.Handled=true;if(e.ClickCount==2)await ViewModel.PlayFolder(false,node);}
 }
 async void OnFolderTileKeyDown(object sender,KeyEventArgs e)
 {
  if(e.OriginalSource is ToggleButton)return;
  if(sender is FrameworkElement {DataContext:FolderNode node}&&(e.Key==Key.Enter||e.Key==Key.Space)){
   e.Handled=true;ViewModel.SelectedFolder=node;if(e.Key==Key.Enter)await ViewModel.PlayFolder(false,node);
  }
 }
 async void OnFolderExpand(object sender,RoutedEventArgs e){if(sender is FrameworkElement {DataContext:FolderNode node}&&node.IsExpanded)await ViewModel.Library.LoadChildren(node);}
 void OnFolderSize(object sender,RoutedEventArgs e)=>ViewModel.LargeFolders=!ViewModel.LargeFolders;
 void OnFolderGallerySizeChanged(object sender,SizeChangedEventArgs e){if(FolderGallery!=null)ViewModel.FolderLayout.Reflow(FolderGallery.ActualWidth);QueueFolderCovers();}
 [StructLayout(LayoutKind.Sequential)]struct ClientRect{public int Left,Top,Right,Bottom;}
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr hwnd,out ClientRect rect);
 void LimitFolderPanel()
 {
  if(FolderColumn==null||RootLayout==null||WindowState==WindowState.Minimized)return;
  // Use the client area, since a fixed column plus minimum track width can make
  // the content grid request more space than the resized window actually has.
  double available=ActualWidth-56;var hwnd=new WindowInteropHelper(this).Handle;
  if(hwnd!=IntPtr.Zero&&GetClientRect(hwnd,out var rect))available=(rect.Right-rect.Left)*(PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice.M11??1)-RootLayout.Margin.Left-RootLayout.Margin.Right;
  FolderColumn.MaxWidth=Math.Max(240,available-486);
 }
 void OnWindowSizeChanged(object sender,SizeChangedEventArgs e)=>LimitFolderPanel();
 bool shortWorkspace;
 void OnWorkspaceSizeChanged(object sender,SizeChangedEventArgs e)
 {
  LimitFolderPanel();
  bool compactLayout=e.NewSize.Height<400;
  if(shortWorkspace==compactLayout)return;
  shortWorkspace=compactLayout;
  CollectionArea.Margin=new Thickness(22,shortWorkspace?7:20,22,0);
  HeaderArt.Width=HeaderArt.Height=shortWorkspace?52:84;
  CollectionTitle.FontSize=shortWorkspace?20:28;
  Actions.Margin=shortWorkspace?new Thickness(0,5,0,4):new Thickness(0,16,0,15);
  NavigationArea.Columns=shortWorkspace?2:1;
  FavoriteCountLabel.Visibility=shortWorkspace?Visibility.Collapsed:Visibility.Visible;
  SeparatorLine.Margin=shortWorkspace?new Thickness(7,3,7,3):new Thickness(7,13,7,10);
 }
 void OnFolderSplitterChanged(object sender,DragCompletedEventArgs e){ViewModel.Settings.FolderPanelWidth=FolderColumn.ActualWidth;ViewModel.Settings.Save();}
 static T? VisualChild<T>(DependencyObject parent)where T:DependencyObject{for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){var child=VisualTreeHelper.GetChild(parent,i);if(child is T result)return result;if(VisualChild<T>(child) is {} nested)return nested;}return null;}
 void OnFolderTileLoaded(object sender,RoutedEventArgs e){if(sender is FrameworkElement {DataContext:FolderNode node}){visibleFolders[node]=visibleFolders.GetValueOrDefault(node)+1;QueueFolderCovers();}}
 void OnFolderTileUnloaded(object sender,RoutedEventArgs e){if(sender is FrameworkElement {DataContext:FolderNode node}){int count=visibleFolders.GetValueOrDefault(node)-1;if(count<=0){visibleFolders.Remove(node);node.Cover=null;node.CoverChecked=false;}else visibleFolders[node]=count;}}
 void OnFolderTileDataContextChanged(object sender,DependencyPropertyChangedEventArgs e){if(sender is not FrameworkElement {IsLoaded:true} element)return;if(e.OldValue is FolderNode old){int count=visibleFolders.GetValueOrDefault(old)-1;if(count<=0){visibleFolders.Remove(old);old.Cover=null;old.CoverChecked=false;}else visibleFolders[old]=count;}if(e.NewValue is FolderNode node){visibleFolders[node]=visibleFolders.GetValueOrDefault(node)+1;QueueFolderCovers();}}
 void OnFolderScroll(object sender,ScrollChangedEventArgs e)=>QueueFolderCovers();
 bool folderCoversQueued;
 void QueueFolderCovers(){if(folderCoversQueued||exiting)return;folderCoversQueued=true;Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,()=>{folderCoversQueued=false;foreach(var node in visibleFolders.Keys.ToArray())if(!node.CoverChecked&&loadingFolderCovers.Add(node))_=LoadFolderCover(node);});}
 async Task LoadFolderCover(FolderNode node){await coverSlots.WaitAsync();try{if(!exiting&&visibleFolders.ContainsKey(node))await ViewModel.Library.LoadFolderCover(node);if(!visibleFolders.ContainsKey(node)){node.Cover=null;node.CoverChecked=false;}}finally{loadingFolderCovers.Remove(node);coverSlots.Release();}}
 void OnTrackDoubleClick(object sender,MouseButtonEventArgs e) {if(Ancestor<Button>(e.OriginalSource as DependencyObject)==null&&Ancestor<ListViewItem>(e.OriginalSource as DependencyObject)!=null)ViewModel.PlaySelected();}
 static T? Ancestor<T>(DependencyObject? o) where T:DependencyObject {while(o!=null){if(o is T t)return t;o=o is Visual or System.Windows.Media.Media3D.Visual3D?VisualTreeHelper.GetParent(o):LogicalTreeHelper.GetParent(o);}return null;}
 void OnSort(object sender,RoutedEventArgs e) {if(sender is Button {Tag:string tag})ViewModel.Sort(tag);}
 void OnSortMenu(object sender,RoutedEventArgs e){if(sender is Button {ContextMenu:{} menu} button){menu.PlacementTarget=button;menu.Placement=PlacementMode.Bottom;menu.IsOpen=true;}}
 void OnSortMenuItem(object sender,RoutedEventArgs e){if(sender is MenuItem {Tag:string tag})ViewModel.Sort(tag);}
 void OnTrackSizeChanged(object sender,SizeChangedEventArgs e)
 {
  if(TrackList.View is not GridView grid)return;
  var space=Math.Max(200,TrackList.ActualWidth-188);
  grid.Columns[1].Width=Math.Floor(space*.60);
  grid.Columns[2].Width=Math.Floor(space*.40);
 }
 void OnHeartDoubleClick(object sender,MouseButtonEventArgs e)=>e.Handled=true;
 async void OnExportFavorites(object sender,RoutedEventArgs e)
 {
  if(ViewModel.Favorites.Count==0){ViewModel.Status="Nejdřív označ skladby srdíčkem.";return;}
  var dialog=new SaveFileDialog{Title="Uložit oblíbené jako playlist",Filter="Playlist UTF-8 (*.m3u8)|*.m3u8",DefaultExt=".m3u8",FileName="Oblíbené.m3u8"};
  if(dialog.ShowDialog(this)!=true)return;
  try{int count=await ViewModel.ExportFavorites(dialog.FileName);ViewModel.Status=count>0?$"Playlist uložen: {count} skladeb":"Oblíbené soubory nejsou dostupné. Playlist nebyl uložen.";}
  catch(Exception ex){App.Log(ex);ViewModel.Status=$"Playlist se nepodařilo uložit: {ex.Message}";}
 }

 void MinimizePlayer(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
 void MaximizePlayer(object sender, RoutedEventArgs e) =>
  WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
 void ClosePlayer(object sender, RoutedEventArgs e) => Close();
 void CycleVisualization(object sender, RoutedEventArgs e) => ViewModel.VisualizationCommand.Execute(null);
 void OnKeyDown(object sender,KeyEventArgs e) {if(e.Key==Key.O&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;OnOpenFiles(sender,e);return;}if(FolderGallery.IsKeyboardFocusWithin)return;if(e.Key==Key.Space&&e.OriginalSource is not TextBox&&e.OriginalSource is not Slider&&Ancestor<Button>(e.OriginalSource as DependencyObject)==null){ViewModel.Toggle();e.Handled=true;}if(e.Key==Key.Enter&&TrackList.IsKeyboardFocusWithin){ViewModel.PlaySelected();e.Handled=true;}}
 async void OnSearch(object sender,TextChangedEventArgs e)
 {
  if(!IsLoaded)return;searchCancellation?.Cancel();searchCancellation?.Dispose();searchCancellation=new();var token=searchCancellation.Token;
  try{await Task.Delay(350,token);if(!string.IsNullOrWhiteSpace(ViewModel.FolderSearch))await ViewModel.SearchAllFolders(token);}catch(OperationCanceledException){}catch(Exception ex){App.Log(ex);}
 }
 void OnTheme(object sender,RoutedEventArgs e)=>ToggleAppearance();
 public void ToggleAppearance(){ViewModel.Settings.LightTheme=!ViewModel.Settings.LightTheme;ApplyTheme();compact?.ApplyTheme();ViewModel.Settings.Save();}
 void OnAccent(object sender,RoutedEventArgs e){ViewModel.Settings.Violet=!ViewModel.Settings.Violet;ApplyTheme();ViewModel.Settings.Save();}
 void ApplyTheme(){ThemeService.Apply(ViewModel.Settings);if(ThemeButton!=null)ThemeButton.Header=ViewModel.Settings.LightTheme?"Tmavý vzhled":"Světlý vzhled";int dark=ViewModel.Settings.LightTheme?0:1;var hwnd=new WindowInteropHelper(this).Handle;if(hwnd!=IntPtr.Zero)DwmSetWindowAttribute(hwnd,20,ref dark,4);}
 void OnCompact(object sender,RoutedEventArgs e)=>EnterCompact();
 public void EnterCompact(){if(compact!=null)return;compact=new CompactWindow(this);ViewModel.Settings.Compact=true;compact.Show();Hide();ViewModel.Settings.Save();}
 public void ReturnFromCompact(){compact=null;if(exiting)return;ViewModel.Settings.Compact=false;Show();Activate();ViewModel.Settings.Save();}
 void OnAlbums(object sender,RoutedEventArgs e){if(ViewModel.BrowsingFiles||ViewModel.BrowsingFavorites)ViewModel.ShowRootAlbums();else ViewModel.AlbumView=true;QueueCoverUpdate();}
 void OnTracks(object sender,RoutedEventArgs e)=>ViewModel.AlbumView=false;
 void OnRootAlbums(object sender,RoutedEventArgs e){ViewModel.ShowRootAlbums();QueueCoverUpdate();}
 async void OnAlbumOpen(object sender,RoutedEventArgs e){if(sender is FrameworkElement {DataContext:AlbumCard card}){if(string.Equals(card.Path,ViewModel.FolderPath,StringComparison.OrdinalIgnoreCase)){ViewModel.AlbumView=false;return;}await ViewModel.OpenFolder(card.Path);if(ViewModel.Albums.Count==1&&ViewModel.Albums[0].Path==card.Path)ViewModel.AlbumView=false;QueueCoverUpdate();}}
 async void OnAlbumPlay(object sender,RoutedEventArgs e){if(sender is FrameworkElement {DataContext:AlbumCard card})await ViewModel.PlayFolder(true,new FolderNode{Path=card.Path});}
 readonly HashSet<FrameworkElement> realizedRows=[];
 HashSet<AlbumCard> visibleAlbums=[];
 void OnAlbumLoaded(object sender,RoutedEventArgs e){realizedRows.Add((FrameworkElement)sender);QueueCoverUpdate();}
 void OnAlbumUnloaded(object sender,RoutedEventArgs e){realizedRows.Remove((FrameworkElement)sender);QueueCoverUpdate();}
 void OnAlbumChanged(object sender,DependencyPropertyChangedEventArgs e)=>QueueCoverUpdate();
 void OnGalleryVisibility(object sender,DependencyPropertyChangedEventArgs e)=>QueueCoverUpdate();
 void OnGalleryScroll(object sender,ScrollChangedEventArgs e)=>QueueCoverUpdate();
 void OnGallerySizeChanged(object sender,SizeChangedEventArgs e){
  if(AlbumGallery!=null)ViewModel.ReflowAlbums((int)Math.Max(1,(AlbumGallery.ActualWidth-14)/170));
  QueueCoverUpdate();
 }
 bool coverUpdateQueued;
 void QueueCoverUpdate(){
  if(coverUpdateQueued||exiting)return;
  coverUpdateQueued=true;
  Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,()=>{
   coverUpdateQueued=false;
   if(!exiting)UpdateVisibleCovers();
  });
 }
 void UpdateVisibleCovers()
 {
  // Recycling can rebind a row without raising Loaded. Only test coordinates
  // for realized rows and release covers that just left the viewport.
  HashSet<AlbumCard> next=[];
  if(AlbumGallery.IsVisible)
   foreach(var tile in realizedRows){
    if(!tile.IsVisible || tile.DataContext is not AlbumRow row)continue;
    var y=tile.TranslatePoint(new Point(),AlbumGallery).Y;
    if(y+tile.ActualHeight>0 && y<AlbumGallery.ActualHeight)next.UnionWith(row.Cards);
   }
  foreach(var card in visibleAlbums)if(!next.Contains(card))card.Cover=null;
  visibleAlbums=next;
  foreach(var card in next)
   if(card.Cover==null&&!card.HasNoCover&&loadingCovers.Add(card))_=LoadVisibleCover(card);
 }
 async Task LoadVisibleCover(AlbumCard card)
 {
  await coverSlots.WaitAsync();
  try{
   if(!exiting&&visibleAlbums.Contains(card))await ViewModel.LoadAlbumCover(card);
   if(!visibleAlbums.Contains(card))card.Cover=null;
  }finally{coverSlots.Release();loadingCovers.Remove(card);}
 }
 IntPtr WindowProc(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam,ref bool handled)
 {
  // SMTC owns media keys when available; WM_APPCOMMAND is the fallback.
  if(msg==0x319&&systemMedia==null){int command=((int)(long)lParam>>16)&0x7ff;switch(command){case 14:ViewModel.Toggle();break;case 11:_=ViewModel.Advance(true);break;case 12:ViewModel.Previous();break;case 13:if(ViewModel.Audio.Playing)ViewModel.Toggle();break;default:return IntPtr.Zero;}handled=true;return new IntPtr(1);}return IntPtr.Zero;
 }
 void OnClosing(object? sender,CancelEventArgs e)
 {
  exiting=true;compact?.Close();
  searchCancellation?.Cancel();var s=ViewModel.Settings;var bounds=RestoreBounds;s.Width=bounds.Width;s.Height=bounds.Height;s.Left=bounds.Left;s.Top=bounds.Top;s.Maximized=WindowState==WindowState.Maximized;
  s.FolderPanelWidth=FolderColumn.Width.IsAbsolute?FolderColumn.Width.Value:FolderColumn.ActualWidth;if(VisualChild<ScrollViewer>(FolderGallery) is {} folderScroll)s.FolderScrollOffset=folderScroll.VerticalOffset;
  source?.RemoveHook(WindowProc);ViewModel.FolderThumbnailsChanged-=QueueFolderCovers;taskbarPlayback?.Dispose();systemMedia?.Dispose();ViewModel.Dispose();
 }
}
