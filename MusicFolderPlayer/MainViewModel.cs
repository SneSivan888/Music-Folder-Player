using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
namespace MusicFolderPlayer;
public sealed partial class MainViewModel : Observable, IDisposable
{
 public FavoritesService Favorites {get;}=new();
 bool browsingFavorites, browsingRoots;
 public bool BrowsingFavorites {get=>browsingFavorites;private set=>Set(ref browsingFavorites,value);}
 public int FavoriteCount => Favorites.Count;
 public Command FavoriteCommand { get; }
 public Command FavoritesCommand=>new(_=>_=ShowFavorites());
 public string CurrentFavoriteLabel=>Current?.FavoriteLabel??"♡";
 public string FavoritesLabel=>$"♥ Oblíbené ({Favorites.Count})";
 public Settings Settings { get; }=Settings.Load();
 public LibraryService Library { get; }=new();
 public AudioEngine Audio { get; }=new();
 readonly PlaybackQueue navigator=new();
 readonly List<FileSystemWatcher> watchers=[];
 readonly SemaphoreSlim audioGate=new(1,1);
 readonly DispatcherTimer timer=new() { Interval=TimeSpan.FromMilliseconds(250) };
 readonly DispatcherTimer refreshTimer=new() { Interval=TimeSpan.FromMilliseconds(700) };
 readonly DispatcherTimer saveTimer=new() { Interval=TimeSpan.FromSeconds(1) };
 CancellationTokenSource? folderCancellation;
 List<Track> queue=[];
 List<string>? sessionPaths;
 int playVersion, folderVersion, queueLoadVersion;
 bool disposed, loadingAudio, refreshPending;
 DateTime lastPlaybackSave=DateTime.UtcNow;
 string? playingFolder, loadedFolder;
 public ObservableCollection<FolderNode> Roots { get; }=[];
 public FolderLayout FolderLayout {get;}
 public TrackCollection Tracks { get; }=[];
 public BulkCollection<AlbumCard> Albums {get;}=[];
 public BulkCollection<AlbumRow> AlbumRows {get;}=[];
 int albumColumns=3;
 public void ReflowAlbums(int columns,bool force=false){columns=Math.Clamp(columns,1,12);if(columns==albumColumns&&!force)return;albumColumns=columns;AlbumRows.ReplaceAll(Albums.Chunk(columns).Select(chunk=>new AlbumRow(chunk)));}
 public bool BrowsingRoots {get=>browsingRoots;private set=>Set(ref browsingRoots,value);}
 public bool LargeFolders { get=>Settings.LargeFolders; set { Settings.LargeFolders=value;Notify();SaveSoon(); } }
 public bool ShowEqualizer { get=>Settings.ShowEqualizer; set { Settings.ShowEqualizer=value;Notify();SaveSoon(); } }
 public Command ToggleEqualizerPanelCommand => new(_=>ShowEqualizer=!ShowEqualizer);
 public bool AlbumView {get=>Settings.AlbumView;set{Settings.AlbumView=value;Notify();Notify(nameof(ListSummary));SaveSoon();}}
 public string ListSummary => AlbumView ? $"Alba: {Albums.Count}" : TrackSummary;
 public int VisualizationMode {get=>Settings.VisualizationMode;set{Settings.VisualizationMode=value;Notify();Notify(nameof(VisualizationLabel));Notify(nameof(VisualizationOff));SaveSoon();}}
 public bool VisualizationOff => VisualizationMode==2;
 public string VisualizationLabel=>VisualizationMode switch{0=>"Vizualizace: spektrum",1=>"Vizualizace: křivka",_=>"Vizualizace: vypnuto"};
 public Command VisualizationCommand=>new(_=>VisualizationMode=(VisualizationMode+1)%3);
 public ICollectionView TrackView { get; }
 FolderNode? selectedFolder;
 public FolderNode? SelectedFolder { get=>selectedFolder; set {var previous=selectedFolder;if(Set(ref selectedFolder,value)){if(previous!=null)previous.IsSelected=false;if(value!=null){value.IsSelected=true;_=OpenFolder(value.Path);}}} }
 string folderTitle="Tvoje hudba. Tvoje složky.",folderPath="Přidej adresář s hudbou a vyber album.",status="Připraveno",search="";
 public string FolderTitle { get=>folderTitle; set=>Set(ref folderTitle,value); }
 public string FolderPath { get=>folderPath; set=>Set(ref folderPath,value); }
 public string Status { get=>status; set=>Set(ref status,value); }
 public string FolderSearch { get=>search; set { if(Set(ref search,value)) FolderLayout.Refresh(); } }
 public string TrackSummary => $"{Track.CountLabel(Tracks.Count)} · {Clock(Tracks.Sum(t=>t.Duration.TotalSeconds))}";
 Track? current,selectedTrack;
 public Track? SelectedTrack { get=>selectedTrack; set=>Set(ref selectedTrack,value); }
 public Track? Current { get=>current; private set { Set(ref current,value); Notify(nameof(CurrentFolder));Notify(nameof(CurrentTitle)); Notify(nameof(CurrentArtist)); Notify(nameof(CurrentFavoriteLabel)); } }
 public string CurrentFolder => Current==null ? "" : Path.GetDirectoryName(Current.Path) ?? "";
 public string CurrentTitle => Current?.Title ?? "Žádná skladba";
 public string CurrentArtist => Current?.Artist ?? "Vyber hudbu z knihovny";
 public string SourceDetails => Current==null ? "" : $"{SourceInfo} · {ChannelText.ToLowerInvariant()}";
 public string SourceInfo => Current is { } t ? string.Join(" · ", new[]{ t.Format,
  t.Bitrate > 0 ? $"{t.Bitrate} kb/s" : "", t.SampleRate > 0 ? $"{SampleRateText} kHz" : "" }.Where(s=>s.Length>0)) : "";
 ImageSource? folderCover,currentCover;
 public ImageSource? FolderCover { get=>folderCover; private set=>Set(ref folderCover,value); }
 public ImageSource? CurrentCover { get=>currentCover; private set=>Set(ref currentCover,value); }
 double position,duration;
 public double Position { get=>position; set { if(Set(ref position,value)){Notify(nameof(TimeText));Notify(nameof(ClockText));} } }
 public double Duration { get=>duration; private set { if(Set(ref duration,value)){Notify(nameof(TimeText));Notify(nameof(SeekMaximum));Notify(nameof(DurationText));Notify(nameof(ClockText));} } }
 public double SeekMaximum => Math.Max(1,Duration);
 public string TimeText => $"{Clock(Position)} / {Clock(Duration)}";
 public bool IsSeeking { get; set; }
 public double Volume { get=>Settings.Volume; set { Settings.Volume=Math.Clamp(value,0,1); UpdateVolume(); Notify(); SaveSoon(); } }
 bool muted;
 public bool Muted { get=>muted; set { Set(ref muted,value); UpdateVolume(); Notify(nameof(MuteLabel)); } }
 public string MuteLabel => Muted ? "🔇" : "🔊";
 public bool Shuffle { get=>Settings.Shuffle; set { Settings.Shuffle=value; navigator.SetShuffle(value); Notify(); Notify(nameof(ShuffleLabel)); SaveSoon(); } }
 public string ShuffleLabel => Shuffle ? "⤨ Náhodně •" : "⤨ Náhodně";
 public string RepeatLabel => Settings.Repeat switch { RepeatMode.All=>"↻ Vše", RepeatMode.One=>"↻ Jedna", _=>"↻ Vypnuto" };
 public bool IsPlaying => !loadingAudio && Audio.Playing;
 public string DurationText => Clock(Duration);
 public string PlayLabel => IsPlaying ? "❚❚" : "▶";
 public Command ToggleCommand { get; }
 public Command NextCommand { get; }
 public Command PreviousCommand { get; }
 public Command ShuffleCommand { get; }
 public Command RepeatCommand { get; }
 public Command MuteCommand { get; }
 public Command PlayFolderCommand { get; }
 public Command PlayRecursiveCommand { get; }
 public Command RemoveCommand { get; }
 public Command RefreshCommand { get; }
 public MainViewModel()
 {
  FavoriteCommand=new(p=>ToggleFavorite(p as Track??Current));
  InitializeDeck();
  PropertyChanged += (_, e) => {
   if (e.PropertyName == nameof(TrackSummary)) Notify(nameof(ListSummary));
   if (e.PropertyName == nameof(PlayLabel)) {
    timer.IsEnabled = IsPlaying;
    Notify(nameof(IsPlaying));
   }
  };
  Albums.CollectionChanged += (_, _) => { if (AlbumView) Notify(nameof(ListSummary)); };
  if(Favorites.LoadError!=null)Status=Favorites.LoadError;
  FolderLayout=new(Roots,()=>FolderSearch);
  TrackView=CollectionViewSource.GetDefaultView(Tracks);
  ToggleCommand=new(_=>Toggle()); NextCommand=new(_=>_=Advance(true)); PreviousCommand=new(_=>Previous());
  ShuffleCommand=new(_=>Shuffle=!Shuffle); RepeatCommand=new(_=>{ Settings.Repeat=(RepeatMode)(((int)Settings.Repeat+1)%3); Notify(nameof(RepeatLabel)); Notify(nameof(Repeat)); SaveSoon(); });
  MuteCommand=new(_=>Muted=!Muted);
  PlayFolderCommand=new(_=>_=PlayFolder(false)); PlayRecursiveCommand=new(_=>_=PlayFolder(true));
  RemoveCommand=new(_=>RemoveRoot()); RefreshCommand=new(_=>_=Refresh());
  Audio.Ended+=OnEnded;
  timer.Tick+=(_,_)=>{
   if(disposed||loadingAudio||!Audio.Playing){ timer.Stop();return; }
   if(!IsSeeking)Position=Audio.Position.TotalSeconds;
   if(DateTime.UtcNow-lastPlaybackSave>=TimeSpan.FromSeconds(5))SavePlayback();
  };
  refreshTimer.Tick+=async(_,_)=>{ refreshTimer.Stop(); await Refresh(); };
  saveTimer.Tick+=(_,_)=>{saveTimer.Stop(); Settings.Save();};
  UpdateVolume();
 }
 bool browsingFiles;
 public bool BrowsingFiles
 {
  get => browsingFiles;
  private set => Set(ref browsingFiles, value);
 }

 public async Task Initialize(bool restorePlayback = true)
 {
  foreach(var p in Settings.Roots.ToArray()) await AddRoot(p,false);
  await RestoreExpandedFolders();
  if(Settings.LastFolder is { } last)await OpenFolder(last);
  else ShowRootAlbums();
  if (restorePlayback) await RestorePlayback();
 }
 async Task RestoreExpandedFolders()
 {
  if(Settings.ExpandedFolders==null)return;
  var expanded=Settings.ExpandedFolders.ToHashSet(StringComparer.OrdinalIgnoreCase);
  var pending=new Stack<FolderNode>(Roots);
  while(pending.TryPop(out var node)){
   if(disposed)return;node.IsExpanded=expanded.Contains(node.Path);
   if(!node.IsExpanded)continue;
   await Library.LoadChildren(node);
   foreach(var child in node.Children)pending.Push(child);
  }
  FolderLayout.Refresh();
 }
 internal async Task RestorePlayback()
 {
  var saved=Settings.Playback;
  if(saved?.Paths is not {Count:>0} || saved.Navigation==null || queue.Count>0 || disposed)return;
  int version=queueLoadVersion;
  try {
   var restored=await Task.Run(()=>{
    var tracks=new List<Track>();var map=new Dictionary<int,int>();
    for(int i=0;i<saved.Paths.Count;i++){
     var path=saved.Paths[i];if(string.IsNullOrWhiteSpace(path)||!LibraryService.Audio(path)||!File.Exists(path))continue;
     try{var track=Library.Read(path);map[i]=tracks.Count;tracks.Add(track);}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){App.Log(ex);}
    }
    return (tracks,map);
   });
   if(disposed||version!=queueLoadVersion)return;
   if(restored.tracks.Count==0){Status="Poslední přehrávané soubory nejsou dostupné. Uložená pozice zůstala zachována.";return;}
   bool hasCurrent=restored.map.ContainsKey(saved.Navigation.Index);
   // If the saved track disappeared, continue with the next surviving queue entry.
   int fallback=restored.map.Keys.FirstOrDefault(i=>i>=saved.Navigation.Index,restored.map.Keys.First());
   var navigation=new QueueState{Index=hasCurrent?saved.Navigation.Index:fallback,Remaining=saved.Navigation.Remaining,History=saved.Navigation.History};
   foreach(var t in restored.tracks)t.IsFavorite=Favorites.Contains(t.Path);
   ++queueLoadVersion;queue=restored.tracks;sessionPaths=queue.Select(t=>t.Path).ToList();playingFolder=saved.Folder;
   navigator.Restore(queue.Count,Shuffle,navigation,restored.map);MarkFolders();
   double seconds=hasCurrent&&double.IsFinite(saved.PositionSeconds)?Math.Max(0,saved.PositionSeconds):0;
   await PlayAt(navigator.Index,false,seconds);
  }catch(Exception ex){App.Log(ex);Status=$"Obnovení přehrávání se nezdařilo: {ex.Message}";}
 }
 public void SavePlayback()
 {
  if(disposed||loadingAudio||Current==null||!Audio.Loaded||navigator.Index<0||navigator.Index>=queue.Count||!ReferenceEquals(queue[navigator.Index],Current))return;
  // Queue paths only change when a new queue starts. Avoid copying thousands of paths every checkpoint.
  Settings.Playback=new PlaybackSession{Paths=sessionPaths??=queue.Select(t=>t.Path).ToList(),Folder=playingFolder,PositionSeconds=Audio.Position.TotalSeconds,Navigation=navigator.Capture()};
  lastPlaybackSave=DateTime.UtcNow;saveTimer.Stop();Settings.Save();
 }
 public void ShowRootAlbums(){SelectedFolder=null;FolderCover=null;BrowsingFiles=false;++folderVersion;folderCancellation?.Cancel();BrowsingFavorites=false;BrowsingRoots=true;FolderTitle="Knihovna";FolderPath="Hudební složky";Tracks.ReplaceAll([]);Notify(nameof(TrackSummary));Albums.ReplaceAll(Roots.Select(root=>new AlbumCard{Path=root.Path,Count=root.Count}));ReflowAlbums(albumColumns,true);AlbumView=true;}
 async Task LoadAlbums(string path,int version,CancellationToken token)
 {
  var folders=await Task.Run(()=>Directory.GetDirectories(path).Where(p=>(File.GetAttributes(p)&FileAttributes.ReparsePoint)==0).OrderBy(p=>p,StringComparer.CurrentCultureIgnoreCase).ToArray(),token);
  if(version!=folderVersion||disposed)return;
  var cards=folders.Select(folder=>new AlbumCard{Path=folder});
  if(Tracks.Count>0)cards=cards.Prepend(new AlbumCard{Path=path,Count=Tracks.Count});
  Albums.ReplaceAll(cards);
  ReflowAlbums(albumColumns,true);
  if(folders.Length==0&&Tracks.Count>0)AlbumView=false;
  else if(Tracks.Count==0&&folders.Length>0)AlbumView=true;
 }
 public async Task LoadAlbumCover(AlbumCard card)
 {
  var preview=await Library.FolderPreview(card.Path,card.Count);
  if(disposed)return;
  card.Count=preview.Count;
  card.Cover=preview.Cover;
  card.HasNoCover=preview.Cover==null;
 }
 public async Task AddRoot(string path,bool save=true)
 {
  try {
   path=System.IO.Path.GetFullPath(path);
   if(Roots.Any(r=>string.Equals(r.Path,path,StringComparison.OrdinalIgnoreCase)))return;
   var root=LibraryService.Node(path); Roots.Add(root); await Library.LoadChildren(root); root.IsExpanded=save||Settings.ExpandedFolders==null||Settings.ExpandedFolders.Contains(path,StringComparer.OrdinalIgnoreCase);
   if(!Directory.Exists(path))Status=$"Adresář není dostupný: {path}";
   else Watch(path);
   if(save) { Settings.Roots=Roots.Select(r=>r.Path).ToList(); SaveSoon(); }
   if(save && (BrowsingRoots || (Settings.LastFolder==null&&!BrowsingFiles&&!BrowsingFavorites)))ShowRootAlbums();
  } catch(Exception ex) { Status=ex.Message; App.Log(ex); }
 }
 public async Task OpenFolder(string path)
 {
  BrowsingFiles=false;BrowsingFavorites=false;BrowsingRoots=false;
  if(!string.Equals(selectedFolder?.Path,path,StringComparison.OrdinalIgnoreCase)){
   if(selectedFolder!=null)selectedFolder.IsSelected=false;
   selectedFolder=FolderLayout.LoadedNodes().FirstOrDefault(n=>string.Equals(n.Path,path,StringComparison.OrdinalIgnoreCase));
   if(selectedFolder!=null)selectedFolder.IsSelected=true;
   Notify(nameof(SelectedFolder));
  }
  int version=++folderVersion;
  folderCancellation?.Cancel(); folderCancellation?.Dispose(); folderCancellation=new(); var token=folderCancellation.Token;
  FolderTitle=System.IO.Path.GetFileName(path.TrimEnd('\\')); FolderPath=path; Settings.LastFolder=path; FolderCover=null;
  loadedFolder=null;Status="Načítám skladby…";
  try {
   var list=await Library.Tracks(path,false,token); if(token.IsCancellationRequested||disposed)return;
   loadedFolder=path;
   foreach(var t in list){t.IsFavorite=Favorites.Contains(t.Path);t.IsPlaying=Current?.Path==t.Path;}Tracks.ReplaceAll(list);Notify(nameof(TrackSummary));
   if(!Directory.Exists(path))Status="Složka neexistuje nebo není dostupná."; else Status=list.Count==0?"V této složce nejsou hudební soubory.":"Připraveno";
   var cover=await Library.Cover(list.FirstOrDefault(),path); if(version==folderVersion&&!disposed)FolderCover=cover;
   await LoadAlbums(path,version,token);
   SaveSoon();
  } catch(OperationCanceledException) {} catch(Exception ex) { Status=ex.Message; App.Log(ex); }
 }
 public async Task PlayFolder(bool recursive,FolderNode? node=null)
 {
  if(node==null&&(BrowsingFavorites||BrowsingFiles)){var favorites=TrackView.Cast<Track>().ToList();if(favorites.Count>0)StartQueue(favorites,0,"");else Status="Nejdřív označ skladby srdíčkem.";return;}
  int version=++queueLoadVersion;
  if(node==null&&BrowsingRoots){Status="Vyber album nebo otevři složku.";return;}
  var path=node?.Path??Settings.LastFolder; if(path==null)return;
  if(!recursive && node==null && Tracks.Count>0 && string.Equals(loadedFolder,path,StringComparison.OrdinalIgnoreCase)){
   StartQueue(TrackView.Cast<Track>().ToList(),0,path);return;
  }
  Status=recursive?"Načítám hudbu ze všech podsložek…":"Načítám složku…";
  try { var list=await Library.Tracks(path,recursive,CancellationToken.None); if(disposed||version!=queueLoadVersion)return; if(list.Count==0) {Status="Žádná hudba k přehrání.";return;} StartQueue(list,0,path); }
  catch(Exception ex) {Status=ex.Message;App.Log(ex);}
 }
 public void ToggleFavorite(Track? track)
 {
  if(track==null)return;
  try {
   bool liked=!Favorites.Contains(track.Path);Favorites.Set(track.Path,liked);
   foreach(var item in Tracks.Concat(queue).Append(track).Append(Current).OfType<Track>())
    if(string.Equals(item.Path,track.Path,StringComparison.OrdinalIgnoreCase))item.IsFavorite=liked;
   Notify(nameof(CurrentFavoriteLabel));Notify(nameof(FavoritesLabel));Notify(nameof(FavoriteCount));
   if(BrowsingFavorites&&!liked){if(!Tracks.Remove(track) && Tracks.FirstOrDefault(t=>string.Equals(t.Path,track.Path,StringComparison.OrdinalIgnoreCase)) is {} match) Tracks.Remove(match);Notify(nameof(TrackSummary));}
   Status=liked?"Přidáno do oblíbených":"Odebráno z oblíbených";
  }catch(Exception ex){App.Log(ex);Status=$"Oblíbené se nepodařilo uložit: {ex.Message}";}
 }
 public async Task<List<Track>> FavoriteTracks(CancellationToken token=default)
 {
  var paths=Favorites.Paths;
  return await Task.Run(()=>{
   var result=new List<Track>();
   foreach(var path in paths){token.ThrowIfCancellationRequested();if(!File.Exists(path))continue;try{result.Add(Library.Read(path));}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){App.Log(ex);}}
   return result.OrderBy(t=>t.Artist,StringComparer.CurrentCultureIgnoreCase).ThenBy(t=>t.Title,StringComparer.CurrentCultureIgnoreCase).ToList();
  },token);
 }
 public async Task ShowFavorites()
 {
  if(Favorites.LoadError!=null){Status=Favorites.LoadError;return;}
  int version=++folderVersion;folderCancellation?.Cancel();folderCancellation?.Dispose();folderCancellation=new();var token=folderCancellation.Token;
  if(selectedFolder!=null)selectedFolder.IsSelected=false;selectedFolder=null;Notify(nameof(SelectedFolder));
  BrowsingFiles=false;BrowsingFavorites=true;BrowsingRoots=false;AlbumView=false;Albums.Clear();AlbumRows.Clear();Tracks.ReplaceAll([]);Notify(nameof(TrackSummary));
  FolderTitle="Oblíbené skladby";FolderPath="Skladby označené srdíčkem ze všech složek";FolderCover=null;Status="Načítám oblíbené…";
  try{
   var list=await FavoriteTracks(token);if(disposed||version!=folderVersion)return;
   foreach(var t in list){t.IsFavorite=Favorites.Contains(t.Path);t.IsPlaying=string.Equals(Current?.Path,t.Path,StringComparison.OrdinalIgnoreCase);}
   Tracks.ReplaceAll(list.Where(t=>t.IsFavorite));Notify(nameof(TrackSummary));
   Status=$"{Tracks.Count} dostupných oblíbených skladeb. Nedostupné soubory zůstanou uložené.";
  }catch(OperationCanceledException){}catch(Exception ex){App.Log(ex);Status=ex.Message;}
 }
 public async Task<int> ExportFavorites(string path)
 {
  var tracks=await FavoriteTracks();if(tracks.Count==0)return 0;
  await Task.Run(()=>FavoritesService.Export(path,tracks));return tracks.Count;
 }
 public async Task<bool> OpenAudioFiles(IEnumerable<string> paths)
 {
  int request = ++queueLoadVersion;
  var tracks = await Task.Run(() =>
  {
   var result = new List<Track>();
   var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach (string path in paths)
   {
    try
    {
     if (!File.Exists(path) || !LibraryService.Audio(path)) continue;
     var fullPath = Path.GetFullPath(path);
     if (seen.Add(fullPath)) result.Add(Library.Read(fullPath));
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
    {
     App.Log(ex);
    }
   }
   return result;
  });
  if (disposed || request != queueLoadVersion) return false;
  if (tracks.Count == 0)
  {
   Status = "Vybrané hudební soubory nejsou dostupné nebo mají nepodporovaný formát.";
   return false;
  }
  ++folderVersion;
  folderCancellation?.Cancel();
  SelectedFolder = null;
  BrowsingFiles = true;
  BrowsingFavorites = false;
  BrowsingRoots = false;
  AlbumView = false;
  Albums.Clear();
  AlbumRows.Clear();
  FolderCover = null;
  FolderTitle = tracks.Count == 1 ? tracks[0].Title : "Otevřené skladby";
  FolderPath = tracks.Count == 1 ? tracks[0].Path : "Vybrané hudební soubory";
  Tracks.ReplaceAll(tracks);
  TrackView.SortDescriptions.Clear();
  Notify(nameof(TrackSummary));
  SelectedTrack = tracks[0];
  StartQueue(tracks, 0, "");
  int view = folderVersion;
  var cover = await Library.Cover(tracks[0]);
  if (!disposed && view == folderVersion) FolderCover = cover;
  return true;
 }
 public void PlaySelected() { if(SelectedTrack==null)return; var list=TrackView.Cast<Track>().ToList(); StartQueue(list,list.IndexOf(SelectedTrack),FolderPath); }
 public void StartQueue(List<Track> list,int index,string path) {++queueLoadVersion;consecutiveFailures=0;queue=list;foreach(var t in list)t.IsFavorite=Favorites.Contains(t.Path);sessionPaths=null;playingFolder=path;navigator.Reset(list.Count,index,Shuffle); MarkFolders();_=PlayAt(navigator.Index);}
 async Task PlayAt(int index,bool startPlaying=true,double startSeconds=0)
 {
  if(index<0||index>=queue.Count||disposed)return;
  int version=++playVersion; var track=queue[index];
  await audioGate.WaitAsync();
  try {
   if(version!=playVersion||disposed)return;
   loadingAudio=true; Notify(nameof(PlayLabel));
   await Task.Run(()=>Audio.Load(track.Path));
   if(version!=playVersion||disposed)return;
   if(Current!=null)Current.IsPlaying=false; Current=track; track.IsPlaying=true;
   Notify(nameof(TrackDisplay));
   Notify(nameof(SampleRateText));
   Notify(nameof(ChannelText)); Notify(nameof(SourceInfo));Notify(nameof(SourceDetails));
   foreach(var t in Tracks)t.IsPlaying=string.Equals(t.Path,track.Path,StringComparison.OrdinalIgnoreCase);
   Audio.Position=TimeSpan.FromSeconds(Math.Clamp(startSeconds,0,Audio.Duration.TotalSeconds));Position=Audio.Position.TotalSeconds;Duration=Audio.Duration.TotalSeconds;
   if(startPlaying)Audio.Play();Status=startPlaying?"Přehrávání":"Obnoveno — stiskni Play pro pokračování"; CurrentChanged?.Invoke();
   CurrentCover=null;_=UpdateCurrentCover(track,version);
  } catch(Exception ex) {
   if(version!=playVersion||disposed)return;
   App.Log(ex); Status=$"Nelze přehrát {track.Title}: {ex.Message}";
   // Bound recovery to one queue traversal, including Repeat All / One.
   if(++consecutiveFailures<queue.Count) { var next=navigator.Next(RepeatMode.Off,true); if(next>=0) _=PlayAt(next,startPlaying); }
  } finally { loadingAudio=false; audioGate.Release();Notify(nameof(PlayLabel));if(version==playVersion)SavePlayback(); }
 }
 int consecutiveFailures;
 async Task UpdateCurrentCover(Track t,int version) {var c=await Library.Cover(t);if(version==playVersion&&!disposed)CurrentCover=c;}
 public event Action? CurrentChanged;
 public event Action? PlaybackChanged;
 public event Action? FolderThumbnailsChanged;
 void OnEnded(Exception? ex) {int version=playVersion;Application.Current.Dispatcher.BeginInvoke(async()=> {if(disposed||loadingAudio||version!=playVersion)return;if(ex!=null){App.Log(ex);Status=$"Přehrávání se zastavilo: {ex.Message}";PlaybackChanged?.Invoke();Notify(nameof(PlayLabel));return;} await Advance(false);});}
 public async Task Advance(bool manual) { consecutiveFailures=0; var next=navigator.Next(Settings.Repeat,manual); if(next>=0)await PlayAt(next);else { Status="Konec složky";PlaybackChanged?.Invoke();Notify(nameof(PlayLabel)); } }
 public void Previous() { if(loadingAudio)return; if(Audio.Position.TotalSeconds>3)Seek(0);else {var i=navigator.Previous();if(i>=0){consecutiveFailures=0;_=PlayAt(i);}} }
 public void Toggle()
 {
  if(loadingAudio)return;
  if(!Audio.Loaded) {if(SelectedTrack!=null&&!AlbumView)PlaySelected();else _=PlayFolder(false);return;}
  if(Audio.Playing){Audio.Pause();Position=Audio.Position.TotalSeconds;Status="Pozastaveno";}else {if(Audio.Position>=Audio.Duration)Audio.Position=TimeSpan.Zero;Audio.Play();Status="Přehrávání";} Notify(nameof(PlayLabel));PlaybackChanged?.Invoke();SavePlayback();
 }
 public void Seek(double seconds) { if(loadingAudio)return; try { Audio.Position=TimeSpan.FromSeconds(seconds);Position=Audio.Position.TotalSeconds;SavePlayback(); }catch(Exception ex){Status=ex.Message;} }
 void UpdateVolume() { if(!disposed)Audio.Volume=Muted?0:(float)Settings.Volume; }
 public void Sort(string property) { var direction=TrackView.SortDescriptions.FirstOrDefault().PropertyName==property&&TrackView.SortDescriptions.FirstOrDefault().Direction==ListSortDirection.Ascending?ListSortDirection.Descending:ListSortDirection.Ascending;using(TrackView.DeferRefresh()){TrackView.SortDescriptions.Clear();TrackView.SortDescriptions.Add(new(property,direction));} }
 void Watch(string path)
 {
  try {var w=new FileSystemWatcher(path) { IncludeSubdirectories=true,NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName|NotifyFilters.LastWrite|NotifyFilters.Size };
   FileSystemEventHandler changed=(_,e)=>{if(!IsWithin(e.FullPath,Settings.DirectoryPath))ScheduleRefresh();}; w.Created+=changed;w.Deleted+=changed;w.Changed+=changed;w.Renamed+=(_,e)=>{if(!IsWithin(e.FullPath,Settings.DirectoryPath))ScheduleRefresh();};w.Error+=(_,_)=>ScheduleRefresh();w.EnableRaisingEvents=true;watchers.Add(w);
  }catch(Exception ex){Status=$"Automatické obnovení není dostupné: {ex.Message}";App.Log(ex);}
 }
 void ScheduleRefresh() { if(disposed)return;Application.Current.Dispatcher.BeginInvoke(()=>{if(disposed)return;refreshTimer.Stop();refreshTimer.Start();}); }
 public async Task Refresh()
 {
  if(refreshPending||disposed)return;refreshPending=true;
  try {int refreshVersion=folderVersion;bool rootsView=BrowsingRoots,favoritesView=BrowsingFavorites;Library.InvalidateCovers();await FolderLayout.LoadBatch(async ()=>{foreach(var root in Roots.ToArray())await RefreshNode(root);});if(refreshVersion!=folderVersion)return;if(favoritesView)await ShowFavorites();else if(rootsView)ShowRootAlbums();else if(!BrowsingFiles&&Settings.LastFolder is {} last)await OpenFolder(last);MarkFolders();FolderThumbnailsChanged?.Invoke();}
  finally{refreshPending=false;}
 }
 async Task RefreshNode(FolderNode node)
 {
  node.Cover=null;node.CoverChecked=false;
  if(!node.Loaded)return;
  var previous=node.Children.ToDictionary(n=>n.Path,StringComparer.OrdinalIgnoreCase);node.Loaded=false;await Library.LoadChildren(node);
  for(int i=0;i<node.Children.Count;i++)if(previous.TryGetValue(node.Children[i].Path,out var old)){old.Cover=null;old.CoverChecked=false;old.Count=null;node.Children[i]=old;if(old.IsExpanded)await RefreshNode(old);}
 }
 void RemoveRoot()
 {
  var selected=SelectedFolder;if(selected==null)return;
  var root=Roots.FirstOrDefault(r=>IsWithin(selected.Path,r.Path));if(root==null)return;
  Roots.Remove(root);foreach(var w in watchers.Where(w=>w.Path==root.Path).ToArray()){w.Dispose();watchers.Remove(w);} Settings.Roots=Roots.Select(r=>r.Path).ToList();Settings.LastFolder=null;ShowRootAlbums();SaveSoon();
 }
 static bool IsWithin(string path,string root)=>path.Equals(root,StringComparison.OrdinalIgnoreCase)||path.StartsWith(root.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
 void MarkFolders() {foreach(var n in Roots)Mark(n);}
 void Mark(FolderNode n) {n.Active=playingFolder!=null&&n.Path.Equals(playingFolder,StringComparison.OrdinalIgnoreCase);foreach(var child in n.Children)Mark(child);}
 public async Task SearchAllFolders(CancellationToken token)
 {
  await FolderLayout.LoadBatch(async ()=>{
   foreach(var n in Roots.ToArray())await ExpandForSearch(n,token);
   token.ThrowIfCancellationRequested();
  });
 }
 async Task ExpandForSearch(FolderNode n,CancellationToken token) {token.ThrowIfCancellationRequested();await Library.LoadChildren(n);foreach(var c in n.Children.ToArray())if(c.Path!="…")await ExpandForSearch(c,token);}
 void SaveSoon(){if(disposed)return;saveTimer.Stop();saveTimer.Start();}
 public void Dispose()
 {
  if(disposed)return;
  SavePlayback();
  Settings.ExpandedFolders=FolderLayout.LoadedNodes().Where(n=>n.IsExpanded).Select(n=>n.Path).ToList();FolderLayout.Dispose();
  disposed=true;++playVersion;timer.Stop();refreshTimer.Stop();saveTimer.Stop();folderCancellation?.Cancel();foreach(var w in watchers)w.Dispose();Audio.Ended-=OnEnded;
  // Dispose after an in-progress decoder open without blocking its UI continuation.
  _=DisposeAudio();Settings.Save();
 }
 async Task DisposeAudio() {await audioGate.WaitAsync().ConfigureAwait(false);try{Audio.Dispose();}finally{audioGate.Release();}}
}
