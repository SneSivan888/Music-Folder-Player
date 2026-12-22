using NAudio.Wave;
using NAudio.Vorbis;
using NAudio.CoreAudioApi;
using NAudio.Wave.SampleProviders;
namespace MusicFolderPlayer;
public sealed class AudioEngine : IDisposable
{
 WaveStream? reader;
 WasapiOut? output;
 VolumeSampleProvider? gain;
 public Equalizer Equalizer { get; } = new();
 float volume=0.7f;
 SpectrumTap? tap;
 public void ReadFrame(Span<float> spectrum, Span<float> wave) => tap?.ReadFrame(spectrum, wave);
 int visualizers;
 public void SetVisualizationActive(bool active)
 {
  visualizers += active ? 1 : -1;
  if(tap != null) tap.Enabled = visualizers > 0;
 }
 public event Action<Exception?>? Ended;
 public bool Playing => output?.PlaybackState==PlaybackState.Playing;
 public bool Loaded => reader!=null;
 public TimeSpan Position { get => reader?.CurrentTime ?? TimeSpan.Zero; set { if(reader!=null) reader.CurrentTime=value<TimeSpan.Zero?TimeSpan.Zero:value>reader.TotalTime?reader.TotalTime:value; } }
 public TimeSpan Duration => reader?.TotalTime ?? TimeSpan.Zero;
 public float Volume { get=>volume; set { volume=Math.Clamp(value,0,1); if(gain!=null)gain.Volume=volume; } }
 public static WaveStream Open(string path) => System.IO.Path.GetExtension(path).ToLowerInvariant() switch {
  ".ogg" => new VorbisWaveReader(path), ".wav" => new WaveFileReader(path), ".mp3" => new Mp3FileReader(path), _ => new MediaFoundationReader(path)
 };
 public void Load(string path)
 {
  DisposeTrack();
  try {
   reader=Open(path);
   gain=new VolumeSampleProvider(reader.ToSampleProvider()){Volume=volume};
   tap=new SpectrumTap(Equalizer.Process(gain)) { Enabled=visualizers>0 };
   output=new WasapiOut(AudioClientShareMode.Shared,true,120);
   output.Init(tap.ToWaveProvider());
   output.PlaybackStopped+=Stopped;
  }
  catch { DisposeTrack(); throw; }
 }
 void Stopped(object? sender,StoppedEventArgs e) { if(ReferenceEquals(sender,output)) Ended?.Invoke(e.Exception); }
 public void Play()=>output?.Play();
 public void Pause()=>output?.Pause();
 void DisposeTrack()
 {
  // Detach first: a failing native device close must not poison every later load.
  var previous=output;var stream=reader;output=null;reader=null;tap=null;gain=null;
  try{if(previous!=null){previous.PlaybackStopped-=Stopped;try{previous.Stop();}finally{previous.Dispose();}}}
  finally{stream?.Dispose();}
 }
 public void Dispose()=>DisposeTrack();
}
