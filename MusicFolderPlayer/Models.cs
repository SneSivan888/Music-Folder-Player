using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Media;
namespace MusicFolderPlayer;
public class Observable : INotifyPropertyChanged
{
 public event PropertyChangedEventHandler? PropertyChanged;
 protected void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
 protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null) { if (EqualityComparer<T>.Default.Equals(field,value)) return false; field=value; Notify(name); return true; }
}
public sealed class Command(Action<object?> action) : ICommand
{
 public bool CanExecute(object? p) => true;
 public void Execute(object? p) => action(p);
 public event EventHandler? CanExecuteChanged { add {} remove {} }
}
public sealed class Track : Observable
{
 public required string Path { get; init; }
 public required string Title { get; init; }
 public string Artist { get; init; } = "Neznámý interpret";
 public string Album { get; init; } = "";
 public uint Year { get; init; }
 public uint Number { get; init; }
 public int Bitrate { get; init; }
 public int SampleRate { get; init; }
 public int Channels { get; init; }
 public string Format => System.IO.Path.GetExtension(Path).TrimStart('.').ToUpperInvariant();
 public TimeSpan Duration { get; init; }
 public string Details => string.Join(" · ",new[]{Album,Year>0?Year.ToString():""}.Where(s=>!string.IsNullOrWhiteSpace(s)));
 public string FullTitle => Details.Length == 0 ? Title : $"{Title}  ·  {Details}";
 public static string CountLabel(int count) => count switch
 {
  1 => "1 skladba",
  >= 2 and <= 4 => $"{count} skladby",
  _ => $"{count} skladeb"
 };
 public string NumberLabel => Number==0 ? "–" : Number.ToString();
 public string Length => Duration.TotalHours >= 1 ? Duration.ToString(@"h\:mm\:ss") : Duration.ToString(@"m\:ss");
 bool favorite;
 public bool IsFavorite { get=>favorite; set { if(Set(ref favorite,value))Notify(nameof(FavoriteLabel)); } }
 public string FavoriteLabel => IsFavorite ? "♥" : "♡";
 bool playing;
 public bool IsPlaying { get => playing; set => Set(ref playing,value); }
}
public sealed class FolderNode : Observable
{
 public FolderNode(){Children.CollectionChanged+=(_,_)=>Notify(nameof(HasChildren));}
 public required string Path { get; init; }
 public string Name => System.IO.Path.GetFileName(Path.TrimEnd('\\')) is {Length: > 0} n ? n : Path;
 public BulkCollection<FolderNode> Children { get; } = [];
 bool loaded;
 public bool Loaded { get=>loaded;set{Set(ref loaded,value);Notify(nameof(HasChildren));} }
 public bool HasChildren=>!Loaded||Children.Count>0;
 public bool Loading { get; set; }
 ImageSource? cover;
 public ImageSource? Cover {get=>cover;set=>Set(ref cover,value);}
 public bool CoverChecked {get;set;}
 bool expanded, active, selected;
 public bool IsSelected { get=>selected;set=>Set(ref selected,value); }
 int? count;
 public bool IsExpanded { get => expanded; set => Set(ref expanded,value); }
 public bool Active { get => active; set => Set(ref active,value); }
 public int? Count { get => count; set { Set(ref count,value); Notify(nameof(Caption));Notify(nameof(TrackCountLabel)); } }
 public string TrackCountLabel=>Count.HasValue?Track.CountLabel(Count.Value):"Hudební složka";
 public string Caption => Count.HasValue ? $"{Name}  ·  {Count}" : Name;
}
public enum RepeatMode { Off, All, One }
public sealed class AlbumCard : Observable
{
 public required string Path {get;init;}
 public string Name=>System.IO.Path.GetFileName(Path.TrimEnd('\\')) is {Length:>0} name?name:Path;
 int? count;
 public int? Count {get=>count;set{Set(ref count,value);Notify(nameof(Caption));}}
 public bool HasNoCover {get;set;}
 public string Caption=>Count.HasValue?Track.CountLabel(Count.Value):"Složka";
 ImageSource? cover;
 public ImageSource? Cover {get=>cover;set=>Set(ref cover,value);}
}
public sealed record AlbumRow(IReadOnlyList<AlbumCard> Cards);
public sealed class TrackCollection : BulkCollection<Track> { }

public class BulkCollection<T> : ObservableCollection<T>
{
 public void ReplaceAll(IEnumerable<T> tracks)
 {
  Items.Clear();foreach(var t in tracks)Items.Add(t);
  OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
  OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
  OnCollectionChanged(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
 }
}
