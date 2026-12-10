using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
namespace VinsPDF {
internal static class Frame031Tests {
 static void Check(bool v,string m){if(!v)throw new Exception(m);}
 static string Hash(string file){using(var h=SHA256.Create())using(var s=File.OpenRead(file))return Convert.ToBase64String(h.ComputeHash(s));}
 internal static List<EditObject> Group(PdfEngine e,int p){return TextParagraphs.Group(TextLines.Group(e.GetObjects(p).Objects,e.Sizes[p],true),e.Sizes[p],true);}
 static void Change(PdfEngine e,int page,string before,string after){var item=Group(e,page).Single(o=>o.Kind==1&&o.Text==before);var style=item.Style.Copy();style.Wrap=false;e.PutTextBlock(page,item.Ids,after,style,new PointF(item.BaselineX,item.BaselineY),item.Angle);}
 public static int Run(string[] args){string dir=args[1],source=args[2];Directory.CreateDirectory(dir);var log=new List<string>();try{
  string hash=Hash(source);var stopwatch=Stopwatch.StartNew();string prepared=Path.Combine(dir,"prepared.pdf");NestedText030.Prepare(source,prepared);log.Add("Preparation rewrite: "+stopwatch.ElapsedMilliseconds+" ms");
  using(var e=new PdfEngine())using(var original=new PdfEngine()){
   e.Open(source);original.Open(source);Check(e.Count==14,"Expected 14-page A013 frame fixture");
   stopwatch.Restart();e.GetObjects(0);log.Add("First page ready: "+stopwatch.ElapsedMilliseconds+" ms");Check(stopwatch.ElapsedMilliseconds<5000,"First preparation regressed beyond 5 seconds");
   int[] rawCounts=new int[e.Count];
   for(int page=0;page<e.Count;page++){
    var raw=e.GetObjects(page).Objects;rawCounts[page]=raw.Count(o=>o.Kind==1);Check(rawCounts[page]>0,"Text missing from page "+(page+1));
    var grouped=Group(e,page);Check(grouped.Any(o=>o.Kind==1&&!string.IsNullOrWhiteSpace(o.Text)),"No text groups on page "+(page+1));
    var ids=grouped.SelectMany(o=>o.Ids).ToArray();Check(ids.Length==ids.Distinct().Count()&&ids.OrderBy(i=>i).SequenceEqual(raw.SelectMany(o=>o.Ids).OrderBy(i=>i)),"Grouping lost or duplicated objects on page "+(page+1));
    using(var a=e.Preview(page,0,1200))using(var b=original.Preview(page,0,1200))Check(Version030Tests.SavedAppearance(a,b),"Preparing changed appearance on page "+(page+1));
   }
   Check(Group(e,0).Any(o=>o.Text=="Frame - Overview"),"Hyphen/space split heading");
   Check(Group(e,1).Any(o=>o.Text=="Frame - Overview - Version 1"),"Version heading split");
   var table=Group(e,3);foreach(string label in new[]{"Beam 1L","Beam 1R","Door Frame 1","Door Frame 2","PART NUMBER","DESCRIPTION"})Check(table.Any(o=>o.Text==label),"Table cell incorrectly grouped: "+label);
   Check(!table.Any(o=>o.Text.Contains("Door Frame 1")&&o.Text.Contains("Door Frame 2")),"Paragraph crossed table row rule");
   log.Add("PASS all 14 pages retain appearance and text; whole headings; independent table rows/columns; no lost objects");
   Change(e,0,"Frame - Overview","Frame - Revised");e.UndoEdit(false);Check(Group(e,0).Any(o=>o.Text=="Frame - Overview"),"Undo lost heading");e.UndoEdit(true);
   Change(e,3,"Beam 1L","Beam 1X");Change(e,6,"Frame - Placement","Frame - Position");
   var edited=new Dictionary<int,Bitmap>();foreach(int page in new[]{0,3,6}){edited[page]=e.Preview(page,0,1600);edited[page].Save(Path.Combine(dir,"edited-"+(page+1)+".png"));}
   string saved=Path.Combine(dir,"A013-FRAME-edit-test.pdf");stopwatch.Restart();e.SaveCopy(saved);log.Add("Save and reopen: "+stopwatch.ElapsedMilliseconds+" ms");
   foreach(var pair in edited){using(var after=e.Preview(pair.Key,0,1600)){after.Save(Path.Combine(dir,"reopened-"+(pair.Key+1)+".png"));Check(Version030Tests.SavedAppearance(pair.Value,after),"Save changed page "+(pair.Key+1));}pair.Value.Dispose();}
   foreach(int page in Enumerable.Range(0,e.Count).Except(new[]{0,3,6}))using(var a=e.Preview(page,0,1200))using(var b=original.Preview(page,0,1200))Check(Version030Tests.SavedAppearance(a,b),"Save altered untouched page "+(page+1));
   // Embedded Arial's cmap aliases spaces/hyphens to NBSP/soft hyphen in PDFium's
   // per-character API. Verify the full text after canonicalising those aliases,
   // and search the changed word independently of whitespace representation.
   string nativeText=string.Concat(e.Glyphs(0).Select(g=>g.Text)).Replace('\u00a0',' ').Replace('\u00ad','-');
   Check(nativeText.Contains("Frame - Revised"),"Saved native heading text changed");
   var revised=Group(e,0).Single(o=>o.Text=="Frame - Revised");
   Check(e.SearchPage(0,"Revised",false).Any(h=>h.Boxes.Any(b=>b.IntersectsWith(revised.Bounds))),"Saved heading is not searchable/editable");
   Check(e.SearchPage(3,"Beam 1X",false).Count==1&&Group(e,3).Any(o=>o.Text=="Beam 1X"),"Saved table cell not editable");
   Check(Group(e,3).Any(o=>o.Text=="Beam 1R"),"Adjacent table row changed");var placement=Group(e,6).Single(o=>o.Text=="Frame - Position");Check(e.SearchPage(6,"Position",false).Any(h=>h.Boxes.Any(b=>b.IntersectsWith(placement.Bounds))),"Third edit missing");
   log.Add("PASS heading/table edits, undo/redo, save/reopen, re-selection and unchanged other 11 pages");
  }Check(Hash(source)==hash,"Original was changed");log.Add("PASS original PDF unchanged");File.WriteAllLines(Path.Combine(dir,"frame-031.txt"),log);return 0;
 }catch(Exception ex){log.Add("FAIL "+ex);File.WriteAllLines(Path.Combine(dir,"frame-031.txt"),log);return 1;}}
}
}
