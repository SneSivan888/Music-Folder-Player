using MusicFolderPlayer;
using NAudio.Wave;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class FavoritesTests
{
 static int passed,failed;
 static void Check(bool ok,string name){Console.WriteLine((ok?"PASS ":"FAIL ")+name);if(ok)passed++;else failed++;}
 public static int Run()
 {
  var root=Path.Combine(AppContext.BaseDirectory,"favorites-results",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
  Environment.SetEnvironmentVariable("MUSIC_FOLDER_PLAYER_DATA",Path.Combine(root,"settings"));
  var a=Path.Combine(root,"Písnička.wav");var folder=Path.Combine(root,"Album B");Directory.CreateDirectory(folder);var b=Path.Combine(folder,"Druhá.wav");
  foreach(var path in new[]{a,b}){using var writer=new WaveFileWriter(path,new WaveFormat(8000,16,1));writer.Write(new byte[8000*2*30],0,8000*2*30);}
  var app=new App{CreateMainWindowOnStartup=false,ShutdownMode=ShutdownMode.OnExplicitShutdown};app.InitializeComponent();
  app.Startup+=async(_,_)=>{
   MainViewModel? vm=null;MainWindow? window=null;
   try{
    vm=new MainViewModel();await vm.OpenFolder(root);var track=vm.Tracks.Single();
    vm.FavoriteCommand.Execute(track);Check(track.IsFavorite&&vm.Favorites.Count==1,"Row heart saves favorite immediately");
    Check(new FavoritesService().Contains(a.ToUpperInvariant()),"Favorites survive reload and Windows path casing");
    await vm.OpenFolder(folder);vm.ToggleFavorite(vm.Tracks.Single());await vm.ShowFavorites();
    Check(vm.Tracks.Count==2&&vm.Tracks.All(t=>t.IsFavorite),"Favorites gather tracks from different folders");
    vm.PlayFolderCommand.Execute(null);await WaitFor(()=>vm.Current!=null&&vm.Audio.Playing);
    Check(vm.Audio.Playing&&vm.Current!.IsFavorite,"Play favorites starts real audio queue");
    var playing=vm.Current!;vm.FavoriteCommand.Execute(null);
    Check(!playing.IsFavorite&&vm.CurrentFavoriteLabel=="♡"&&vm.Audio.Playing&&vm.Tracks.Count==1,"Unheart current updates list without interrupting audio");
    vm.ToggleFavorite(playing);await vm.ShowFavorites();
    var list=Path.Combine(root,"Oblíbené.m3u8");Check(await vm.ExportFavorites(list)==2,"Export includes all available favorites");
    var lines=File.ReadAllLines(list);Check(lines[0]=="#EXTM3U"&&lines.Contains(a)&&lines.Contains(b)&&lines.Count(l=>l.StartsWith("#EXTINF:"))==2,"M3U8 has UTF-8 paths and metadata");
    await vm.Advance(true);Check(vm.Current!=null&&vm.Current.Path!=playing.Path,"Favorites queue advances to next track");
    await vm.Refresh();Check(vm.BrowsingFavorites&&vm.Tracks.Count==2,"Refresh preserves favorites view");
    vm.Audio.Pause();vm.Dispose();vm=null;await Task.Delay(200);
    File.Move(b,b+".offline");vm=new MainViewModel();await vm.Initialize();await vm.ShowFavorites();
    Check(vm.Tracks.Count==1&&vm.Favorites.Count==2,"Missing favorite skipped without forgetting heart after restart");
    File.Move(b+".offline",b);await vm.ShowFavorites();Check(vm.Tracks.Count==2,"Returning file reappears as favorite");
    await vm.OpenFolder(folder);Check(!vm.BrowsingFavorites&&vm.Tracks.Single().IsFavorite,"Folder browsing restores favorite marks");
    await vm.ShowFavorites();var favorite=vm.Tracks[0];vm.ToggleFavorite(favorite);await vm.ShowFavorites();Check(vm.Tracks.Count==1,"Removed favorite stays removed when reopening view");
    vm.ToggleFavorite(vm.Tracks[0]);await vm.ShowFavorites();Check(vm.Tracks.Count==0,"Empty favorites list works");
    var absent=Path.Combine(root,"empty.m3u8");Check(await vm.ExportFavorites(absent)==0&&!File.Exists(absent),"Empty favorites do not write a misleading playlist");
    vm.ToggleFavorite(new Track{Path=a,Title="Test"});vm.Dispose();vm=null;await Task.Delay(150);
    window=new MainWindow();window.Show();await Task.Delay(400);await window.ViewModel.OpenFolder(root);window.ViewModel.AlbumView=false;window.UpdateLayout();
    var trackList=(ListView)window.FindName("TrackList");Check(((GridView)trackList.View).Columns.Count==5,"Track list renders new heart column");
    window.ViewModel.Settings.LightTheme=false;ThemeService.Apply(window.ViewModel.Settings);Capture(window,Path.Combine(root,"favorites-dark.png"));
    window.ViewModel.Settings.LightTheme=true;ThemeService.Apply(window.ViewModel.Settings);Capture(window,Path.Combine(root,"favorites-light.png"));
    window.EnterCompact();await Task.Delay(100);var mini=app.Windows.OfType<CompactWindow>().Single();
    var heart=LayoutTests.Descendants(mini).OfType<Button>().FirstOrDefault(button=>button.ToolTip?.ToString()=="Oblíbená skladba");
    Check(heart!=null,"Compact window exposes current-track heart");mini.Close();window.Close();window=null;
    File.WriteAllText(Path.Combine(Settings.DirectoryPath,"favorites.json"),"bad json");var damaged=new FavoritesService();
    Check(damaged.LoadError!=null,"Malformed favorites report an error without preventing startup");
    try{damaged.Set(a,true);Check(false,"Damaged favorites are protected");}catch(IOException){Check(File.ReadAllText(Path.Combine(Settings.DirectoryPath,"favorites.json"))=="bad json","Damaged favorites are protected from overwriting");}
    Console.WriteLine("Screenshots: "+root);
   }catch(Exception ex){Check(false,ex.ToString());}
   finally{window?.Close();vm?.Dispose();app.Shutdown();}
  };
  app.Run();Console.WriteLine($"RESULT: {passed} passed, {failed} failed");return failed==0?0:1;
 }
 static async Task WaitFor(Func<bool> ready){for(int i=0;i<100&&!ready();i++)await Task.Delay(40);if(!ready())throw new TimeoutException();}
 static void Capture(Window w,string path){w.UpdateLayout();var bitmap=new RenderTargetBitmap((int)w.ActualWidth,(int)w.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(w);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var file=File.Create(path);encoder.Save(file);}
}
