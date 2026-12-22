using System.IO;
using System.Windows.Media.Imaging;
namespace MusicFolderPlayer;
public sealed class LibraryService
{
 public static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase) { ".mp3", ".wav", ".flac", ".aac", ".m4a", ".ogg" };
 // Bounded FIFO eviction keeps the rest of the library warm at capacity.
 readonly Dictionary<string,(long Stamp,long Size,Track Track)> cache = new(StringComparer.OrdinalIgnoreCase);
 readonly Queue<string> trackOrder = new();
 readonly Dictionary<string,Task<BitmapSource?>> covers = new(StringComparer.OrdinalIgnoreCase);
 readonly Queue<string> coverOrder = new();
 static readonly string[] CoverNames = ["folder.jpg","cover.jpg","album.jpg","folder.png","cover.png"];
 public static bool Audio(string path) => Extensions.Contains(System.IO.Path.GetExtension(path));
 public static FolderNode Node(string path) { var n=new FolderNode { Path=path }; n.Children.Add(new FolderNode { Path="…" }); return n; }
 public async Task LoadChildren(FolderNode n)
 {
  if(n.Loaded || n.Loading) return; n.Loading=true;
  try {
   // Count the current directory once. Child counts are collected when a tile
   // comes into view instead of scanning every album before showing the tree.
   var data=await Task.Run(() => (
     Directories: Directory.EnumerateDirectories(n.Path)
        .Where(p => (File.GetAttributes(p)&FileAttributes.ReparsePoint)==0)
        .OrderBy(p=>p,StringComparer.CurrentCultureIgnoreCase).ToArray(),
     Count: Directory.EnumerateFiles(n.Path).Count(Audio)));
   n.Children.ReplaceAll(data.Directories.Select(Node));
   n.Count=data.Count;
   n.Loaded=true;
  } catch(Exception ex) { App.Log(ex); n.Children.Clear(); n.Loaded=false; } finally { n.Loading=false; }
 }
 public async Task<List<Track>> Tracks(string folder,bool recursive,CancellationToken token)
 {
  return await Task.Run(() => {
   var result=new List<Track>();
   var pending=new Stack<string>(); pending.Push(folder);
   while(pending.Count>0) {
    token.ThrowIfCancellationRequested(); var dir=pending.Pop();
    try {
     foreach(var p in Directory.EnumerateFiles(dir)) { token.ThrowIfCancellationRequested(); if(Audio(p)) {try{result.Add(Read(p));}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){App.Log(ex);}} }
     if(recursive) foreach(var sub in Directory.EnumerateDirectories(dir)) if((File.GetAttributes(sub)&FileAttributes.ReparsePoint)==0) pending.Push(sub);
    } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { App.Log(ex); if(dir==folder)throw; }
   }
   return result.OrderBy(t=>System.IO.Path.GetDirectoryName(t.Path)).ThenBy(t=>t.Number==0?uint.MaxValue:t.Number).ThenBy(t=>t.Title,StringComparer.CurrentCultureIgnoreCase).ToList();
  },token);
 }
 public Track Read(string path)
 {
  var info=new FileInfo(path);
  long stamp=info.LastWriteTimeUtc.Ticks, size=info.Length;
  lock(cache) if(cache.TryGetValue(path,out var c) && c.Stamp==stamp && c.Size==size) return c.Track;
  Track t;
  try {
   using var f=TagLib.File.Create(path);
   t=new Track {
    Path=path, Title=string.IsNullOrWhiteSpace(f.Tag.Title)?System.IO.Path.GetFileNameWithoutExtension(path):f.Tag.Title,
    Artist=f.Tag.FirstPerformer ?? "Neznámý interpret", Album=f.Tag.Album??"", Year=f.Tag.Year, Number=f.Tag.Track,
    Duration=f.Properties.Duration, Bitrate=f.Properties.AudioBitrate,
    SampleRate=f.Properties.AudioSampleRate, Channels=f.Properties.AudioChannels
   };
  }
  catch(Exception ex) { App.Log(ex); t=new Track {Path=path,Title=System.IO.Path.GetFileNameWithoutExtension(path)}; }
  lock(cache) {
   if(!cache.ContainsKey(path)){
    if(trackOrder.Count>=10000)cache.Remove(trackOrder.Dequeue());
    trackOrder.Enqueue(path);
   }
   cache[path]=(stamp,size,t);
  }
  return t;
 }
 public async Task<BitmapSource?> Cover(Track? track, string? folder=null)
 {
  if(track!=null) {
   var embedded=await CachedCover(track.Path,true);
   if(embedded!=null)return embedded;
   folder??=Path.GetDirectoryName(track.Path);
  }
  return folder==null ? null : await CachedCover(folder,false);
 }

 // Share both completed images and in-flight reads between all views. Track
 // cache entries hold only embedded art, so folder images are decoded once.
 Task<BitmapSource?> CachedCover(string path,bool embedded)
 {
  lock(covers) {
   if(covers.TryGetValue(path,out var cached))return cached;
   if(coverOrder.Count>=100)covers.Remove(coverOrder.Dequeue());
   coverOrder.Enqueue(path);
   return covers[path]=Task.Run(()=>ReadCover(path,embedded));
  }
 }

 static BitmapSource? ReadCover(string path,bool embedded)
 {
  try {
   if(embedded) {
    using var file=TagLib.File.Create(path,TagLib.ReadStyle.None);
    if(file.Tag.Pictures.FirstOrDefault()?.Data.Data is not {} bytes)return null;
    using var stream=new MemoryStream(bytes);
    return Decode(stream);
   }
   foreach(var name in CoverNames) {
    var imagePath=Path.Combine(path,name);
    if(!File.Exists(imagePath))continue;
    using var stream=File.OpenRead(imagePath);
    return Decode(stream);
   }
  }catch(Exception ex){if(!embedded)App.Log(ex);}
  return null;
 }

 static BitmapSource Decode(Stream stream)
 {
  var image=new BitmapImage();
  image.BeginInit();
  image.CacheOption=BitmapCacheOption.OnLoad;
  image.DecodePixelWidth=384;
  image.StreamSource=stream;
  image.EndInit();
  image.Freeze();
  return image;
 }

 public void InvalidateCovers()
 {
  lock(covers){covers.Clear();coverOrder.Clear();}
 }

 public async Task<(int? Count,BitmapSource? Cover)> FolderPreview(string path,int? count)
 {
  try {
   var cover=await CachedCover(path,false);
   if(count.HasValue && (cover!=null || count==0))return (count,cover);
   var files=await Task.Run(()=>{
    int total=0;
    string? first=null;
    foreach(var file in Directory.EnumerateFiles(path)){
     if(!Audio(file))continue;
     total++;
     if(first==null || StringComparer.CurrentCultureIgnoreCase.Compare(file,first)<0)first=file;
    }
    return (total,first);
   });
   if(cover==null && files.first!=null)cover=await CachedCover(files.first,true);
   return (files.total,cover);
  }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){App.Log(ex);return (count,null);}
 }

 public async Task LoadFolderCover(FolderNode node)
 {
  if(node.CoverChecked)return;
  var preview=await FolderPreview(node.Path,node.Count);
  node.Count=preview.Count;
  node.Cover=preview.Cover;
  node.CoverChecked=true;
 }
}
