using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace VinsPDF {
internal static class DocumentWorkflow031Tests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 public static int Run(string[] args){string directory=args[1];Directory.CreateDirectory(directory);var log=new List<string>();string output=Path.Combine(directory,"workflow-031.txt");try{
  var a4=new SizeF(595.2756f,841.8898f);var a3Landscape=new SizeF(1190.551f,841.8898f);
  var paper=new RectangleF(0,0,827,1169);var printable=new RectangleF(17,23,790,1115);var fit=PrintLayout031.Fit(a4,paper,printable);
  Check(fit.Width>780&&fit.Height>1100&&fit.Left>=printable.Left&&fit.Right<=printable.Right+.01&&fit.Bottom<=printable.Bottom+.01,"A4 did not fill printable area");
  Check(Math.Abs(fit.Width/fit.Height-a4.Width/a4.Height)<.0001,"Print aspect ratio changed");
  var landscapePaper=new RectangleF(0,0,1169,827);var landscapeArea=new RectangleF(23,17,1115,790);var landscape=PrintLayout031.Fit(a3Landscape,landscapePaper,landscapeArea);
  Check(landscape.Width>1110&&landscape.Height>780&&PrintLayout031.Landscape(a3Landscape)&&!PrintLayout031.Landscape(a4),"Landscape page was shrunk into portrait");
  Check(PrintLayout031.Fit(a4,paper,RectangleF.Empty).Height>1160,"Borderless/fallback page bounds wrong");
  var pixels=PrintLayout031.Raster(new RectangleF(0,0,10000,10000),600,600);Check((long)pixels.Width*pixels.Height<=18010000,"Print raster memory limit missing");
  using(var engine=new PdfEngine()){
   engine.CreateBlank(a3Landscape,2);Check(engine.Count==2&&engine.GetObjects(0).Objects.Count==0&&engine.GetObjects(1).Objects.Count==0,"Blank PDF is not empty");
   engine.PutTextBlock(0,new int[0],"Blank document test",new TextStyle{Size=18,Ink=Color.Black},new PointF(.1f,.1f));
   string saved=Path.Combine(directory,"blank-saved.pdf");engine.SaveCopy(saved);Check(engine.Count==2&&engine.Sizes.All(s=>Math.Abs(s.Width-a3Landscape.Width)<.01f)&&engine.SearchPage(0,"Blank document test",false).Count==1,"Blank document edit/save/reopen failed");
   using(var image=new Bitmap(1169,827)){image.SetResolution(100,100);using(var graphics=Graphics.FromImage(image)){graphics.Clear(Color.White);engine.PaintPrintPage(0,graphics,landscapePaper,landscapeArea,new PointF(23,17));}image.Save(Path.Combine(directory,"print-landscape.png"));}
   engine.CreateBlank(a4,1);engine.TestPrintBorder031();using(var image=new Bitmap(827,1169)){image.SetResolution(100,100);using(var graphics=Graphics.FromImage(image)){graphics.Clear(Color.White);engine.PaintPrintPage(0,graphics,paper,printable,new PointF(17,23));}image.Save(Path.Combine(directory,"print-fit.png"));int minX=image.Width,minY=image.Height,maxX=-1,maxY=-1;for(int y=0;y<image.Height;y++)for(int x=0;x<image.Width;x++){Color c=image.GetPixel(x,y);if(c.R<100&&c.G<100&&c.B<100){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}}Check(minX<12&&minY<12&&maxX>775&&maxY>1100,"Printed border is too small or offset: "+minX+","+minY+" to "+maxX+","+maxY);}
  }
  log.Add("PASS printable-area fit, aspect ratio, landscape orientation, asymmetric hard margins, no one-inch margins, bounded raster; blank A3 landscape document edit/save/reopen");
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);PaletteLifecycleTests.Active=true;var session=new WindowSession(args[2]);var shell=session.Windows[0];MainForm blank=null;TabWindow detached=null;int stage=0,ticks=0;bool running=false,done=false;Exception failure=null;
  using(var timer=new Timer{Interval=75}){timer.Tick+=delegate{if(running)return;running=true;try{if(++ticks>800)throw new Exception("Workflow timeout at "+stage);
   if(stage==0){if(!shell.Documents.First().LifecycleReady)return;blank=shell.NewBlank(a3Landscape,2);stage++;return;}
   if(stage==1){if(!blank.LifecycleReady)return;blank.CheckBlankState031();blank.TestStartText031();stage++;return;}
   if(stage==2){if(!blank.TestTextReady031)return;blank.TestTypeText031("Unsaved text survives merging");stage++;return;}
   if(stage==3){if(!blank.LifecycleReady||!blank.TestHasText031("Unsaved text survives merging"))return;shell.Activate(blank);shell.Detach();detached=session.Windows.Single(w=>w!=shell);Check(detached.Documents.Contains(blank)&&blank.Unsaved,"Detach lost unsaved document");blank.TestStartExistingText031("Unsaved text survives merging");stage++;return;}
   if(stage==4){if(!blank.TestTextReady031)return;blank.TestSetPending031("Merged window pending text");session.MergeInto(shell);Check(session.WindowCount==1&&shell.Documents.Contains(blank)&&blank.TestPending031=="Merged window pending text"&&blank.TestCanUndo031,"Merge lost pending editor, undo history, or retained extra window");stage++;return;}
   if(stage==5){if(!blank.TestFinish031())return;if(!blank.LifecycleReady)return;string target=Path.Combine(directory,"blank-ui-saved.pdf");Check(blank.TestSave031(target),"Merged blank document did not save");using(var verify=new PdfEngine()){verify.Open(target);Check(verify.Count==2&&verify.SearchPage(0,"Merged window pending text",false).Count>0,"Merged unsaved text lost on save");}Check(!blank.Unsaved,"Saving still reports unsaved changes");log.Add("PASS new unsaved document, text edit, detach, merge windows, pending inline text and undo state retained, saved/reopened merged document");done=true;timer.Stop();foreach(var window in session.Windows)foreach(var document in window.Documents)document.LifecycleDiscard();session.CloseAll();return;}
  }catch(Exception ex){failure=ex;timer.Stop();foreach(var window in session.Windows)foreach(var document in window.Documents)document.LifecycleDiscard();session.CloseAll();Application.ExitThread();}finally{running=false;}};timer.Start();Application.Run(session);}
  if(failure!=null)throw failure;Check(done,"UI test exited before completion");File.WriteAllLines(output,log);return 0;
 }catch(Exception ex){log.Add("FAIL "+ex);File.WriteAllLines(output,log);return 1;}}
}
internal sealed partial class PdfEngine {
 internal void TestPrintBorder031(){IntPtr page=Page(0),rectangle=Native.FPDFPageObj_CreateNewRect(1,1,Sizes[0].Width-2,Sizes[0].Height-2);Native.FPDFPath_SetDrawMode(rectangle,0,1);Native.FPDFPageObj_SetStrokeColor(rectangle,0,0,0,255);Native.FPDFPageObj_SetStrokeWidth(rectangle,2);Native.FPDFPage_InsertObject(page,rectangle);Native.FPDFPage_GenerateContent(page);}
}
internal static partial class Native {[System.Runtime.InteropServices.DllImport("pdfium.dll")]internal static extern int FPDFPageObj_SetStrokeWidth(IntPtr obj,float width);}
internal sealed partial class MainForm {
 internal void CheckBlankState031(){if(sizes.Length!=2||sizes[0].Width<sizes[0].Height||savedOnce||!dirty||File.Exists(currentPath))throw new Exception("New document is not genuinely unsaved");}
 internal void TestStartText031(){ToggleEditing();}
 internal bool TestTextReady031 {get{return !editBusy&&!preparingEditor&&canvas.Editing;}}
 internal void TestTypeText031(string text){BeginInline(null);inlineText.Text=text;CommitInline();}
 internal bool TestHasText031(string text){return canvas.Objects.Any(o=>o.Text==text);}
 internal void TestStartExistingText031(string text){BeginInline(canvas.Objects.Single(o=>o.Text==text));}
 internal void TestSetPending031(string text){inlineText.Text=text;}
 internal string TestPending031 {get{return inlineText==null?null:inlineText.Text;}}
 internal bool TestFinish031(){return FinishInline();}
 internal bool TestSave031(string path){return SaveBeforeClose(path);}
 internal bool TestCanUndo031 {get{return editorState.CanUndo;}}
}
}
