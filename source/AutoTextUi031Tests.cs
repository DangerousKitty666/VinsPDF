using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace VinsPDF {
internal sealed partial class MainForm {
 string auto031Text,auto031Original;int auto031Caret,auto031UndoCount,auto031ObjectCount;bool auto031CanUndo;Rectangle auto031Camera;
 static IEnumerable<Control> Descendants031(Control parent){foreach(Control c in parent.Controls){yield return c;foreach(var child in Descendants031(c))yield return child;}}
 void ClickHistory031(string label){var button=Descendants031(palette).OfType<Button>().Single(b=>b.Text==label);Version030Tests.Check(button.Enabled&&button.Visible,label+" palette button unavailable");button.PerformClick();}
 internal bool AutoTextUi031Step(ref int stage,string directory){
  if(stage==0){ToggleEditing();stage++;return false;}
  if(stage==1){if(preparingEditor||canvas.Objects.Count==0)return false;
   var list=canvas.Objects.Single(o=>o.Kind==1&&o.Text.StartsWith("1. Inspect drawing"));auto031Original=list.Text;
   Version030Tests.Check(list.Text.Contains("\n2. Check dimensions\n3. Save a copy"),"Imported list collapsed before editing");
   BeginInline(list);Version030Tests.Check(inlineText.Text==auto031Original&&!dirty,"Entering text changed the list/document");
   Version030Tests.Check(inlineFrame.Padding.Left>=8&&!Descendants031(palette).Any(c=>c is Button&&c.Text.StartsWith("Apply")),"Apply button remains or border padding missing");
   Version030Tests.Check(Math.Abs(CaptureInlineRuns()[0].Style.CharacterSpacing)<.1,"Font weight was read as character spacing");
   auto031Camera=canvas.PageRectangle;inlineText.Select(3,0);inlineText.SelectedText="Approved ";auto031Text=inlineText.Text;auto031Caret=inlineText.SelectionStart;stage++;return false;
  }
  if(stage==2){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;
   Version030Tests.Check(dirty&&inlineText!=null&&inlineText.Text==auto031Text&&inlineText.SelectionStart==auto031Caret&&canvas.PageRectangle==auto031Camera,"Live apply lost typing, caret or camera");
   inlineText.Select(3,8);palette.ToggleInline031("bold");textStyle.Ink=Color.DarkGreen;UpdateInlineFont();
   var runs=CaptureInlineRuns();Version030Tests.Check(runs.Any(r=>r.Text.Contains("Approved")&&r.Style.Bold&&r.Style.Ink.Value.ToArgb()==Color.DarkGreen.ToArgb()),"Selected bold/colour did not apply");
   Version030Tests.Check(runs.Any(r=>r.Text.Contains("Check dimensions")&&!r.Style.Bold&&r.Style.Ink.Value.ToArgb()!=Color.DarkGreen.ToArgb()),"Formatting leaked into another list item");
   inlineText.Select(0,inlineText.Text.IndexOf('\n'));textStyle.Alignment=2;textStyle.LineHeight=1.6f;textStyle.ParagraphGap=4;textStyle.CharacterSpacing=.5f;File.WriteAllText(Path.Combine(directory,"before-style.txt"),"size="+textStyle.Size+" line="+textStyle.LineHeight+" scale="+canvas.Scale+" dpi="+InlineDpi+" selectionFont="+inlineText.SelectionFont);UpdateInlineFont();
   runs=CaptureInlineRuns();File.WriteAllText(Path.Combine(directory,"native-style.txt"),string.Join("\n",runs.Select(r=>r.Text.Replace("\n","|NEWLINE|")+" size="+r.Style.Size+" align="+r.Style.Alignment+" char="+r.Style.CharacterSpacing+" line="+r.Style.LineHeight+" gap="+r.Style.ParagraphGap)));Version030Tests.Check(runs[0].Style.Alignment==2&&Math.Abs(runs[0].Style.CharacterSpacing-.5f)<.12f&&Math.Abs(runs[0].Style.LineHeight-1.6f)<.08f,"Alignment/spacing buttons do not match native editor");
   Version030Tests.Check(runs.Any(r=>r.Text.Contains("Check dimensions")&&r.Style.Alignment==0&&Math.Abs(r.Style.CharacterSpacing)<.1f),"Paragraph controls changed an unselected item");
   Version028Tests.Capture(inlineFrame,Path.Combine(directory,"live-list-editor.png"));Version028Tests.Capture(palette,Path.Combine(directory,"editor-tools.png"));stage++;return false;
  }
  if(stage==3){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;Version030Tests.Check(SaveBeforeClose(Path.Combine(directory,"auto-list-saved.pdf")),"Saving pending automatic changes failed");stage++;return false;}
  if(stage==4){if(preparingEditor)return false;var list=canvas.Objects.Single(o=>o.Text==auto031Text);Version030Tests.Check(list.Runs.Any(r=>r.Text.Contains("Approved")&&r.Style.Bold)&&list.Text.Contains("\n2. Check dimensions"),"Saved list breaks/styles lost");
   BeginInline(list);inlineText.Select(inlineText.TextLength,0);inlineText.SelectedText=" one";stage++;return false;
  }
  if(stage==5){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;inlineText.SelectedText=" two";stage++;return false;}
  if(stage==6){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;Version030Tests.Check(FinishInline(),"Finishing inline edit failed");UndoEditor(false);stage++;return false;}
  if(stage==7){Version030Tests.Check(canvas.Objects.Any(o=>o.Text==auto031Text)&&canvas.PageRectangle==auto031Camera,"Typing revisions did not coalesce into one undo or camera moved");UndoEditor(true);stage++;return false;}
  if(stage==8){var list=canvas.Objects.Single(o=>o.Text==auto031Text+" one two");BeginInline(list);inlineText.SelectAll();inlineText.SelectedText="";Version030Tests.Check(FinishInline(),"Deleting an entire text block cannot finish");UndoEditor(false);stage++;return false;}
  if(stage==9){Version030Tests.Check(canvas.Objects.Any(o=>o.Text==auto031Text+" one two"),"Undo did not restore deleted text block");auto031UndoCount=undoViews.Count;auto031ObjectCount=canvas.Objects.Count;auto031CanUndo=editorState.CanUndo;auto031Camera=canvas.PageRectangle;BeginInline(null);inlineText.SelectedText="Temporary new text";stage++;return false;}
  if(stage==10){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;Version030Tests.Check(undoViews.Count==auto031UndoCount+1&&inlineUndoPushed,"New live block did not record exactly one view");ClickHistory031("Undo");Version030Tests.Check(inlineText!=null&&inlineText.Text=="","Palette Undo did not use native text history");stage++;return false;}
  if(stage==11){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;Version030Tests.Check(undoViews.Count==auto031UndoCount&&!inlineUndoPushed&&editorState.CanUndo==auto031CanUndo,"Empty new text left an extra undo/view");ClickHistory031("Redo");Version030Tests.Check(inlineText!=null&&inlineText.Text=="Temporary new text","Palette Redo did not restore native text");stage++;return false;}
  if(stage==12){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;Version030Tests.Check(undoViews.Count==auto031UndoCount+1&&inlineUndoPushed,"Retyping after empty text did not restore one undo view");inlineText.SelectAll();inlineText.SelectedText="";stage++;return false;}
  if(stage==13){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;Version030Tests.Check(undoViews.Count==auto031UndoCount&&!inlineUndoPushed,"Erasing all typed text retained an undo view");Version030Tests.Check(FinishInline(),"Finishing an erased new block failed");Version030Tests.Check(canvas.Objects.Count==auto031ObjectCount&&undoViews.Count==auto031UndoCount&&canvas.PageRectangle==auto031Camera,"Empty new block changed content/history/camera");BeginInline(null);inlineText.SelectedText="Immediate flush no-op";stage++;return false;}
  if(stage==14){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;Version030Tests.Check(undoViews.Count==auto031UndoCount+1,"Second new block has no undo view");inlineText.SelectAll();inlineText.SelectedText="";Version030Tests.Check(FinishInline(),"Pending empty text could not flush");Version030Tests.Check(canvas.Objects.Count==auto031ObjectCount&&undoViews.Count==auto031UndoCount&&editorState.CanUndo==auto031CanUndo&&canvas.PageRectangle==auto031Camera,"Immediate empty flush left extra content/history/view");ClickHistory031("Undo");stage++;return false;}
  if(stage==15){Version030Tests.Check(inlineText==null&&canvas.Objects.Any(o=>o.Text==auto031Text)&&canvas.PageRectangle==auto031Camera,"Palette Undo after erased new block did not target preceding real edit");ClickHistory031("Redo");stage++;return false;}
  if(stage==16){Version030Tests.Check(canvas.Objects.Any(o=>o.Text==auto031Text+" one two")&&canvas.PageRectangle==auto031Camera,"Palette document Redo changed content/camera");return true;}
  return false;
 }
}
internal static class LiveText031Tests {
 internal static int Run(string[] args){string dir=args[1];Directory.CreateDirectory(dir);try{
  using(var e=new PdfEngine()){
   e.CreateBlank(new SizeF(595,842),1);var style=new TextStyle{Size=14,Ink=Color.Black,BoxWidth=280,Wrap=true,BlockKey="VinsPDF.Block.live-test"};var point=new PointF(.1f,.2f);
   for(int n=1;n<=3;n++)e.UpdateLiveText031("session",n,0,new int[0],new List<TextRun>{new TextRun{Text="Typed revision "+n,Style=style}},style,point,0);
   File.WriteAllText(Path.Combine(dir,"live-text.txt"),string.Concat(e.Glyphs(0).Select(g=>g.Text))+"\nHITS="+e.SearchPage(0,"Typed revision 3",false).Count+"\nGROUPS="+string.Join("|",Frame031Tests.Group(e,0).Select(o=>o.Text)));Version030Tests.Check(e.SearchPage(0,"Typed revision 3",false).Count==1,"Live revision absent");
   var bad=style.Copy();bad.Family="Missing font test";bool failed=false;try{e.UpdateLiveText031("session",4,0,new int[0],new List<TextRun>{new TextRun{Text="Bad revision",Style=bad}},bad,point,0);}catch{failed=true;}
   Version030Tests.Check(failed&&e.SearchPage(0,"Typed revision 3",false).Count==1,"Failed revision destroyed previous text");
   e.EndLiveText031("session");e.UndoEdit(false);Version030Tests.Check(!e.GetObjects(0).Objects.Any(o=>o.Kind==1),"A text session needs multiple undos");e.UndoEdit(true);e.SaveCopy(Path.Combine(dir,"live-saved.pdf"));Version030Tests.Check(e.SearchPage(0,"Typed revision 3",false).Count==1,"Live edit redo/save failed");
  }
  using(var e=new PdfEngine()){
   e.CreateBlank(new SizeF(595,842),1);var style=new TextStyle{Size=14,Ink=Color.Black,BoxWidth=280,Wrap=true,BlockKey="VinsPDF.Block.empty-session-test"};var point=new PointF(.1f,.2f);var empty=new List<TextRun>();
   e.UpdateLiveText031("empty-session",1,0,new int[0],new List<TextRun>{new TextRun{Text="New block",Style=style}},style,point,0);e.UpdateLiveText031("empty-session",2,0,new int[0],empty,style,point,0);
   Version030Tests.Check(!e.HistoryState().CanUndo&&!e.HasLiveTextChange031("empty-session")&&!e.GetObjects(0).Objects.Any(o=>o.Kind==1),"Typed then erased new block retained content/undo");
   e.UpdateLiveText031("empty-session",3,0,new int[0],new List<TextRun>{new TextRun{Text="Retyped block",Style=style}},style,point,0);Version030Tests.Check(e.HistoryState().CanUndo&&e.HasLiveTextChange031("empty-session"),"Retyped block lost undo");e.UpdateLiveText031("empty-session",4,0,new int[0],empty,style,point,0);e.EndLiveText031("empty-session");
   Version030Tests.Check(!e.HistoryState().CanUndo&&!e.GetObjects(0).Objects.Any(o=>o.Kind==1),"Repeated empty new block retained undo");
  }File.WriteAllText(Path.Combine(dir,"live-engine-031.txt"),"PASS automatic revision coalescing, rollback on failed text change, typed/erased new blocks leave no undo, one-step undo/redo and save/reopen");return 0;
 }catch(Exception ex){File.WriteAllText(Path.Combine(dir,"live-engine-031.txt"),"FAIL "+ex);return 1;}}
}
}
