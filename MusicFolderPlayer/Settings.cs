using System.IO;
using System.Text.Json;
namespace MusicFolderPlayer;
public sealed class Settings
{
 public static string DirectoryPath => Environment.GetEnvironmentVariable("MUSIC_FOLDER_PLAYER_DATA") is {Length:>0} custom ? custom : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MusicFolderPlayer");
 public List<string> Roots { get; set; } = [];
 public string? LastFolder { get; set; }
 public PlaybackSession? Playback { get; set; }
 public double Volume { get; set; } = 0.7;
 public bool Shuffle { get; set; }
 public RepeatMode Repeat { get; set; }
 public double Width { get; set; } = 1200;
 public double Height { get; set; } = 800;
 public double Left { get; set; } = double.NaN;
 public double Top { get; set; } = double.NaN;
 public bool Maximized { get; set; }
 public double FolderPanelWidth { get; set; }=260;
 public bool LargeFolders { get; set; }
 public bool ShowEqualizer { get; set; }
 public double FolderScrollOffset { get; set; }
 public List<string>? ExpandedFolders { get; set; }
 public bool Violet { get; set; }
 public bool LightTheme { get; set; }
 public bool ClassicPaletteInitialized { get; set; }
 public bool CompactArtwork { get; set; } = true;
 public bool TimeRemaining { get; set; }
 public double Balance { get; set; }
 public bool EqualizerEnabled { get; set; }
 public double Preamp { get; set; }
 public double[] EqualizerGains { get; set; } = new double[10];
 public bool AlbumView { get; set; }=true;
 public int VisualizationMode { get; set; }
 public bool Compact { get; set; }
 public double CompactLeft { get; set; }=double.NaN;
 public double CompactTop { get; set; }=double.NaN;
 static readonly JsonSerializerOptions JsonOptions = new() {
  NumberHandling=System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals
 };
 public static Settings Load() { try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(Path.Combine(DirectoryPath,"settings.json")), JsonOptions) ?? new(); } catch { return new(); } }
 public void Save()
 {
  try { Directory.CreateDirectory(DirectoryPath); var p=Path.Combine(DirectoryPath,"settings.json"); using(var stream=File.Create(p+".tmp"))JsonSerializer.Serialize(stream,this,JsonOptions); File.Move(p+".tmp",p,true); }
  catch (Exception ex) { App.Log(ex); }
 }
}
