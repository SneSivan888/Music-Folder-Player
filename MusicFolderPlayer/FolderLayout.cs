using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;

namespace MusicFolderPlayer;

public sealed record FolderRow(IReadOnlyList<FolderNode> Nodes,int Depth,double Offset,int Columns)
{
 public Thickness Indent => new(Offset,0,0,0);
}

// Virtualize complete rows, while keeping sibling folders in a responsive grid.
// Expanded folders start their children on the next row so ancestry stays clear.
public sealed class FolderLayout : IDisposable
{
 public const double TileWidth=184;
 readonly ObservableCollection<FolderNode> roots;
 readonly Func<string> search;
 readonly HashSet<FolderNode> observed=[];
 bool queued,disposed,treeDirty=true;
 int loadingBatches;
 public async Task LoadBatch(Func<Task> load)
 {
  loadingBatches++;
  try{await load();}
  finally{if(--loadingBatches==0 && treeDirty)Refresh();}
 }
 double width=220;
 public BulkCollection<FolderRow> Rows {get;}=[];
 public FolderLayout(ObservableCollection<FolderNode> roots,Func<string> search)
 {
  this.roots=roots;this.search=search;roots.CollectionChanged+=OnChildrenChanged;
 }
 public void Reflow(double availableWidth)
 {
  var next=Math.Max(TileWidth,availableWidth-14);
  // Width only affects the number of columns and the clamped indent.
  var previous=width;
  width=next;
  for(int depth=0;depth<=8;depth++){
   int offset=depth*12;
   if(Math.Min(offset,previous-TileWidth)!=Math.Min(offset,width-TileWidth) ||
      (int)((previous-offset)/TileWidth)!=(int)((width-offset)/TileWidth)){
    Refresh();break;
   }
  }
 }
 public void Refresh()
 {
  if(queued||disposed)return;queued=true;
  Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background,()=>{queued=false;if(!disposed)Rebuild();});
 }
 void OnChildrenChanged(object? sender,NotifyCollectionChangedEventArgs e)
 {
  treeDirty=true;
  if(loadingBatches==0)Refresh();
 }
 void OnNodeChanged(object? sender,PropertyChangedEventArgs e){if(e.PropertyName==nameof(FolderNode.IsExpanded))Refresh();}
 public IEnumerable<FolderNode> LoadedNodes()
 {
  var pending=new Stack<FolderNode>(roots.Reverse());
  while(pending.TryPop(out var node)){
   if(node.Path=="…")continue;yield return node;
   foreach(var child in node.Children.Reverse())pending.Push(child);
  }
 }
 void Rebuild()
 {
  if(treeDirty){
  treeDirty=false;
  var all=LoadedNodes().ToHashSet();
  foreach(var node in observed.Except(all).ToArray()){node.PropertyChanged-=OnNodeChanged;node.Children.CollectionChanged-=OnChildrenChanged;observed.Remove(node);}
  foreach(var node in all.Except(observed).ToArray()){node.PropertyChanged+=OnNodeChanged;node.Children.CollectionChanged+=OnChildrenChanged;observed.Add(node);}
  }
  string query=search().Trim();
  HashSet<FolderNode>? matches=null;
  if(query.Length>0){
   matches=[];
   // Work up the tree once. Searching must not change saved expansion state.
   foreach(var node in LoadedNodes().Reverse())
    if(node.Name.Contains(query,StringComparison.CurrentCultureIgnoreCase)||node.Children.Any(matches.Contains))
     matches.Add(node);
  }
  bool Include(FolderNode node)=>node.Path!="…"&&(matches==null||matches.Contains(node));
  var result=new List<FolderRow>();
  // Iterative traversal also handles deeply nested folder trees.
  var pending=new Stack<(List<FolderNode> Nodes,int Depth,int Start)>();pending.Push((roots.Where(Include).ToList(),0,0));
  while(pending.TryPop(out var group)){
   double indent=Math.Min(Math.Min(group.Depth,8)*12,Math.Max(0,width-TileWidth));
   int columns=Math.Max(1,(int)((width-indent)/TileWidth));
   var row=new List<FolderNode>();
   for(int i=group.Start;i<group.Nodes.Count;i++){
    var node=group.Nodes[i];row.Add(node);
    var children=(node.IsExpanded||matches!=null)?node.Children.Where(Include).ToList():[];
    if(row.Count==columns||children.Count>0){result.Add(new FolderRow(row.ToArray(),group.Depth,indent,columns));row.Clear();}
    if(children.Count>0){
     if(i+1<group.Nodes.Count)pending.Push((group.Nodes,group.Depth,i+1));
     pending.Push((children,group.Depth+1,0));break;
    }
   }
   if(row.Count>0)result.Add(new FolderRow(row.ToArray(),group.Depth,indent,columns));
  }
  // Resizing within the same column count need not recycle the visible tiles.
  if(Rows.Count==result.Count&&Rows.Zip(result).All(pair=>pair.First.Columns==pair.Second.Columns&&pair.First.Depth==pair.Second.Depth&&pair.First.Offset==pair.Second.Offset&&pair.First.Nodes.SequenceEqual(pair.Second.Nodes)))return;
  Rows.ReplaceAll(result);
 }
 public void Dispose()
 {
  disposed=true;roots.CollectionChanged-=OnChildrenChanged;
  foreach(var node in observed){node.PropertyChanged-=OnNodeChanged;node.Children.CollectionChanged-=OnChildrenChanged;}observed.Clear();
 }
}
