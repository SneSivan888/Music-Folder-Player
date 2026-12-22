using System.IO;
using System.Text;
using System.Text.Json;
namespace MusicFolderPlayer;

public sealed class FavoritesService
{
 readonly string file=Path.Combine(Settings.DirectoryPath,"favorites.json");
 HashSet<string> paths=new(StringComparer.OrdinalIgnoreCase);
 public string? LoadError {get;}
 public FavoritesService()
 {
  if(!File.Exists(file))return;
  try{paths=new(JsonSerializer.Deserialize<string[]>(File.ReadAllText(file))??[],StringComparer.OrdinalIgnoreCase);}
  catch(Exception ex){App.Log(ex);LoadError="Nelze načíst uložené oblíbené skladby. Původní soubor nebyl změněn.";}
 }
 public int Count=>paths.Count;
 public string[] Paths=>paths.OrderBy(p=>p,StringComparer.OrdinalIgnoreCase).ToArray();
 public bool Contains(string path)=>paths.Contains(path);
 public void Set(string path,bool liked)
 {
  if(LoadError!=null)throw new IOException(LoadError);
  var updated=new HashSet<string>(paths,StringComparer.OrdinalIgnoreCase);
  if(liked)updated.Add(Path.GetFullPath(path));else updated.Remove(Path.GetFullPath(path));
  Directory.CreateDirectory(Path.GetDirectoryName(file)!);
  File.WriteAllText(file+".tmp",JsonSerializer.Serialize(updated,new JsonSerializerOptions{WriteIndented=true}));
  File.Move(file+".tmp",file,true);paths=updated;
 }
 public static void Export(string file,IEnumerable<Track> tracks)
 {
  static string Line(string text)=>text.Replace('\r',' ').Replace('\n',' ');
  var lines=new List<string>{"#EXTM3U"};
  foreach(var track in tracks){lines.Add($"#EXTINF:{(int)track.Duration.TotalSeconds},{Line(track.Artist)} - {Line(track.Title)}");lines.Add(Path.GetFullPath(track.Path));}
  File.WriteAllLines(file,lines,new UTF8Encoding(false));
 }
}
