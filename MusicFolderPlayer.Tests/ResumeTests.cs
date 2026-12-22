using MusicFolderPlayer;
using NAudio.Wave;
using System.IO;
using System.Windows;

internal static class ResumeTests
{
 static int passed,failed;
 static void Check(bool condition,string name){Console.WriteLine((condition?"PASS ":"FAIL ")+name);if(condition)passed++;else failed++;}
 public static int Run()
 {
  var testRoot=Path.Combine(AppContext.BaseDirectory,"resume-results",Guid.NewGuid().ToString("N"));
  Console.WriteLine("Test data: "+testRoot);
  Directory.CreateDirectory(testRoot);
  Environment.SetEnvironmentVariable("MUSIC_FOLDER_PLAYER_DATA",Path.Combine(testRoot,"settings"));
  // Test the exact shuffle continuation and Previous history across a serialized snapshot.
  var original=new PlaybackQueue();original.Reset(20,3,true);for(int i=0;i<7;i++)original.Next(RepeatMode.Off);
  var session=new PlaybackSession{Paths=Enumerable.Range(0,20).Select(i=>Path.Combine(testRoot,i+".wav")).ToList(),Folder=testRoot,PositionSeconds=12.5,Navigation=original.Capture()};
  new Settings{Shuffle=true,Repeat=RepeatMode.All,Playback=session}.Save();
  var settings=Settings.Load();var snapshot=settings.Playback!;
  if(snapshot==null){var errorFile=Path.Combine(Settings.DirectoryPath,"errors.log");Console.Error.WriteLine(File.Exists(errorFile)?File.ReadAllText(errorFile):"Settings file was not saved or could not be deserialized.");return 1;}
  Check(snapshot.PositionSeconds==12.5&&snapshot.Paths.SequenceEqual(session.Paths)&&settings.Shuffle&&settings.Repeat==RepeatMode.All,"Playback session JSON round trip");
  var restored=new PlaybackQueue();restored.Restore(20,true,snapshot.Navigation,Enumerable.Range(0,20).ToDictionary(i=>i));
  Check(restored.Index==original.Index&&restored.Previous()==original.Previous(),"Restored shuffle current track and Previous history");
  var a=new List<int>();var b=new List<int>();for(int i=0;i<14;i++){a.Add(original.Next(RepeatMode.Off));b.Add(restored.Next(RepeatMode.Off));}
  Check(a.SequenceEqual(b),"Restored shuffle keeps the exact remaining order without replaying heard tracks");
  var filtered=new PlaybackQueue();filtered.Restore(3,true,new QueueState{Index=4,Remaining=[0,1,3,2],History=[0,1,3]},new Dictionary<int,int>{{0,0},{2,1},{4,2}});
  Check(filtered.Index==2&&filtered.Next(RepeatMode.Off)==1&&filtered.Next(RepeatMode.Off)==0&&filtered.Next(RepeatMode.Off)==-1,"Missing queue entries are remapped without duplicates");

  var app=new App{ShutdownMode=ShutdownMode.OnExplicitShutdown,CreateMainWindowOnStartup=false};app.InitializeComponent();
  app.Startup+=async(_,_)=>{
   MainViewModel? vm=null;
   try{
    var music=Path.Combine(testRoot,"music");Directory.CreateDirectory(music);
    var paths=Enumerable.Range(0,3).Select(i=>Path.Combine(music,i+".wav")).ToList();
    foreach(var path in paths){using var writer=new WaveFileWriter(path,new WaveFormat(8000,16,1));writer.Write(new byte[8000*2*30],0,8000*2*30);}
    new Settings{Roots=[music],LastFolder=music}.Save();
    vm=new MainViewModel();await vm.Initialize();
    Check(vm.Current==null&&!vm.Audio.Loaded,"Old settings without a playback session still open normally");
    var tracks=paths.Select(vm.Library.Read).ToList();vm.StartQueue([tracks[2],tracks[0],tracks[1]],1,music);
    await WaitFor(()=>vm.Current?.Path==paths[0]&&vm.Audio.Playing);
    vm.Toggle();vm.Seek(12.5);await vm.OpenFolder(testRoot);
    vm.Dispose();vm=null;
    var saved=Settings.Load().Playback!;
    Check(saved.Paths.SequenceEqual(new[]{paths[2],paths[0],paths[1]})&&saved.Navigation.Index==1&&Math.Abs(saved.PositionSeconds-12.5)<0.1,"Closing saves sorted queue, selected track and exact seek position while browsing elsewhere");
    vm=new MainViewModel();await vm.Initialize();
    Check(vm.Current?.Path==paths[0]&&!vm.Audio.Playing&&Math.Abs(vm.Position-12.5)<0.1,"Reopening restores the correct track and position, paused");
    Check(vm.Settings.LastFolder==testRoot,"Browsing folder restores independently of playback folder");
    vm.Toggle();await Task.Delay(350);
    Check(vm.Audio.Playing&&vm.Audio.Position.TotalSeconds>12.5,"Play continues from saved position");
    await Task.Delay(5200);
    Check(Settings.Load().Playback!.PositionSeconds>16,"Periodic checkpoint saves progress without closing");
    await vm.Advance(true);
    Check(vm.Current?.Path==paths[1],"Next follows the original saved queue order");
    vm.Toggle();vm.Seek(7.25);vm.Dispose();vm=null;
    vm=new MainViewModel();await vm.Initialize();
    Check(vm.Current?.Path==paths[1]&&Math.Abs(vm.Position-7.25)<0.1,"A second close and reopen saves the new current track");
    vm.Dispose();vm=null;

    var missingSettings=Settings.Load();missingSettings.Playback!.Navigation.Index=1;missingSettings.Playback.PositionSeconds=19;missingSettings.Save();
    File.Delete(paths[0]);
    vm=new MainViewModel();await vm.Initialize();
    Check(vm.Current?.Path==paths[1]&&!vm.Audio.Playing&&vm.Position<0.1,"Deleted current track falls back to next available track at zero, paused");
    vm.Dispose();vm=null;

    var unavailable=Settings.Load();unavailable.Playback!.Paths=[Path.Combine(music,"missing.wav")];unavailable.Playback.PositionSeconds=11;unavailable.Save();
    vm=new MainViewModel();await vm.Initialize();
    Check(vm.Current==null&&Settings.Load().Playback?.PositionSeconds==11,"Unavailable disk retains the saved session without breaking startup");
    vm.Dispose();vm=null;
    var invalid=Settings.Load();invalid.Playback=new PlaybackSession{Paths=[paths[1]],PositionSeconds=double.NaN};invalid.Save();
    vm=new MainViewModel();await vm.Initialize();Check(vm.Audio.Loaded&&vm.Position==0,"Invalid saved position is normalized to zero");
    vm.Toggle();await Task.Delay(200);vm.Dispose();vm=null;
    var playingPosition=Settings.Load().Playback!.PositionSeconds;
    vm=new MainViewModel();await vm.Initialize();Check(!vm.Audio.Playing&&Math.Abs(vm.Position-playingPosition)<0.1,"Closing while playing restores the saved position paused");
    vm.Dispose();vm=null;
    var beyondEnd=Settings.Load();beyondEnd.Playback!.PositionSeconds=1e100;beyondEnd.Save();
    vm=new MainViewModel();await vm.Initialize();Check(vm.Audio.Loaded&&Math.Abs(vm.Position-vm.Duration)<0.1,"Huge saved position clamps to track duration without overflow");
   }catch(Exception ex){Check(false,ex.ToString());}
   finally{vm?.Dispose();app.Shutdown();}
  };
  app.Run();Console.WriteLine($"RESULT: {passed} passed, {failed} failed");Console.WriteLine("Test data: "+testRoot);return failed==0?0:1;
 }
 static async Task WaitFor(Func<bool> ready){for(int i=0;i<100;i++){if(ready())return;await Task.Delay(50);}throw new TimeoutException("Audio did not become ready within 5 seconds.");}
}
