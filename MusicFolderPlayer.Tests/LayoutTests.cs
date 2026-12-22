using MusicFolderPlayer;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class LayoutTests
{
 static int passed,failed;
 static void Check(bool ok,string name){Console.WriteLine((ok?"PASS ":"FAIL ")+name);if(ok)passed++;else failed++;}
 public static IEnumerable<DependencyObject> Descendants(DependencyObject parent){for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){var child=VisualTreeHelper.GetChild(parent,i);yield return child;foreach(var descendant in Descendants(child))yield return descendant;}}
 public static int Run()
 {
  var testRoot=Path.Combine(AppContext.BaseDirectory,"layout-results",Guid.NewGuid().ToString("N"));
  var music=Path.Combine(testRoot,"Music");Directory.CreateDirectory(music);
  Environment.SetEnvironmentVariable("MUSIC_FOLDER_PLAYER_DATA",Path.Combine(testRoot,"Settings"));
  var cover=Path.GetFullPath("MusicFolderPlayer.Tests/fixtures/cover.jpg");
  foreach(var name in Enumerable.Range(1,30).Select(i=>$"Album {i:00}")){
   var path=Path.Combine(music,name);Directory.CreateDirectory(path);File.Copy(cover,Path.Combine(path,"cover.jpg"));
  }
  var album=Path.Combine(music,"Album 01");Directory.CreateDirectory(Path.Combine(album,"Nested A"));Directory.CreateDirectory(Path.Combine(album,"Nested B"));
  new Settings{LargeFolders=true,Roots=[music],LastFolder=music,Width=1400,Height=900,FolderPanelWidth=640,ExpandedFolders=[music,album]}.Save();
  var app=new App{ShutdownMode=ShutdownMode.OnExplicitShutdown,CreateMainWindowOnStartup=false};app.InitializeComponent();
  app.Startup+=async(_,_)=>{
   MainWindow? window=null;
   try{
    window=new MainWindow();window.Show();
    await WaitFor(()=>window.ViewModel.FolderLayout.Rows.Any(r=>r.Depth==2));await Task.Delay(200);
    var vm=window.ViewModel;var gallery=(ListBox)window.FindName("FolderGallery");var column=(ColumnDefinition)window.FindName("FolderColumn");
    Check(Math.Abs(column.ActualWidth-640)<1,"Saved sidebar width restores on startup");
    Check(vm.Roots[0].IsExpanded&&vm.Roots[0].Children[0].IsExpanded,"Saved nested folder expansions restore lazily");
    Check(vm.FolderLayout.Rows.Any(r=>r.Nodes.Count>=3),"Wide sidebar arranges sibling folders in three columns");
    var visible=vm.FolderLayout.Rows.SelectMany(r=>r.Nodes).ToList();
    Check(visible.Count==33&&visible.Distinct().Count()==33,"Reflow retains all visible folders once, including nested folders");
    Check(visible.IndexOf(vm.Roots[0].Children[1])>visible.FindLastIndex(n=>n.Path.StartsWith(album+"\\")),"Expanded descendants stay beneath their parent");
    gallery.UpdateLayout();var previewScroll=Descendants(gallery).OfType<ScrollViewer>().First();previewScroll.ScrollToVerticalOffset(400);await Task.Delay(100);
    Capture(window,Path.Combine(testRoot,"folders-wide.png"));
    var tiles=Descendants(gallery).OfType<Border>().Where(b=>b.Name=="FolderBorder").ToList();
    var siblingTiles=tiles.Where(b=>b.DataContext is FolderNode n&&Path.GetDirectoryName(n.Path)==music&&n.Path!=album).ToList();
    Check(siblingTiles.Count>=2&&siblingTiles.GroupBy(b=>Math.Round(b.TranslatePoint(new Point(),gallery).Y)).Any(g=>g.Select(b=>b.TranslatePoint(new Point(),gallery).X).Distinct().Count()>1),"Rendered folder tiles actually sit beside each other");
    previewScroll.ScrollToVerticalOffset(0);await Task.Delay(100);
    var tile=Descendants(gallery).OfType<Border>().First(b=>b.Name=="FolderBorder"&&b.DataContext is FolderNode n&&n.Path==music);
    tile.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonDownEvent});
    Check(vm.SelectedFolder?.Path==music&&vm.Roots[0].IsSelected,"Clicking folder tile selects and opens its folder");
    column.Width=new GridLength(240);window.UpdateLayout();await Task.Delay(100);
    Check(vm.FolderLayout.Rows.All(r=>r.Nodes.Count==1),"Narrow sidebar returns to a single column");
    Check(vm.FolderLayout.Rows.All(r=>r.Indent.Left+FolderLayout.TileWidth<=gallery.ActualWidth),"Nested tiles stay inside narrow viewport");
    Capture(window,Path.Combine(testRoot,"folders-narrow.png"));
    column.Width=new GridLength(640);window.UpdateLayout();await Task.Delay(100);
    var first=vm.Roots[0].Children[0];first.IsExpanded=false;await Task.Delay(100);
    Check(!vm.FolderLayout.Rows.SelectMany(r=>r.Nodes).Any(n=>n.Path.StartsWith(album+"\\")),"Collapsing a folder removes its descendants from the grid");
    vm.FolderSearch="Album 29";await Task.Delay(150);
    Check(vm.FolderLayout.Rows.SelectMany(r=>r.Nodes).Select(n=>n.Path).SequenceEqual(new[]{music,Path.Combine(music,"Album 29")}),"Folder search filters the responsive sidebar");
    vm.FolderSearch="";Check(!first.IsExpanded,"Clearing search preserves previously collapsed folders");first.IsExpanded=false;window.UpdateLayout();await Task.Delay(150);
    gallery.UpdateLayout();var scroll=Descendants(gallery).OfType<ScrollViewer>().First();scroll.ScrollToVerticalOffset(420);await Task.Delay(100);
    double offset=scroll.VerticalOffset;Check(offset>300,"Sidebar uses pixel scrolling");
    window.Close();window=null;
    var settings=Settings.Load();
    Check(Math.Abs(settings.FolderPanelWidth-640)<1&&Math.Abs(settings.FolderScrollOffset-offset)<1,"Closing persists panel width and scroll offset");
    Check(settings.ExpandedFolders!.Contains(music)&&!settings.ExpandedFolders.Contains(album),"Closing persists collapsed as well as expanded folders");
    window=new MainWindow();window.Show();
    await WaitFor(()=>window.ViewModel.FolderLayout.Rows.Count>5);await Task.Delay(400);window.UpdateLayout();
    gallery=(ListBox)window.FindName("FolderGallery");column=(ColumnDefinition)window.FindName("FolderColumn");scroll=Descendants(gallery).OfType<ScrollViewer>().First();
    Check(Math.Abs(column.ActualWidth-640)<1&&!window.ViewModel.Roots[0].Children[0].IsExpanded,"Reopening restores the same width and collapsed folder state");
    Check(Math.Abs(scroll.VerticalOffset-offset)<2,"Reopening restores folder scroll position");
    Check(Descendants(gallery).OfType<Border>().Count(b=>b.Name=="FolderBorder")<31,"Offscreen folder rows remain virtualized");
    window.Width=860;window.UpdateLayout();await Task.Delay(100);
    Console.WriteLine($"Resize: window={window.ActualWidth}, sidebar={column.ActualWidth}, gallery={gallery.ActualWidth}, columns={window.ViewModel.FolderLayout.Rows.Max(r=>r.Nodes.Count)}");
    Check(column.ActualWidth<=window.ActualWidth-448&&window.ViewModel.FolderLayout.Rows.All(r=>r.Nodes.Count==1),"Window resize keeps both panels usable and reflows folders");
    window.Width=1400;window.UpdateLayout();await Task.Delay(100);
    Check(Math.Abs(column.ActualWidth-640)<1,"Widening the window restores the requested panel width");
    Capture(window,Path.Combine(testRoot,"folders-restored.png"));
    window.WindowState=WindowState.Minimized;await Task.Delay(100);window.Close();window=null;
    Check(Math.Abs(Settings.Load().FolderPanelWidth-640)<1,"Closing while minimized preserves the chosen sidebar width");
   }catch(Exception ex){Check(false,ex.ToString());}
   finally{window?.Close();app.Shutdown();}
  };
  app.Run();Console.WriteLine($"RESULT: {passed} passed, {failed} failed");Console.WriteLine("Screenshots: "+testRoot);return failed==0?0:1;
 }
 static async Task WaitFor(Func<bool> ready){for(int i=0;i<150;i++){if(ready())return;await Task.Delay(50);}throw new TimeoutException("Folder layout did not initialize.");}
 static void Capture(Window window,string path){window.UpdateLayout();var bitmap=new RenderTargetBitmap((int)window.ActualWidth,(int)window.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(window);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var output=File.Create(path);encoder.Save(output);}
}
