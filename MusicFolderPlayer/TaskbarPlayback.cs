using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shell;
namespace MusicFolderPlayer;

/// <summary>Native Windows thumbnail toolbar, attached separately to each visible player window.</summary>
public sealed class TaskbarPlayback : IDisposable
{
 readonly Window window;
 readonly MainViewModel model;
 readonly ThumbButtonInfo play;
 readonly ImageSource playIcon=Icon("M 11,7 L 25,16 L 11,25 Z");
 readonly ImageSource pauseIcon=Icon("M 9,7 H 14 V 25 H 9 Z M 19,7 H 24 V 25 H 19 Z");
 bool disposed;
 public TaskbarPlayback(Window window,MainViewModel model)
 {
  this.window=window;this.model=model;
  play=new ThumbButtonInfo{Command=model.ToggleCommand,DismissWhenClicked=false};
  window.TaskbarItemInfo=new TaskbarItemInfo{ThumbButtonInfos=new ThumbButtonInfoCollection{
   new(){Description="Předchozí skladba",Command=model.PreviousCommand,DismissWhenClicked=false,ImageSource=Icon("M 7,7 H 10 V 25 H 7 Z M 25,7 L 11,16 L 25,25 Z")},
   play,
   new(){Description="Další skladba",Command=model.NextCommand,DismissWhenClicked=false,ImageSource=Icon("M 22,7 H 25 V 25 H 22 Z M 7,7 L 21,16 L 7,25 Z")}
  }};
  model.PropertyChanged+=Changed;window.Closed+=Closed;Update();
 }
 static ImageSource Icon(string path)
 {
  // A transparent bounding drawing gives all three glyphs identical dimensions.
  var drawing=new DrawingGroup();drawing.Children.Add(new GeometryDrawing(Brushes.Transparent,null,new RectangleGeometry(new Rect(0,0,32,32))));
  drawing.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(115,115,115)),null,Geometry.Parse(path)));
  drawing.Freeze();var image=new DrawingImage(drawing);image.Freeze();return image;
 }
 void Changed(object? sender,PropertyChangedEventArgs e)
 {
  if(e.PropertyName is nameof(MainViewModel.Position) or nameof(MainViewModel.Duration))UpdateProgress();
  else if(e.PropertyName is nameof(MainViewModel.PlayLabel) or nameof(MainViewModel.Current))Update();
 }
 void UpdateProgress()
 {
  if(!disposed && window.TaskbarItemInfo is {} info)
   info.ProgressValue=model.Duration>0?Math.Clamp(model.Position/model.Duration,0,1):0;
 }
 void Update()
 {
  if(disposed||window.TaskbarItemInfo==null)return;
  bool playing=model.Audio.Playing;
  play.Description=playing?"Pozastavit":"Přehrát";play.ImageSource=playing?pauseIcon:playIcon;
  var taskbar=window.TaskbarItemInfo;taskbar.Description=model.Current==null?"Music Folder Player":$"{model.CurrentTitle} — {model.CurrentArtist}";
  UpdateProgress();
  taskbar.ProgressState=model.Current==null?TaskbarItemProgressState.None:playing?TaskbarItemProgressState.Normal:TaskbarItemProgressState.Paused;
 }
 void Closed(object? sender,EventArgs e)=>Dispose();
 public void Dispose(){if(disposed)return;disposed=true;model.PropertyChanged-=Changed;window.Closed-=Closed;}
}
