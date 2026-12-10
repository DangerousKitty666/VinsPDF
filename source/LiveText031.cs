using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
namespace VinsPDF {
internal sealed partial class PdfEngine {
 string liveTextKey;int liveTextVersion,liveTextId;Change liveTextChange;
 // Revisions of one editing session occupy one undo step. Failed revisions
 // restore the last good revision, rather than leaving a half-replaced block.
 internal int UpdateLiveText031(string key,int version,int page,int[] ids,List<TextRun> runs,TextStyle style,PointF position,float angle){
  if(key==liveTextKey&&version==liveTextVersion)return liveTextId;
  Change previous=key==liveTextKey&&undo.Count>0&&ReferenceEquals(undo.Peek(),liveTextChange)?undo.Pop():null;
  if(previous!=null)previous.Undo();int depth=undo.Count;
  try{
   int id=-1;
   if(runs.Any(r=>!string.IsNullOrWhiteSpace(r.Text)))id=PutRichTextBlock(page,ids,runs,style,position,angle);
   else if(ids.Length>0)DeleteObjects(page,ids);
   liveTextKey=key;liveTextVersion=version;liveTextId=id;liveTextChange=undo.Count>depth?undo.Peek():null;RenderCache.Clear(this);return id;
  }catch{while(undo.Count>depth)undo.Pop().Undo();if(previous!=null){previous.Redo();undo.Push(previous);}RenderCache.Clear(this);throw;}
 }
 internal bool HasLiveTextChange031(string key){return liveTextKey==key&&liveTextChange!=null;}
 internal void EndLiveText031(string key){if(liveTextKey==key){liveTextKey=null;liveTextChange=null;liveTextVersion=0;}}
}
internal sealed partial class MainForm {
 readonly System.Windows.Forms.Timer inlineDebounce=new System.Windows.Forms.Timer{Interval=350};
 string inlineSession;int inlineVersion,inlineAppliedVersion;bool inlineWritePending,inlineFinalising,inlineUndoPushed;
 UndoView inlineBefore,inlineRecordedView;
 sealed class InlineSnapshot031 {
  public string Key;public int Version,Page;public int[] Ids;public List<TextRun> Runs;public TextStyle Style;public PointF Position;public float Angle;
 }
 void StartInlineLive031(){
  inlineSession=Guid.NewGuid().ToString("N");inlineVersion=inlineAppliedVersion=0;inlineWritePending=inlineFinalising=inlineUndoPushed=false;
  inlineRecordedView=null;inlineBefore=canvas.CaptureView(pageIndex,editorState);inlineDebounce.Stop();inlineDebounce.Tick-=InlineDebounce031;inlineDebounce.Tick+=InlineDebounce031;
 }
 void InlineDebounce031(object sender,EventArgs e){inlineDebounce.Stop();QueueInline031();}
 void InlineChanged031(){
  if(inlineLoading||inlineText==null||inlineFinalising)return;
  inlineVersion++;dirty=true;UpdateDocumentTitle();inlineDebounce.Stop();inlineDebounce.Start();
  status.Text="Editing text · Changes apply automatically · Ctrl+S saves the PDF";
 }
 InlineSnapshot031 SnapshotInline031(){var style=textStyle.Copy();style.Wrap=inlineResized||inlineText.WordWrap;style.BlockKey=inlineObject==null?"VinsPDF.Block."+inlineSession:inlineObject.BlockKey??"VinsPDF.Block."+inlineSession;
  return new InlineSnapshot031{Key=inlineSession,Version=inlineVersion,Page=pageIndex,Ids=inlineObject==null?new int[0]:inlineObject.Ids,Runs=CaptureInlineRuns(),Style=style,Position=inlinePosition,Angle=inlineObject==null?0:inlineObject.Angle};
 }
 static int WriteInline031(PdfEngine e,InlineSnapshot031 s){return e.UpdateLiveText031(s.Key,s.Version,s.Page,s.Ids,s.Runs,s.Style,s.Position,s.Angle);}
 void RecordInlineUndo031(bool changed){
  if(!changed){if(inlineUndoPushed&&inlineRecordedView!=null&&undoViews.Remove(inlineRecordedView)){inlineBefore=inlineRecordedView;inlineRecordedView=null;inlineUndoPushed=false;}return;}
  if(inlineUndoPushed)return;inlineUndoPushed=true;if(inlineBefore!=null){inlineRecordedView=inlineBefore;PushUndoView(inlineBefore);inlineBefore=null;}
 }
 void QueueInline031(){
  if(inlineText==null||inlineFinalising||inlineWritePending||inlineVersion==inlineAppliedVersion)return;
  var snapshot=SnapshotInline031();int token=generation;inlineWritePending=true;
  worker.Command(delegate(PdfEngine e){try{WriteInline031(e,snapshot);var history=e.HistoryState();bool changed=e.HasLiveTextChange031(snapshot.Key);Post(delegate{
   if(token!=generation||inlineSession!=snapshot.Key||inlineFinalising)return;inlineWritePending=false;inlineAppliedVersion=snapshot.Version;RecordInlineUndo031(changed);editorState.CanUndo=history.CanUndo;editorState.CanRedo=history.CanRedo;
   status.Text="Text changes applied · Click outside to finish · Ctrl+S saves the PDF";
   if(inlineVersion!=inlineAppliedVersion){inlineDebounce.Stop();inlineDebounce.Start();}
  },null);}catch(Exception ex){string message=ex.Message;Post(delegate{if(token!=generation||inlineSession!=snapshot.Key||inlineFinalising)return;inlineWritePending=false;status.Text="Text has not applied: "+message+" · Your typing is still here";},null);}});
 }
 bool FlushInline031(){
  if(inlineText==null)return true;if(inlineFinalising)return false;
  inlineDebounce.Stop();if(inlineVersion==0&&!inlineWritePending){CancelInline();return true;}
  var snapshot=SnapshotInline031();inlineFinalising=true;editBusy=true;UpdateEditorTools();
  string error=null;EditState result=null;int selected=-1;bool changed=false;SaveProgressDialog progress=null;
  using(var done=new ManualResetEventSlim(false)){
   worker.Command(delegate(PdfEngine e){try{selected=WriteInline031(e,snapshot);changed=e.HasLiveTextChange031(snapshot.Key);result=e.GetObjects(snapshot.Page);e.EndLiveText031(snapshot.Key);}catch(Exception ex){error=ex.Message;}finally{done.Set();Post(delegate{if(progress!=null&&!progress.IsDisposed){progress.Done=true;progress.Close();}},null);}});
   if(!done.Wait(80)){using(progress=new SaveProgressDialog("Finishing text","Applying your text changes…")){progress.Shown+=delegate{if(done.IsSet){progress.Done=true;progress.Close();}};progress.ShowDialog(TopLevelControl as Form??this);}}
  }
  editBusy=false;inlineFinalising=false;inlineWritePending=false;
  if(error!=null){UpdateEditorTools();DarkMessage.Show(TopLevelControl as Form??this,error+"\n\nYour text is still in the editor. Correct it or copy it before closing.","Text could not be applied");inlineText.Focus();return false;}
  RecordInlineUndo031(changed);CancelInline();editorState=result;ClearImages();InvalidateEditedPage(snapshot.Page);canvas.SetObjects(result,selected);RefreshLayers();UpdateEditorTools();InvalidateTextIndex();RequestRender();return true;
 }
 void StopInlineLive031(){inlineDebounce.Stop();inlineSession=null;inlineWritePending=false;inlineFinalising=false;if(inlineBefore!=null){inlineBefore.Dispose();inlineBefore=null;}}
}
}
