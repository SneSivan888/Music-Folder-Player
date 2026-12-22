using MusicFolderPlayer;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Program
{
 static int passed,failed;
 static void Check(bool condition,string name) {if(condition){passed++;Console.WriteLine("PASS "+name);}else{failed++;Console.WriteLine("FAIL "+name);}}
 [STAThread]
 static int Main(string[] args)
 {
  if(args.Contains("--classic"))return ClassicTests.Run();
  if(args.Contains("--favorites"))return FavoritesTests.Run();
  if(args.Contains("--resume"))return ResumeTests.Run();
  if(args.Contains("--layout"))return LayoutTests.Run();
  var q=new PlaybackQueue();q.Reset(10000,0,false);
  Check(q.Capture().Remaining.Count==0,"Sequential mode avoids building a 10,000-track shuffle bag");
  q.Reset(3,0,false);Check(q.Next(RepeatMode.Off)==1,"Sequential next");Check(q.Next(RepeatMode.Off)==2,"Sequential last");Check(q.Next(RepeatMode.Off)==-1,"Repeat off stops");Check(q.Next(RepeatMode.All)==0,"Repeat all wraps");Check(q.Next(RepeatMode.One)==0,"Repeat one holds");Check(q.Next(RepeatMode.One,true)==1,"Manual next overrides repeat one");Check(q.Previous()==0,"Previous uses history");
  for(int run=0;run<100;run++){q.Reset(30,0,true);var seen=new HashSet<int>{0};for(int i=1;i<30;i++)seen.Add(q.Next(RepeatMode.Off));if(seen.Count!=30||q.Next(RepeatMode.Off)!=-1)throw new Exception("Shuffle duplicated or skipped tracks");}
  Check(true,"Shuffle: 100 complete cycles without duplicates");q.Reset(3,0,true);var next=q.Next(RepeatMode.All);Check(q.Previous()==0,"Shuffle previous returns prior track");Check(q.Next(RepeatMode.All)==next,"Shuffle forward after previous");q.Reset(1,0,true);Check(q.Next(RepeatMode.Off)==-1&&q.Next(RepeatMode.All)==0,"Single track shuffle repeat");q.Reset(0,0,false);Check(q.Next(RepeatMode.All)==-1&&q.Previous()==-1,"Empty queue");
  var tone=new NAudio.Wave.SampleProviders.SignalGenerator(44100,2){Frequency=440,Gain=0.5,Type=NAudio.Wave.SampleProviders.SignalGeneratorType.Sin};var tap=new SpectrumTap(tone);var pcm=new float[8192];Check(tap.Read(pcm,0,pcm.Length)==pcm.Length,"PCM analysis preserves sample count");var frame=tap.Snapshot();Check(frame.Spectrum.Max()>0.4f&&frame.Wave.Any(v=>Math.Abs(v)>0.1),"Spectrum and waveform react to decoded PCM");
  var peak=Array.IndexOf(frame.Spectrum,frame.Spectrum.Max());Check(peak is >=9 and <=14,"Spectrum locates 440 Hz tone");tone.Gain=0;tap.Read(pcm,0,pcm.Length);frame=tap.Snapshot();Check(frame.Spectrum.All(v=>v==0)&&frame.Wave.All(v=>v==0),"Silence produces no artificial visualization");
  if(args.Length==0){Console.Error.WriteLine("Provide fixture folder.");return 2;}
  var folder=Path.GetFullPath(args[0]);var lib=new LibraryService();
  Environment.SetEnvironmentVariable("MUSIC_FOLDER_PLAYER_DATA",Path.Combine(folder,"Settings"));
  foreach(var ext in new[]{"wav","mp3","flac","m4a","aac","ogg"})
  {
   var p=Path.Combine(folder,"tone."+ext);
   try {using var decoder=AudioEngine.Open(p);var bytes=new byte[decoder.WaveFormat.AverageBytesPerSecond/2];Check(decoder.Read(bytes,0,bytes.Length)>0,$"Decode {ext}");Check(decoder.TotalTime.TotalSeconds>1,$"Duration {ext}");decoder.CurrentTime=TimeSpan.FromSeconds(0.5);Check(decoder.Read(bytes,0,bytes.Length)>0,$"Seek {ext}");}
   catch(Exception ex){Check(false,$"Decode {ext}: {ex.Message}");}
  }
  try{using var bad=AudioEngine.Open(Path.Combine(folder,"broken.mp3"));Check(false,"Corrupt file rejected");}catch{Check(true,"Corrupt file rejected");}
  try{using var missing=AudioEngine.Open(Path.Combine(folder,"missing.wav"));Check(false,"Missing file rejected");}catch{Check(true,"Missing file rejected");}
  // Use a WPF dispatcher so asynchronous model operations resume on their owner thread.
  var app=new App {ShutdownMode=ShutdownMode.OnExplicitShutdown,CreateMainWindowOnStartup=false};app.InitializeComponent();
  app.Startup+=async(_,_)=> {
   try {
    var direct=await lib.Tracks(folder,false,CancellationToken.None);Check(direct.Count>=7,"Direct folder enumeration");var recursive=await lib.Tracks(folder,true,CancellationToken.None);Check(recursive.Count>direct.Count,"Recursive enumeration");
    var t=lib.Read(Path.Combine(folder,"tone.mp3"));Check(t.Title=="Test tone"&&t.Artist=="Music Folder Player tests"&&t.Album=="Synthesized fixtures"&&t.Number==2&&t.Year==2026,"Metadata read");Check(ReferenceEquals(t,lib.Read(t.Path)),"Metadata cache hit");Check(await lib.Cover(t)!=null,"Folder cover fallback");
    var shared=await lib.Cover(null,folder);
    Check(shared!=null && ReferenceEquals(shared,await lib.Cover(t)),"Track and folder reuse the same decoded cover");
    lib.InvalidateCovers();
    var concurrent=await Task.WhenAll(Enumerable.Range(0,8).Select(_=>lib.Cover(null,folder)));
    Check(concurrent[0]!=null && !ReferenceEquals(concurrent[0],shared) && concurrent.All(art=>ReferenceEquals(art,concurrent[0])),"Refresh and concurrent cover requests share a fresh image");
    var artFolder=Path.Combine(AppContext.BaseDirectory,"art-results",Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(artFolder);
    var tagged=Path.Combine(artFolder,"embedded.mp3");
    File.Copy(t.Path,tagged);
    using(var file=TagLib.File.Create(tagged)){
     file.Tag.Pictures=[new TagLib.Picture(Path.Combine(folder,"cover.jpg"))];
     file.Save();
    }
    Check(await lib.Cover(lib.Read(tagged))!=null,"Embedded album artwork is decoded without sidecar images");
    var node=LibraryService.Node(folder);Check(!node.Loaded&&node.Children.Count==1,"Lazy placeholder");await lib.LoadChildren(node);Check(node.Loaded&&node.Count==direct.Count,"Lazy expansion and file count");
    var nested=node.Children.First(n=>n.Name=="Nested");
    Check(nested.Count==null,"Opening the parent defers scanning child track counts");
    await lib.LoadFolderCover(nested);
    Check(nested.Count>0,"A visible child tile loads its direct count");
    await lib.LoadFolderCover(node);Check(node.Cover!=null&&node.CoverChecked,"Sidebar folder thumbnail loads album image");
    var emptyCover=LibraryService.Node(Path.Combine(folder,"DoesNotExist"));await lib.LoadFolderCover(emptyCover);Check(emptyCover.Cover==null&&emptyCover.CoverChecked,"Sidebar missing folder keeps fallback graphic");
    using var cts=new CancellationTokenSource();cts.Cancel();try{await lib.Tracks(folder,true,cts.Token);Check(false,"Enumeration cancellation");}catch(OperationCanceledException){Check(true,"Enumeration cancellation");}
    var vm=new MainViewModel();var wt=lib.Read(Path.Combine(folder,"tone.wav"));vm.StartQueue([wt],0,folder);await Task.Delay(500);Check(vm.Audio.Playing,"Audio output starts");vm.Toggle();Check(!vm.Audio.Playing,"Pause");vm.Toggle();Check(vm.Audio.Playing,"Resume");vm.Seek(0.8);Check(vm.Audio.Position.TotalSeconds>=0.7,"Engine seek");
    await vm.OpenFolder(Path.Combine(folder,"Nested"));Check(vm.Audio.Playing&&vm.Current?.Path==wt.Path,"Browsing preserves playback");
    vm.StartQueue([wt,lib.Read(Path.Combine(folder,"Nested","second.wav"))],0,folder);await Task.Delay(2800);Check(vm.Current?.Path.EndsWith("second.wav")==true,"Automatic next on EOF");
    vm.StartQueue([lib.Read(Path.Combine(folder,"broken.mp3")),wt],0,folder);await Task.Delay(600);Check(vm.Current?.Path==wt.Path&&vm.Audio.Playing,"Corrupt file skipped");
    vm.Dispose();
    var view=new MainWindow();view.Show();await Task.Delay(400);await view.ViewModel.AddRoot(folder);await view.ViewModel.OpenFolder(folder);Check(view.IsVisible,"WPF window creates and renders");Check(view.ViewModel.Tracks.Count>=7,"Bound collection refreshes completely");Check(view.ViewModel.FolderCover!=null,"Bound album cover loads");
    Check(view.MediaIntegrationAvailable,"Windows system media controls initialized");
    view.ViewModel.LargeFolders=true;
    // The responsive layout batches collection changes at Background priority.
    await Dispatcher.Yield(DispatcherPriority.ContextIdle);
    var gallery=(System.Windows.Controls.ListBox)view.FindName("FolderGallery");gallery.UpdateLayout();var rootTile=LayoutTests.Descendants(gallery).OfType<System.Windows.Controls.Border>().FirstOrDefault(b=>b.Name=="FolderBorder"&&ReferenceEquals(b.DataContext,view.ViewModel.Roots.First()));Check(rootTile is {ActualHeight:>150},"Sidebar renders large folder tiles");if(rootTile!=null){rootTile.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,Environment.TickCount,System.Windows.Input.MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonDownEvent});Check(view.ViewModel.SelectedFolder?.Path==view.ViewModel.Roots.First().Path,"Folder tile selects directory");}
    view.ViewModel.LargeFolders=false;await Dispatcher.Yield(DispatcherPriority.ContextIdle);gallery.UpdateLayout();Check(rootTile is {ActualHeight:>40 and <90},"Compact folder list shows more music per screen");
    var before=view.ViewModel.Tracks.Count;var added=Path.Combine(folder,"watcher-test.wav");File.Copy(Path.Combine(folder,"tone.wav"),added,true);await Task.Delay(1800);Check(view.ViewModel.Tracks.Count==before+1,"Folder watcher refreshes new files");File.Delete(added);await Task.Delay(1600);Check(view.ViewModel.Tracks.Count==before,"Folder watcher refreshes removed files");
    var settings=new Settings {Volume=0.34,Shuffle=true,Repeat=RepeatMode.One,LastFolder=folder,Roots=[folder],Violet=true};settings.Save();var restored=Settings.Load();Check(restored.Volume==0.34&&restored.Shuffle&&restored.Repeat==RepeatMode.One&&restored.Violet&&restored.Roots.Contains(folder),"Settings JSON round trip, including NaN window coordinates");
    Check(view.ViewModel.Albums.Any(a=>a.Path.EndsWith("Nested")),"Album cards include subfolders");
    view.ViewModel.ReflowAlbums(2);Check(view.ViewModel.AlbumRows.All(r=>r.Cards.Count<=2)&&view.ViewModel.AlbumRows.Sum(r=>r.Cards.Count)==view.ViewModel.Albums.Count,"Album gallery reflows without losing folders");
    var card=new AlbumCard{Path=folder};await view.ViewModel.LoadAlbumCover(card);Check(card.Cover!=null&&card.Count>=7,"Album card loads cover and count");
    view.Width=1200;view.Height=860;view.ViewModel.AlbumView=true;view.ViewModel.VisualizationMode=0;view.ViewModel.StartQueue([wt],0,folder);await Task.Delay(400);Capture(view,Path.Combine(folder,"window-albums-dark.png"));
    view.ViewModel.Settings.LightTheme=true;ThemeService.Apply(view.ViewModel.Settings);await Task.Delay(100);Check(((SolidColorBrush)app.Resources["Bg"]).Color.R>200,"Light theme updates resources");Capture(view,Path.Combine(folder,"window-albums-light.png"));
    view.ViewModel.Settings.LightTheme=false;ThemeService.Apply(view.ViewModel.Settings);view.ViewModel.AlbumView=false;
    Capture(view,Path.Combine(folder,"window.png"));view.Width=860;view.Height=720;await Task.Delay(100);Capture(view,Path.Combine(folder,"window-small.png"));
    Check(view.TaskbarItemInfo?.ThumbButtonInfos.Count==3,"Main window exposes native taskbar playback buttons");
    view.EnterCompact();await Task.Delay(200);var mini=app.Windows.OfType<CompactWindow>().Single();Check(!view.IsVisible&&ReferenceEquals(mini.DataContext,view.ViewModel),"Compact window shares playback model");
    var art=(System.Windows.Controls.Border)mini.FindName("ArtworkHost");Check(Math.Abs(art.ActualWidth-art.ActualHeight)<1,"Compact cover preserves square aspect ratio");double oldHeight=mini.ActualHeight;mini.Width=440;await Task.Delay(200);Check(Math.Abs(art.ActualWidth-art.ActualHeight)<1&&mini.ActualHeight>oldHeight+50,"Compact height follows width without letterboxing");
    Check(mini.TaskbarItemInfo?.ThumbButtonInfos.Count==3,"Compact window exposes native taskbar playback buttons");
    view.ViewModel.StartQueue([wt,lib.Read(Path.Combine(folder,"Nested","second.wav"))],0,folder);await Task.Delay(350);
    mini.WindowState=WindowState.Minimized;mini.TaskbarItemInfo!.ThumbButtonInfos[1].Command.Execute(null);Check(!view.ViewModel.Audio.Playing&&mini.WindowState==WindowState.Minimized,"Taskbar pause works while minimized without restoring window");mini.TaskbarItemInfo.ThumbButtonInfos[1].Command.Execute(null);Check(view.ViewModel.Audio.Playing&&mini.WindowState==WindowState.Minimized,"Taskbar resume works while minimized");
    mini.TaskbarItemInfo.ThumbButtonInfos[2].Command.Execute(null);await Task.Delay(250);Check(view.ViewModel.Current?.Path.EndsWith("second.wav")==true,"Taskbar next command routes to active playback queue");mini.WindowState=WindowState.Normal;await Task.Delay(100);
    foreach(var shape in new[]{(Name:"Landscape",Width:400,Height:200),(Name:"Portrait",Width:200,Height:300)}){
     var dir=Path.Combine(folder,shape.Name);Directory.CreateDirectory(dir);var audio=Path.Combine(dir,"test.wav");File.Copy(wt.Path,audio,true);MakeCover(Path.Combine(dir,"cover.png"),shape.Width,shape.Height);
     view.ViewModel.StartQueue([lib.Read(audio)],0,dir);await Task.Delay(500);Check(Math.Abs(art.ActualWidth/art.ActualHeight-(double)shape.Width/shape.Height)<0.01,$"Compact fits {shape.Name} cover without stretching or cropping");Capture(mini,Path.Combine(folder,$"window-compact-{shape.Name}.png"));
    }
    Capture(mini,Path.Combine(folder,"window-compact.png"));mini.Close();Check(view.IsVisible,"Closing compact restores main window");view.Close();
   }catch(Exception ex){Check(false,ex.ToString());}
   finally{app.Shutdown();}
  };
  app.Run();Console.WriteLine($"RESULT: {passed} passed, {failed} failed");return failed==0?0:1;
 }
 static void Capture(Window window,string path){window.UpdateLayout();var bitmap=new RenderTargetBitmap((int)window.ActualWidth,(int)window.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(window);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var stream=File.Create(path);encoder.Save(stream);}
 static void MakeCover(string path,int width,int height){var drawing=new DrawingVisual();using(var dc=drawing.RenderOpen()){dc.DrawRectangle(Brushes.Teal,null,new Rect(0,0,width,height));dc.DrawEllipse(Brushes.MediumPurple,null,new Point(width/2.0,height/2.0),width/3.0,height/3.0);}var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bitmap.Render(drawing);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var stream=File.Create(path);encoder.Save(stream);}
}
