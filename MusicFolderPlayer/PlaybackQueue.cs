namespace MusicFolderPlayer;
public sealed class PlaybackSession
{
 public List<string> Paths { get; set; } = [];
 public string? Folder { get; set; }
 public double PositionSeconds { get; set; }
 public QueueState Navigation { get; set; } = new();
}
public sealed class QueueState
{
 public int Index { get; set; }
 public List<int> Remaining { get; set; } = [];
 // Oldest first, so restoring the stack preserves Previous.
 public List<int> History { get; set; } = [];
}
public sealed class PlaybackQueue
{
 readonly List<int> bag=[];
 readonly Stack<int> history=[];
 public int Count { get; private set; }
 public int Index { get; private set; } = -1;
 public bool Shuffle { get; private set; }
 public void Reset(int count,int index,bool shuffle) { Count=count; Index=count==0?-1:Math.Clamp(index,0,count-1); Shuffle=shuffle; history.Clear(); Refill(); }
 void Refill() { bag.Clear(); if(!Shuffle)return; for(int i=0;i<Count;i++) if(i!=Index) bag.Add(i); Random.Shared.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(bag)); }
 public void SetShuffle(bool value) { Shuffle=value; history.Clear(); Refill(); }
 public QueueState Capture() => new() { Index=Index, Remaining=[..bag], History=history.Reverse().ToList() };
 public void Restore(int count,bool shuffle,QueueState state,IReadOnlyDictionary<int,int> surviving)
 {
  Reset(count,surviving.GetValueOrDefault(state.Index,0),shuffle);
  bag.Clear();history.Clear();
  var seen=new HashSet<int>();
  if(shuffle)foreach(var old in state.Remaining ?? [])if(surviving.TryGetValue(old,out var index)&&index!=Index&&seen.Add(index))bag.Add(index);
  foreach(var old in state.History ?? [])if(surviving.TryGetValue(old,out var index))history.Push(index);
 }
 public int Next(RepeatMode repeat,bool manual=false)
 {
  if(Count==0)return -1;
  if(!manual && repeat==RepeatMode.One)return Index;
  int next;
  if(Shuffle) {
   if(bag.Count==0) { if(repeat!=RepeatMode.All)return -1; Refill(); if(bag.Count==0)return Index; }
   next=bag[^1]; bag.RemoveAt(bag.Count-1);
  } else { next=Index+1; if(next>=Count) { if(repeat!=RepeatMode.All)return -1; next=0; } }
  history.Push(Index); Index=next; return Index;
 }
 public int Previous()
 {
  if(Count==0)return -1;
  if(history.TryPop(out var prior)) { if(Shuffle) { bag.Remove(prior); bag.Add(Index); } Index=prior; }
  else if(!Shuffle) Index=Math.Max(0,Index-1);
  return Index;
 }
}
