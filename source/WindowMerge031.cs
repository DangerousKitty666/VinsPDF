using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace VinsPDF {
internal sealed class TabTransfer031 {internal TabWindow Source;internal MainForm Document;}
internal sealed partial class TabWindow {
 internal string WindowLabel {get{string title=active==null?"Home":active.Text;return title.Length>80?title.Substring(0,77)+"…":title;}}
 internal void InstallWindowCommands031(ContextMenuStrip menu){
  menu.Items.Insert(0,new ToolStripMenuItem("New blank document…",null,delegate{NewBlank();}){ShortcutKeys=Keys.Control|Keys.N});
  var merge=new ToolStripMenuItem("Merge all windows here",null,delegate{if(WindowSession.Current!=null)WindowSession.Current.MergeInto(this);});menu.Items.Add(new ToolStripSeparator());menu.Items.Add(merge);
  menu.Opening+=delegate{merge.Enabled=WindowSession.Current!=null&&WindowSession.Current.WindowCount>1;};
  RegisterTabDrop031(tabs);RegisterTabDrop031(this);
 }
 internal void InstallTabTransfer031(Button button,MainForm document,ContextMenuStrip menu){
  var move=new ToolStripMenuItem("Move to window");menu.Items.Insert(1,move);
  move.DropDownOpening+=delegate{move.DropDownItems.Clear();if(WindowSession.Current==null)return;foreach(var window in WindowSession.Current.Windows.Where(w=>w!=this&&!w.IsDisposed)){TabWindow target=window;move.DropDownItems.Add(window.WindowLabel,null,delegate{MoveDocument031(document,target,true);});}if(move.DropDownItems.Count==0)move.DropDownItems.Add(new ToolStripMenuItem("No other windows open"){Enabled=false});};
  RegisterTabDrop031(button);Point press=Point.Empty;bool down=false;
  button.MouseDown+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left){press=e.Location;down=true;}};
  button.MouseUp+=delegate{down=false;};
  button.MouseMove+=delegate(object sender,MouseEventArgs e){if(!down||e.Button!=MouseButtons.Left||Math.Abs(e.X-press.X)+Math.Abs(e.Y-press.Y)<12)return;down=false;if(!buttons.ContainsKey(document))return;
   var transfer=new TabTransfer031{Source=this,Document=document};bool cancelled=false;QueryContinueDragEventHandler cancel=delegate(object s,QueryContinueDragEventArgs a){if(a.EscapePressed)cancelled=true;};button.QueryContinueDrag+=cancel;
   DragDropEffects effect;try{effect=button.DoDragDrop(transfer,DragDropEffects.Move);}finally{button.QueryContinueDrag-=cancel;}
   if(!cancelled&&effect==DragDropEffects.None&&!IsDisposed&&buttons.ContainsKey(document)&&!RectangleToScreen(ClientRectangle).Contains(Cursor.Position)){Activate(document);Detach();}
  };
 }
 void RegisterTabDrop031(Control target){target.AllowDrop=true;target.DragEnter+=TabDragEnter031;target.DragOver+=TabDragEnter031;target.DragDrop+=delegate(object sender,DragEventArgs e){var transfer=e.Data.GetData(typeof(TabTransfer031)) as TabTransfer031;if(transfer==null)return;if(transfer.Source==this){Activate(transfer.Document);e.Effect=DragDropEffects.Move;return;}if(transfer.Source.MoveDocument031(transfer.Document,this,true))e.Effect=DragDropEffects.Move;};}
 void TabDragEnter031(object sender,DragEventArgs e){var transfer=e.Data.GetData(typeof(TabTransfer031)) as TabTransfer031;e.Effect=transfer!=null&&!transfer.Source.IsDisposed&&transfer.Source.buttons.ContainsKey(transfer.Document)?DragDropEffects.Move:DragDropEffects.None;}
 internal bool MoveDocument031(MainForm document,TabWindow target,bool closeEmpty){
  if(target==this||target==null||target.IsDisposed||IsDisposed||!buttons.ContainsKey(document))return false;
  var homes=target.Documents.Where(d=>d.DocumentPath==null&&!d.Unsaved).ToArray();
  Remove(document);target.Attach(document);foreach(var home in homes){target.Remove(home);home.CloseApproved();}target.Activate(document);target.BringToFront();
  if(buttons.Count==0){active=null;if(closeEmpty)Close();else Open(null);}else Activate(buttons.Keys.Last());return true;
 }
}
}
