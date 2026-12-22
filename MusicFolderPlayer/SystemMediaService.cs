using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Windows.Media;
namespace MusicFolderPlayer;
// Desktop SMTC: acquire the controls for this HWND rather than a UWP CoreWindow.
public sealed class SystemMediaService : IDisposable
{
 readonly SystemMediaTransportControls controls;
 readonly MainViewModel vm;
 readonly Window window;
 public SystemMediaService(Window window,MainViewModel vm)
 {
  this.vm=vm;this.window=window;
  controls=SystemMediaTransportControlsInterop.GetForWindow(new WindowInteropHelper(window).Handle);
  controls.IsPlayEnabled=true;controls.IsPauseEnabled=true;controls.IsNextEnabled=true;controls.IsPreviousEnabled=true;controls.IsEnabled=true;
  controls.ButtonPressed+=Button;vm.CurrentChanged+=Update;vm.PlaybackChanged+=Update;
 }
 void Button(SystemMediaTransportControls sender,SystemMediaTransportControlsButtonPressedEventArgs args)=>window.Dispatcher.BeginInvoke(()=>{
  switch(args.Button){case SystemMediaTransportControlsButton.Play:if(!vm.Audio.Playing)vm.Toggle();break;case SystemMediaTransportControlsButton.Pause:if(vm.Audio.Playing)vm.Toggle();break;case SystemMediaTransportControlsButton.Next:_=vm.Advance(true);break;case SystemMediaTransportControlsButton.Previous:vm.Previous();break;}
 });
 void Update()
 {
  try {controls.PlaybackStatus=vm.Audio.Playing?MediaPlaybackStatus.Playing:MediaPlaybackStatus.Paused;var updater=controls.DisplayUpdater;updater.Type=MediaPlaybackType.Music;updater.MusicProperties.Title=vm.CurrentTitle;updater.MusicProperties.Artist=vm.CurrentArtist;updater.MusicProperties.AlbumTitle=vm.Current?.Album??"";updater.Update();}catch(Exception ex){App.Log(ex);}
 }
 public void Dispose(){controls.ButtonPressed-=Button;vm.CurrentChanged-=Update;vm.PlaybackChanged-=Update;controls.IsEnabled=false;}
}
