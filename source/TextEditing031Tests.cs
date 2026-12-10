using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
namespace VinsPDF {
internal static class TextEditing031Tests {
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
 static List<EditObject> Group(PdfEngine e,int page){return TextParagraphs.Group(TextLines.Group(e.GetObjects(page).Objects,e.Sizes[page],true),e.Sizes[page],true);}
 public static int Run(string[] args){string directory=args[1],source=args[2];Directory.CreateDirectory(directory);var log=new List<string>();try{
  using(var e=new PdfEngine()){
   e.Open(source);var raw=e.GetObjects(0).Objects;var groups=Group(e,0);
   File.WriteAllLines(Path.Combine(directory,"imported-groups.txt"),groups.Where(o=>o.Kind==1).Select(o=>o.Text.Replace("\n","\\n")));
   string numbered="1. Inspect drawing\n2. Check dimensions\n3. Save a copy";
   Check(groups.Any(o=>o.Text==numbered),"Numbered list collapsed or split into unrelated blocks");
   var bullet=groups.FirstOrDefault(o=>o.Text.Contains("Keep the bullet"));Check(bullet!=null&&bullet.Text.Count(c=>c=='•')==3&&bullet.Text.Count(c=>c=='\n')==2,"Separate bullet markers/items were lost");
   var continuation=groups.FirstOrDefault(o=>o.Text.StartsWith("1. This is a longer"));Check(continuation!=null&&continuation.Text.Contains("needs a continuation")&&continuation.Text.Contains("\n2. Another"),"List continuation did not stay inside its item");
   Check(groups.Any(o=>o.Text.StartsWith("This ordinary")&&o.IsParagraph&&o.Text.Contains("continue to flow")),"Prose no longer forms editable paragraph");
   Check(groups.Any(o=>o.Text=="Regular blue bold remains formatted."&&TextRuns030.For(o).Any(r=>r.Text.Contains("blue bold")&&r.Style.Bold&&r.Style.Ink.HasValue&&r.Style.Ink.Value.ToArgb()==Color.Blue.ToArgb())),"Mixed-colour/weight line not grouped with formatting");
   Check(groups.Any(o=>o.Text.Trim()=="1. Separate table cell one")&&groups.Any(o=>o.Text.Trim()=="2. Separate table cell two")&&!groups.Any(o=>o.Text.Contains("cell one")&&o.Text.Contains("Description")),"Text grouping crossed a table rule");
   var ids=groups.SelectMany(o=>o.Ids).ToArray();Check(ids.Length==ids.Distinct().Count()&&ids.OrderBy(i=>i).SequenceEqual(raw.SelectMany(o=>o.Ids).OrderBy(i=>i)),"Grouping dropped or duplicated objects");
   log.Add("PASS imported numbered/bulleted lists, hanging continuation, prose, mixed formatting and table cell boundaries");
   var item=groups.Single(o=>o.Text==numbered);var editedRuns=new List<TextRun>{new TextRun{Text=numbered.Replace("Check dimensions","Check dimensions carefully"),Style=item.Style.Copy()}};
   string edited=editedRuns[0].Text;e.PutRichTextBlock(0,item.Ids,editedRuns,item.Style.Copy(),new PointF(item.BaselineX,item.BaselineY));
   Check(Group(e,0).Any(o=>o.Text==edited),"Editing list lost semantic hard breaks");e.UndoEdit(false);Check(Group(e,0).Any(o=>o.Text==numbered),"List undo lost original");e.UndoEdit(true);
   string blockKey="VinsPDF.Block.list-regression-031";var style=new TextStyle{Size=12,BoxWidth=245,Wrap=true,LineHeight=1.35f,ParagraphGap=4,BlockKey=blockKey};
   var left=style.Copy();left.Ink=Color.Black;var right=style.Copy();right.Alignment=2;right.Ink=Color.DarkBlue;right.Bold=true;var centred=style.Copy();centred.Alignment=1;centred.Italic=true;centred.Ink=Color.DarkGreen;
   var runs=new List<TextRun>{new TextRun{Text="1. First item wraps onto another visual line while keeping its hanging indent.\n",Style=left},new TextRun{Text="2. Right aligned item.\n\n",Style=right},new TextRun{Text="Centred italic paragraph.\n",Style=centred},new TextRun{Text="Trailing explicit break.\n",Style=left}};
   string expected=string.Concat(runs.Select(r=>r.Text));int first=e.PutRichTextBlock(0,new int[0],runs,style,new PointF(.1f,.74f));var authored=Group(e,0).Single(o=>o.BlockKey==blockKey);
   Check(authored.Text==expected,"Exact entered line/paragraph/trailing breaks changed");Check(authored.Runs.Any(r=>r.Style.Alignment==2&&r.Style.Bold)&&authored.Runs.Any(r=>r.Style.Alignment==1&&r.Style.Italic),"Paragraph formatting collapsed");
   var before=e.Preview(0,0,1400);before.Save(Path.Combine(directory,"before-save.png"));string file=Path.Combine(directory,"list-edit-saved.pdf");e.SaveCopy(file);
   using(var after=e.Preview(0,0,1400)){after.Save(Path.Combine(directory,"after-save.png"));Check(Version030Tests.SavedAppearance(before,after),"Saving altered rendered text");}before.Dispose();
   authored=Group(e,0).Single(o=>o.BlockKey==blockKey);Check(authored.Text==expected&&Group(e,0).Any(o=>o.Text==edited),"Reopening collapsed list or paragraph breaks");
   Check(authored.Runs.Any(r=>r.Style.Alignment==2&&r.Style.Bold&&r.Style.Ink.Value.ToArgb()==Color.DarkBlue.ToArgb()),"Reopening lost paragraph alignment/colour/bold");
   PointF origin=new PointF(authored.BaselineX,authored.BaselineY);var old=authored.Bounds;var moved=old;moved.Offset(.05f,-.1f);e.TransformObjects(0,authored.Ids,old,moved);var shifted=Group(e,0).Single(o=>o.BlockKey==blockKey);Check(shifted.Text==expected&&Math.Abs(shifted.BaselineX-origin.X-.05f)<.0001&&Math.Abs(shifted.BaselineY-origin.Y+.1f)<.0001,"Moving changed logical text or its anchor");
   e.RotateObjects(0,shifted.Ids,shifted.Bounds,35);Check(Group(e,0).Single(o=>o.BlockKey==blockKey).Text==expected,"Rotation changed logical reading order");e.SaveCopy(Path.Combine(directory,"list-moved-rotated.pdf"));Check(Group(e,0).Single(o=>o.BlockKey==blockKey).Text==expected,"Rotated reopen lost semantic metadata");
   log.Add("PASS live edit engine, undo/redo, exact hard/soft line separation, paragraph formatting, save/reopen, transformed text and second save");
  }
  using(var e=new PdfEngine()){
   e.CreateBlank(new SizeF(595,842),1);var style=new TextStyle{Size=14,BoxWidth=280,Wrap=true,BlockKey="VinsPDF.Block.extraction-check"};
   for(int n=1;n<=3;n++)e.UpdateLiveText031("extraction",n,0,new int[0],new List<TextRun>{new TextRun{Text="Typed revision "+n,Style=style}},style,new PointF(.1f,.2f),0);
   var state=e.TextObjectsSignature031(0);var history=e.HistoryState();
   using(var before=e.Preview(0,0,1000)){
    Check(string.Concat(e.Glyphs(0).Select(g=>g.Text)).Contains("Typed revision 3")&&e.SearchPage(0,"Typed revision 3",false).Count==1,"Live text extraction dropped unchanged words");
    Check(state==e.TextObjectsSignature031(0)&&e.HistoryState().CanUndo==history.CanUndo&&e.HistoryState().CanRedo==history.CanRedo,"Text extraction altered object order, geometry, activity or history");
    using(var after=e.Preview(0,0,1000))Check(Version029Tests.EqualPixels(before,after),"Text extraction altered rendering");
   }
   e.EndLiveText031("extraction");e.UndoEdit(false);Check(e.Glyphs(0).Count==0,"Inactive undo text leaked into copying");e.UndoEdit(true);e.SaveCopy(Path.Combine(directory,"live-extraction.pdf"));Check(e.SearchPage(0,"Typed revision 3",false).Count==1,"Saved native text differs from live text");
   log.Add("PASS repeated live edits remain searchable/copyable without changing geometry, rendering, object IDs or undo history");
  }
  File.WriteAllLines(Path.Combine(directory,"text-editing-031.txt"),log);return 0;
 }catch(Exception ex){log.Add("FAIL "+ex);File.WriteAllLines(Path.Combine(directory,"text-editing-031.txt"),log);return 1;}}
}
internal sealed partial class PdfEngine {
 internal string TextObjectsSignature031(int index){IntPtr page=Page(index);var values=new List<string>();for(int i=0;i<Native.FPDFPage_CountObjects(page);i++){IntPtr obj=Native.FPDFPage_GetObject(page,i);int active;Native.Matrix m;Native.FPDFPageObj_GetIsActive(obj,out active);Native.FPDFPageObj_GetMatrix(obj,out m);values.Add(i+":"+obj+":"+active+":"+string.Join(",",new[]{m.A,m.B,m.C,m.D,m.E,m.F}.Select(v=>v.ToString("R",System.Globalization.CultureInfo.InvariantCulture))));}return string.Join(";",values);}
}
}
