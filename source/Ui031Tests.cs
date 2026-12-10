using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
namespace VinsPDF {
internal sealed partial class MainForm {
 string test031Source;bool test031Error;
 internal bool Ui031Ready{get{return !editBusy;}}
 internal bool Ui031Step(ref int stage,TabWindow shell,string directory){
  if(stage==0){if(sizes==null||lastRenderedVersion!=viewVersion)return false;test031Source=currentPath;
   {var hold=new System.Threading.Tasks.TaskCompletionSource<bool>();worker.Command(delegate(PdfEngine e){hold.Task.Wait(10000);});try{
    ToggleEditing();Version030Tests.Check(preparingEditor&&editorPreparation.Visible&&!canvas.Enabled&&!palette.SelectButton.Enabled&&editToggle.Enabled,"Preparing state missing or unsafe tools enabled");
    RequestRender();Version030Tests.Check(status.Text=="Preparing editor…","Render replaced preparation status");CaptureWorkspace(Path.Combine(directory,"preparing-editor.png"));
    ToggleEditing();Version030Tests.Check(!preparingEditor&&!editorPreparation.Visible&&!canvas.Editing&&canvas.Enabled,"Cancel preparation left the editor blocked");
    ToggleEditing();Version030Tests.Check(preparingEditor,"Re-entry did not start a fresh request");
   }finally{hold.TrySetResult(true);}}
   stage++;return false;
  }
  if(stage==1){if(preparingEditor||sizes==null||lastRenderedVersion!=viewVersion)return false;
   Version030Tests.Check(!editorPreparation.Visible&&canvas.Enabled&&palette.SelectButton.Enabled&&canvas.Objects.Any(o=>o.Text=="Frame - Overview"),"Preparation completion lost groups or controls");Navigate(3);Version030Tests.Check(preparingEditor&&editorPreparation.Visible,"Page change lacks preparation status");stage++;return false;
  }
  if(stage==2){if(preparingEditor||lastRenderedVersion!=viewVersion)return false;var cell=canvas.Objects.Single(o=>o.Text=="Beam 1L");BeginInline(cell);Version030Tests.Check(inlineText!=null&&inlineText.Text=="Beam 1L","Table cell did not open in the page editor");inlineText.Text="Beam 1X";CommitInline();stage++;return false;}
  if(stage==3){if(preparingEditor||lastRenderedVersion!=viewVersion)return false;Version030Tests.Check(dirty&&canvas.Objects.Any(o=>o.Text=="Beam 1X"),"Inline edit failed");Version030Tests.Check(SaveBeforeClose(Path.Combine(directory,"A013-ui-edit.pdf")),"Save/reopen failed");stage++;return false;}
  if(stage==4){if(preparingEditor||lastRenderedVersion!=viewVersion)return false;Version030Tests.Check(canvas.Objects.Any(o=>o.Text=="Beam 1X"),"Saved table cell not selectable");ToggleEditing();worker.Command(delegate(PdfEngine e){e.Close();});ToggleEditing();stage++;return false;}
  if(stage==5){if(preparingEditor)return false;Version030Tests.Check(!canvas.Editing&&!editorPreparation.Visible&&canvas.Enabled&&editToggle.Enabled,"Preparation error did not clear busy state");test031Error=true;OpenFile(test031Source);stage++;return false;}
  if(stage==6){if(sizes==null||lastRenderedVersion!=viewVersion)return false;
   {var hold=new System.Threading.Tasks.TaskCompletionSource<bool>();worker.Command(delegate(PdfEngine e){hold.Task.Wait(10000);});try{ToggleEditing();CloseDocument();Version030Tests.Check(!preparingEditor&&!editorPreparation.Visible,"Close retained preparing banner");}finally{hold.TrySetResult(true);}}
   OpenFile(test031Source);stage++;return false;
  }
  if(stage==7){if(sizes==null||lastRenderedVersion!=viewVersion)return false;Version030Tests.Check(!preparingEditor&&!editorPreparation.Visible&&!canvas.Editing&&test031Error,"Stale request leaked into reopened document");return true;}
  return false;
 }
}
}
