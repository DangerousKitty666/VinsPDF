using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace VinsPDF {
internal static class Clipboard031Tests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static List<EditObject> Groups(PdfEngine e,int p){return TextParagraphs.Group(TextLines.Group(e.GetObjects(p).Objects,e.Sizes[p],true),e.Sizes[p],true);}
 public static int Run(string[] args){string dir=args[1];Directory.CreateDirectory(dir);var log=new List<string>();try{
  using(var source=new PdfEngine())using(var destination=new PdfEngine()){
   source.Open(args[2]);destination.Open(args[2]);
   string image=Path.Combine(dir,"clipboard-image.png");using(var bitmap=new Bitmap(120,60))using(var graphics=Graphics.FromImage(bitmap)){graphics.Clear(Color.Transparent);graphics.FillEllipse(Brushes.Orange,2,2,116,56);graphics.DrawLine(Pens.DarkBlue,2,2,118,58);bitmap.Save(image);}
   int picture=source.PutImage(0,image,new RectangleF(.12f,.36f,.2f,.08f));var style=new TextStyle{Family="Arial",Size=14,Wrap=false,BlockKey="VinsPDF.Block.clipboard-test",Ink=Color.DarkRed,Underline=true};
   source.PutRichTextBlock(0,new int[0],new List<TextRun>{new TextRun{Text="Copied bold\n",Style=new TextStyle{Family="Arial",Size=14,Bold=true,Ink=Color.DarkRed,Underline=true}},new TextRun{Text="1. First item\n2. Second item",Style=style}},style,new PointF(.12f,.25f));
   var blocks=Groups(source,0);var block=blocks.Single(o=>o.Text.Contains("Copied bold"));var photo=source.GetObjects(0).Objects.Single(o=>o.Id==picture);int[] originalIds=block.Ids.Concat(photo.Ids).ToArray();RectangleF bounds=RectangleF.Union(block.Bounds,photo.Bounds);
   var history=source.HistoryState();ObjectClipboard031 copied;using(var before=source.Preview(0,0,1200)){copied=source.CopyObjects031(0,originalIds,bounds);using(var after=source.Preview(0,0,1200))Check(Version030Tests.SavedAppearance(before,after),"Copy changed source appearance");string restored=Path.Combine(dir,"source-after-copy.pdf");source.ExportCopy(restored);using(var reopened=new PdfEngine()){reopened.Open(restored);using(var after=reopened.Preview(0,0,1200))Check(Version030Tests.SavedAppearance(before,after),"Copy changed serialized source appearance");}}Check(source.HistoryState().CanUndo==history.CanUndo&&source.HistoryState().CanRedo==history.CanRedo,"Copy changed undo history");
   copied=ObjectClipboard031.Decode(copied.Encode());string clipPdf=Path.Combine(dir,"selection-only.pdf");File.WriteAllBytes(clipPdf,copied.Pdf);using(var selection=new PdfEngine()){selection.Open(clipPdf);var objects=selection.GetObjects(0).Objects;Check(objects.Any(o=>o.Kind==3)&&objects.Any(o=>o.Text.Contains("Copied")),"Copied PDF lost text/image");Check(!objects.Any(o=>o.Text.Contains("DO NOT COPY")),"Clipboard includes unrelated text");Check(selection.Count==1,"Clipboard includes extra pages");}
   var fragment=source.GetObjects(0).Objects.First(o=>o.Kind==1&&o.Text.Contains("Copied"));var partial=source.CopyObjects031(0,fragment.Ids,fragment.Bounds);string partialFile=Path.Combine(dir,"partial-block.pdf");File.WriteAllBytes(partialFile,partial.Pdf);using(var selection=new PdfEngine()){selection.Open(partialFile);Check(string.Concat(Groups(selection,0).Select(o=>o.Text))==fragment.Text,"Partial copy resurrected omitted block text");}
   int[] localIds=source.PasteObjects031(0,copied,new PointF(.55f,.25f));var local=Groups(source,0);Check(local.Count(o=>o.Text.Contains("Copied bold"))==2,"Pasted block merged with original identity");Check(localIds.Length==originalIds.Length,"Same-page paste changed object count");
   source.DeleteObjects(0,originalIds);Check(Groups(source,0).Count(o=>o.Text.Contains("Copied bold"))==1,"Cut did not remove only original");source.UndoEdit(false);Check(Groups(source,0).Count(o=>o.Text.Contains("Copied bold"))==2,"Cut undo failed");
   int page=Math.Min(1,destination.Count-1);int[] pasted=destination.PasteObjects031(page,copied,new PointF(.12f,.2f));var raw=destination.GetObjects(page).Objects;Check(raw.Count(o=>pasted.Contains(o.Id)&&o.Kind==3)==1,"Cross-document image lost");var text=Groups(destination,page).Single(o=>o.Text.Contains("Copied bold"));Check(text.Text.Contains("1. First item")&&text.Text.Contains("2. Second item"),"Pasted list text lost");Check(TextRuns030.For(text).Any(r=>r.Style.Bold)&&TextRuns030.For(text).Any(r=>r.Style.Ink.HasValue&&r.Style.Ink.Value.R>100&&r.Style.Ink.Value.B<100),"Pasted character formatting lost");
   RectangleF pastedBounds=raw.Where(o=>pasted.Contains(o.Id)).Select(o=>o.Bounds).Aggregate(RectangleF.Union);Check(Math.Abs(pastedBounds.Left-.12f)<.002&&Math.Abs(pastedBounds.Top-.2f)<.002,"Paste placement incorrect on rotated page");Check(Math.Abs(pastedBounds.Width*destination.Sizes[page].Width-bounds.Width*source.Sizes[0].Width)<1,"Paste changed physical width");
   using(var expected=destination.Preview(page,0,1400)){destination.UndoEdit(false);Check(!destination.GetObjects(page).Objects.Any(o=>pasted.Contains(o.Id)),"Paste undo failed");destination.UndoEdit(true);using(var redone=destination.Preview(page,0,1400))Check(Version030Tests.SavedAppearance(expected,redone),"Paste redo changed appearance");destination.SaveCopy(Path.Combine(dir,"pasted-reopened.pdf"));using(var reopened=destination.Preview(page,0,1400)){reopened.Save(Path.Combine(dir,"pasted-reopened.png"));Check(Version030Tests.SavedAppearance(expected,reopened),"Save/reopen changed pasted appearance");}}
   Check(Groups(destination,page).Any(o=>o.Text.Contains("Copied bold")&&o.Text.Contains("Second item")),"Reopened pasted text is not editable");Check(destination.GetObjects(page).Objects.Any(o=>o.Kind==3),"Reopened pasted image is not editable");
   source.SaveCopy(Path.Combine(dir,"same-page-reopened.pdf"));Check(Groups(source,0).Count(o=>o.Text.Contains("Copied bold"))==2,"Save/reopen merged pasted/original blocks");
   log.Add("PASS native text/image copy, independent block IDs, original appearance/history, isolated clipboard content, cross-document/rotated-page paste, formatting, cut/paste undo/redo and save/reopen");
  }
  if(args.Length>=5){CheckFontSubsets031(args[3],args[4],dir);log.Add("PASS distinct embedded font subsets preserve Lithuanian/Greek/Cyrillic text and appearance after save/reopen");}
  bool rejected=false;try{ObjectClipboard031.Decode(new byte[40]);}catch(IOException){rejected=true;}Check(rejected,"Invalid clipboard accepted");log.Add("PASS invalid clipboard rejection");File.WriteAllLines(Path.Combine(dir,"clipboard-031.txt"),log);return 0;
 }catch(Exception ex){log.Add("FAIL "+ex);File.WriteAllLines(Path.Combine(dir,"clipboard-031.txt"),log);return 1;}}
 static void CheckFontSubsets031(string source,string target,string dir){using(var a=new PdfEngine())using(var b=new PdfEngine()){
  a.Open(source);b.Open(target);var selected=Groups(a,0).First(o=>o.Kind==1&&!string.IsNullOrWhiteSpace(o.Text));string original=Groups(b,0).First(o=>o.Kind==1&&!string.IsNullOrWhiteSpace(o.Text)).Text;var data=a.CopyObjects031(0,selected.Ids,selected.Bounds);b.PasteObjects031(0,data,new PointF(.1f,.3f));
  using(var before=b.Preview(0,0,1200)){b.SaveCopy(Path.Combine(dir,"font-subsets-reopened.pdf"));using(var after=b.Preview(0,0,1200))Check(Version030Tests.SavedAppearance(before,after),"Copied subset font changed glyphs after saving");}
  var groups=Groups(b,0);Check(groups.Any(o=>o.Text==selected.Text)&&groups.Any(o=>o.Text==original),"Copied subset font changed original or pasted Unicode text");
 }}
}
internal sealed partial class MainForm {
 string clipboardTestText;
 internal bool ClipboardUi031Step(ref int stage,string directory){
  if(stage==0){ToggleEditing();stage++;return false;}
  if(preparingEditor||editBusy||lastRenderedVersion!=viewVersion)return false;
  if(stage==1){var chosen=canvas.Objects.First(o=>o.Kind==1&&!string.IsNullOrWhiteSpace(o.Text));clipboardTestText=chosen.Text;canvas.SelectMembers(chosen.Ids);var owner=TopLevelControl as Form;if(owner!=null)owner.Activate();canvas.Focus();Version030Tests.Check(ClipboardShortcut031(Keys.Control|Keys.C),"Copy shortcut not handled; focus="+canvas.Focused+" editing="+canvas.Editing);stage++;return false;}
  if(stage==2){Version030Tests.Check(Clipboard.ContainsData(ObjectClipboard031.Format),"Native object clipboard missing");canvas.Focus();Version030Tests.Check(ClipboardShortcut031(Keys.Control|Keys.V),"Paste shortcut not handled");stage++;return false;}
  if(stage==3){Version030Tests.Check(canvas.Objects.Count(o=>o.Text==clipboardTestText)==2,"UI paste lost editable text");Version030Tests.Check(canvas.CombinedSelection()!=null,"Pasted objects not selected");canvas.Focus();Version030Tests.Check(ClipboardShortcut031(Keys.Control|Keys.X),"Cut shortcut not handled");stage++;return false;}
  if(stage==4){Version030Tests.Check(canvas.Objects.Count(o=>o.Text==clipboardTestText)==1,"UI cut failed");UndoEditor(false);stage++;return false;}
  if(stage==5){Version030Tests.Check(canvas.Objects.Count(o=>o.Text==clipboardTestText)==2,"UI cut undo failed");Clipboard.SetText("1. Clipboard first item\n2. Clipboard second item");canvas.Focus();ClipboardShortcut031(Keys.Control|Keys.V);stage++;return false;}
  if(stage==6){Version030Tests.Check(canvas.Objects.Any(o=>o.Text.Contains("Clipboard first item")&&o.Text.Contains("\n")&&o.Text.Contains("Clipboard second item")),"Plain text paste collapsed list");Version030Tests.Check(SaveBeforeClose(Path.Combine(directory,"clipboard-ui-saved.pdf")),"UI clipboard save failed");stage++;return false;}
  if(stage==7){pageBox.TextBox.Focus();Version030Tests.Check(pageBox.TextBox.Focused&&!ClipboardShortcut031(Keys.Control|Keys.C)&&!ClipboardShortcut031(Keys.Control|Keys.X)&&!ClipboardShortcut031(Keys.Control|Keys.V),"Object shortcuts stole page-number clipboard");var text=canvas.Objects.First(o=>o.Text==clipboardTestText);BeginInline(text);Version030Tests.Check(inlineText!=null&&!ClipboardShortcut031(Keys.Control|Keys.C)&&!ClipboardShortcut031(Keys.Control|Keys.X)&&!ClipboardShortcut031(Keys.Control|Keys.V),"Object shortcuts stole native text editing clipboard");inlineText.SelectAll();inlineText.Copy();Version030Tests.Check(Clipboard.GetText().Replace("\r","")==clipboardTestText.Replace("\r",""),"Native text copy failed");inlineText.Paste();Version030Tests.Check(inlineText.Text==clipboardTestText,"Native text paste failed");CancelInline();return true;}
  return false;
 }
}
}
