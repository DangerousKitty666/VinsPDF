using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
namespace VinsPDF {
internal static class TextParagraphs {
 static readonly Regex ListPrefix=new Regex(@"^\s*(?:[•●▪◦‣⁃–—-]|\(?\d+(?:\.\d+)*[.)]|[A-Za-z][.)]|[ivxlcdmIVXLCDM]+[.)])(?:\s+|$)",RegexOptions.CultureInvariant);
 internal static bool StartsList(string text){return ListPrefix.IsMatch(text??"");}
 internal static bool IsListMarker(string text){var value=(text??"").Trim();var match=ListPrefix.Match(value+" ");return match.Success&&match.Length==value.Length+1;}
 internal static int PrefixLength(string text){var match=ListPrefix.Match(text??"");return match.Success?match.Length:0;}
 public static List<EditObject> Group(List<EditObject> lines,SizeF page,bool enabled){
  if(!enabled)return lines;
  var result=new List<EditObject>();var used=new HashSet<EditObject>();
  foreach(var group in lines.Where(o=>o.Kind==1&&o.BlockKey!=null).GroupBy(o=>o.BlockKey)){
   float angle=group.First().Angle;var block=group.OrderBy(o=>Along(o,page,angle)).ThenBy(o=>Across(o,page,angle)).ToList();
   result.Add(Combine(block,page));foreach(var o in block)used.Add(o);
  }
  var candidates=lines.Where(o=>!used.Contains(o)&&o.Kind==1&&Math.Abs(o.Angle)<3&&!o.Locked&&!string.IsNullOrWhiteSpace(o.Text)).OrderBy(o=>o.Bounds.Top).ThenBy(o=>o.Bounds.Left).ToList();
  foreach(var first in candidates){
   if(used.Contains(first))continue;var block=new List<EditObject>{first};var last=first;bool list=StartsList(first.Text);
   while(true){
    float font=Math.Max(1,last.DisplayFontSize);
    var next=candidates.Where(o=>!used.Contains(o)&&!block.Contains(o)&&o.Layer==first.Layer&&Math.Abs(o.DisplayFontSize-first.DisplayFontSize)<font*.12f&&o.BaselineY>last.BaselineY&&(o.BaselineY-last.BaselineY)*page.Height>=font*.85f&&(o.BaselineY-last.BaselineY)*page.Height<=font*3.0f&&SameColumn(first,o,page,font,list)&&((list&&StartsList(o.Text))||(o.Bounds.Width*page.Width>font*4&&last.Bounds.Width*page.Width>font*4))).OrderBy(o=>o.BaselineY).ThenBy(o=>Math.Abs(o.Bounds.Left-first.Bounds.Left)).FirstOrDefault();
    if(next==null||(!list&&StartsList(next.Text)))break;
    // A list continuation is indented. A new unindented sentence after a list
    // belongs to its own block rather than becoming another list item.
    if(list&&!StartsList(next.Text)&&(next.Bounds.Left-first.Bounds.Left)*page.Width<font*.35f)break;
    bool blocked=lines.Any(o=>o.Kind==1&&o!=last&&o!=next&&o.Bounds.Right>first.Bounds.Left&&o.Bounds.Left<first.Bounds.Right&&o.BaselineY>last.BaselineY+font*.15f/page.Height&&o.BaselineY<next.BaselineY-font*.15f/page.Height);
    bool separateMarker=lines.Any(o=>o.Kind==1&&o!=next&&Math.Abs(o.BaselineY-next.BaselineY)*page.Height<font*.2f&&o.Bounds.Right<=next.Bounds.Left&&(next.Bounds.Left-o.Bounds.Right)*page.Width<font*3&&IsListMarker(o.Text));
    if(blocked||separateMarker||TextRules031.Between(last,next,false))break;
    block.Add(next);last=next;
   }
   bool isList=block.Count(o=>StartsList(o.Text))>=2;
   bool isProse=block.Count>=2&&block.Sum(o=>o.Text.Length)>=70&&block.Count(o=>o.Text.Count(char.IsWhiteSpace)>=3)>=2;
   if(isList||isProse){result.Add(Combine(block,page));foreach(var o in block)used.Add(o);}
  }
  result.AddRange(lines.Where(o=>!used.Contains(o)));return result;
 }
 static bool SameColumn(EditObject first,EditObject next,SizeF page,float font,bool list){
  float dx=(next.Bounds.Left-first.Bounds.Left)*page.Width;
  return list?dx>=-font*.5f&&dx<font*3.5f:Math.Abs(dx)<=font*.8f;
 }
 static float Along(EditObject o,SizeF page,float angle){double a=angle*Math.PI/180;return(float)(-o.BaselineX*page.Width*Math.Sin(a)+o.BaselineY*page.Height*Math.Cos(a));}
 static float Across(EditObject o,SizeF page,float angle){double a=angle*Math.PI/180;return(float)(o.BaselineX*page.Width*Math.Cos(a)+o.BaselineY*page.Height*Math.Sin(a));}
 static EditObject Combine(List<EditObject> lines,SizeF page){
  var first=lines[0];RectangleF bounds=first.Bounds;foreach(var o in lines.Skip(1))bounds=RectangleF.Union(bounds,o.Bounds);
  var metadata=lines.Select(o=>o.RichBlock).FirstOrDefault(r=>r!=null);
  TextStyle style;string value;List<TextRun> runs;PointF origin;
  if(metadata!=null){
   style=metadata.Style.Copy();value=metadata.Text;runs=metadata.Runs.Select(r=>new TextRun{Text=r.Text,Style=r.Style.Copy()}).ToList();origin=metadata.Origin;
  }else{
   style=first.Style==null?new TextStyle{Size=first.DisplayFontSize,Ink=Color.FromArgb((int)first.Color)}:first.Style.Copy();
   var steps=lines.Zip(lines.Skip(1),(a,b)=>(Along(b,page,first.Angle)-Along(a,page,first.Angle))/Math.Max(1,first.DisplayFontSize)).Where(v=>v>.65f).OrderBy(v=>v).ToArray();
   float step=steps.Length>0?steps[steps.Length/3]:style.LineHeight;
   bool list=lines.Any(o=>StartsList(o.Text));var text=new StringBuilder();
   for(int i=0;i<lines.Count;i++){
    var o=lines[i];if(i>0&&text.Length>0){var previous=lines[i-1];float gap=Along(o,page,first.Angle)-Along(previous,page,first.Angle);
     if(Math.Abs(gap)<first.DisplayFontSize*step*.3f){if((Across(o,page,first.Angle)-Across(previous,page,first.Angle)-previous.Bounds.Width*page.Width)>first.DisplayFontSize*.12f&&!char.IsWhiteSpace(text[text.Length-1]))text.Append(' ');}
     else if(StartsList(o.Text))text.Append('\n');
     else if(gap>first.DisplayFontSize*step*1.65f)text.Append("\n\n");
     else if(first.BlockKey!=null)text.Append('\n'); // Legacy authored blocks: retain visual line boundaries.
     else if(!list&&previous.Bounds.Width<bounds.Width*.72f&&!previous.Text.TrimEnd().EndsWith("-"))text.Append('\n');
     else if(!text.ToString().EndsWith("-"))text.Append(' ');
    }text.Append(o.Text.Trim());
   }
   value=text.ToString();runs=TextRuns030.Join(lines,value);origin=new PointF(first.BaselineX,first.BaselineY);
   // PDF bounds measure ink, not the full advance of the last glyph. A small
   // allowance prevents unchanged final words wrapping merely on re-edit.
   style.Wrap=true;style.BoxWidth=Math.Abs(first.Angle)>3&&first.Style!=null?first.Style.BoxWidth:Math.Max(bounds.Width*page.Width+(first.BlockKey==null?first.DisplayFontSize*.35f:0),first.Style==null?0:first.Style.BoxWidth);
   if(first.BlockKey==null){style.LineHeight=Math.Max(.8f,Math.Min(3,step));style.ParagraphGap=0;foreach(var run in runs){run.Style=run.Style.Copy();run.Style.LineHeight=style.LineHeight;run.Style.ParagraphGap=style.ParagraphGap;run.Style.Alignment=style.Alignment;run.Style.BoxWidth=style.BoxWidth;run.Style.Wrap=style.Wrap;}}
  }
  style.BlockKey=first.BlockKey??("VinsPDF.Block."+Guid.NewGuid().ToString("N"));
  if(Math.Abs(first.Angle)<3&&style.BoxWidth>0){bounds.X=Math.Min(bounds.X,origin.X);bounds.Width=Math.Max(bounds.Width,style.BoxWidth/page.Width);}
  return new EditObject{Separators=first.Separators,RichBlock=metadata,Runs=runs,Id=first.Id,Kind=1,Bounds=bounds,Text=value,Members=lines.SelectMany(o=>o.Ids).Distinct().ToArray(),FontSize=first.FontSize,DisplayFontSize=style.Size,Color=(uint)(style.Ink??Color.FromArgb((int)first.Color)).ToArgb(),Angle=first.Angle,BaselineX=origin.X,BaselineY=origin.Y,Style=style,BlockKey=style.BlockKey,IsParagraph=true,Layer=first.Layer,Locked=lines.Any(o=>o.Locked)};
 }
}
}
