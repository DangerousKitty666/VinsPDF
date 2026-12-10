using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
namespace VinsPDF {
internal sealed partial class PdfEngine {
 sealed class RichPiece031 {public string Text;public TextStyle Style;public float Width;public bool White{get{return string.IsNullOrWhiteSpace(Text);}}}
 sealed class RichLine031 {public readonly List<RichPiece031> Pieces=new List<RichPiece031>();public TextStyle Style;public float Width,Height,Indent;public bool ParagraphEnd,Final;}
 static float RichWidth031(Graphics g,StringFormat format,string text,TextStyle style){
  using(var font=new Font(style.Family,style.Size,(style.Bold?FontStyle.Bold:0)|(style.Italic?FontStyle.Italic:0),GraphicsUnit.Pixel))return Math.Max(0,g.MeasureString(text,font,int.MaxValue,format).Width+Math.Max(0,new StringInfo(text).LengthInTextElements-1)*style.CharacterSpacing);
 }
 static float ListIndent031(List<TextRun> runs,int runIndex,int offset,Graphics g,StringFormat format){
  string paragraph=runs[runIndex].Text.Substring(offset)+string.Concat(runs.Skip(runIndex+1).Select(r=>r.Text));int end=paragraph.IndexOfAny(new[]{'\n','\r','\v'});if(end>=0)paragraph=paragraph.Substring(0,end);int prefix=TextParagraphs.PrefixLength(paragraph);if(prefix==0)return 0;
  float width=0;for(int i=runIndex;i<runs.Count&&prefix>0;i++){string text=i==runIndex?runs[i].Text.Substring(offset):runs[i].Text;int length=Math.Min(prefix,text.Length);width+=RichWidth031(g,format,text.Substring(0,length),runs[i].Style);prefix-=length;}return width;
 }
 static void TrimTrailing031(RichLine031 row){while(row.Pieces.Count>0&&row.Pieces[row.Pieces.Count-1].White){row.Width-=row.Pieces[row.Pieces.Count-1].Width;row.Pieces.RemoveAt(row.Pieces.Count-1);}row.Width=Math.Max(0,row.Width);}
 static List<RichLine031> LayoutRich031(List<TextRun> runs,TextStyle block,Graphics g,StringFormat format){
  var rows=new List<RichLine031>();RichLine031 row=null;bool paragraphStart=true;float hanging=0;
  for(int runIndex=0;runIndex<runs.Count;runIndex++){
   var run=runs[runIndex];int offset=0;
   foreach(string piece in Regex.Split(run.Text,@"(\n|\v|[^\S\n\v]+)")){
    if(piece.Length==0)continue;
    if(paragraphStart){var paragraph=run.Style.Copy();paragraph.BoxWidth=block.BoxWidth;paragraph.Wrap=block.Wrap;row=new RichLine031{Style=paragraph};hanging=ListIndent031(runs,runIndex,offset,g,format);paragraphStart=false;}
    if(piece=="\n"||piece=="\v"){
     TrimTrailing031(row);row.Final=true;row.ParagraphEnd=piece=="\n";rows.Add(row);
     if(piece=="\n"){paragraphStart=true;row=null;}else row=new RichLine031{Style=row.Style,Indent=hanging};
     offset+=piece.Length;continue;
    }
    float width=RichWidth031(g,format,piece,run.Style);bool white=string.IsNullOrWhiteSpace(piece);
    if(block.Wrap&&block.BoxWidth>0&&!white&&row.Pieces.Any(p=>!p.White)&&row.Indent+row.Width+width>block.BoxWidth+.01f){
     TrimTrailing031(row);rows.Add(row);row=new RichLine031{Style=row.Style,Indent=Math.Min(hanging,Math.Max(0,block.BoxWidth-24))};
    }
    // Long unbroken tokens still need to fit the selected text box. Split at
    // complete Unicode text elements so surrogate pairs/combining marks survive.
    if(block.Wrap&&block.BoxWidth>0&&!white&&row.Indent+width>block.BoxWidth&&piece.Length>1){
     var elements=StringInfo.GetTextElementEnumerator(piece);string fragment="";
     while(elements.MoveNext()){
      string element=elements.GetTextElement();float candidate=RichWidth031(g,format,fragment+element,run.Style);
      if(fragment.Length>0&&row.Indent+row.Width+candidate>block.BoxWidth){
       float measured=RichWidth031(g,format,fragment,run.Style);row.Pieces.Add(new RichPiece031{Text=fragment,Style=run.Style,Width=measured});row.Width+=measured;row.Height=Math.Max(row.Height,run.Style.Size);rows.Add(row);row=new RichLine031{Style=row.Style,Indent=Math.Min(hanging,Math.Max(0,block.BoxWidth-24))};fragment="";
      }fragment+=element;
     }
     if(fragment.Length>0){float measured=RichWidth031(g,format,fragment,run.Style);row.Pieces.Add(new RichPiece031{Text=fragment,Style=run.Style,Width=measured});row.Width+=measured;row.Height=Math.Max(row.Height,run.Style.Size);}
    }else{row.Pieces.Add(new RichPiece031{Text=piece,Style=run.Style,Width=width});row.Width+=width;row.Height=Math.Max(row.Height,run.Style.Size);}
    offset+=piece.Length;
   }
  }
  if(row!=null){TrimTrailing031(row);row.Final=true;rows.Add(row);}return rows;
 }
 public int PutRichTextBlock(int index,int[] oldIds,List<TextRun> runs,TextStyle style,PointF position,float angle=0){
  if(style==null||runs==null||runs.Count==0||runs.Any(r=>r==null||r.Text==null)||runs.All(r=>string.IsNullOrWhiteSpace(r.Text)))throw new InvalidOperationException("Enter text.");
  Check(runs.Count<=20000&&runs.Sum(r=>(long)r.Text.Length)<=1000000,"This text block is too large to edit safely.");
  Check(ValidRichStyle031(RichStyleRecord031.From(style),1,1)&&runs.All(r=>ValidRichStyle031(RichStyleRecord031.From(r.Style??style),1,1)),"Invalid text formatting.");
  Check(RichFinite031(position.X)&&RichFinite031(position.Y)&&RichFinite031(angle),"Invalid text position.");
  EnsureEditableGroups();runs=runs.Where(r=>r!=null&&r.Text!=null).Select(r=>new TextRun{Text=r.Text.Replace("\r\n","\n").Replace('\r','\n'),Style=(r.Style??style).Copy()}).ToList();
  string block=style.BlockKey??("VinsPDF.Block."+Guid.NewGuid().ToString("N"));var blockStyle=style.Copy();blockStyle.BlockKey=block;
  using(var bitmap=new Bitmap(1,1))using(var g=Graphics.FromImage(bitmap))using(var format=(StringFormat)StringFormat.GenericTypographic.Clone()){
   format.FormatFlags|=StringFormatFlags.MeasureTrailingSpaces;var lines=LayoutRich031(runs,blockStyle,g,format);
   int first=-1;float down=0;double radians=angle*Math.PI/180,cos=Math.Cos(radians),sin=Math.Sin(radians);
   string layer=oldIds.Length>0?ObjectLayer(ObjectAt(index,oldIds[0])):null;
   Batch(index,delegate{
    foreach(var row in lines){
     float free=Math.Max(0,blockStyle.BoxWidth-row.Indent-row.Width);float advance=row.Indent+(row.Style.Alignment==1?free/2:row.Style.Alignment==2?free:0);
     int spaces=row.Pieces.Where(p=>p.White).Sum(p=>p.Text.Length);float extra=row.Style.Alignment==3&&!row.Final&&spaces>0?free/spaces:0;
     foreach(var piece in row.Pieces){
      if(!piece.White){var fragment=piece.Style.Copy();fragment.Wrap=false;fragment.Alignment=0;fragment.BoxWidth=0;fragment.BlockKey=block;
       PointF point=new PointF(position.X+(float)(advance*cos-down*sin)/Sizes[index].Width,position.Y+(float)(advance*sin+down*cos)/Sizes[index].Height);
       int start=Native.FPDFPage_CountObjects(Page(index));int id=PutTextBlock(index,new int[0],piece.Text,fragment,point,angle);if(first<0)first=id;
       if(layer!=null)for(int item=start;item<Native.FPDFPage_CountObjects(Page(index));item++)SetObjectLayer(ObjectAt(index,item),layer);
      }
      advance+=piece.Width+(piece.White?extra*piece.Text.Length:0);
     }
     down+=Math.Max(row.Style.Size,row.Height)*row.Style.LineHeight+(row.ParagraphEnd?row.Style.ParagraphGap:0);
    }
    Check(first>=0,"Enter text.");MarkRichBlock031(index,first,runs,blockStyle,position);DeleteObjects(index,oldIds);
   });return first;
  }
 }
}
}
