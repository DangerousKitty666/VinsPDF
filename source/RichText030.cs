using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace VinsPDF {
internal sealed partial class MainForm {
 TextStyle inlineAppliedStyle;bool inlineLoading;
 float InlineDpi {get{using(var g=inlineText.CreateGraphics())return g.DpiY;}}
 Font InlineRunFont(TextStyle s){return new Font(s.Family,Math.Max(1,s.Size*(float)canvas.Scale),Flags(s),GraphicsUnit.Pixel);}
 static FontStyle Flags(TextStyle s){return(s.Bold?FontStyle.Bold:0)|(s.Italic?FontStyle.Italic:0)|(s.Underline?FontStyle.Underline:0)|(s.Strike?FontStyle.Strikeout:0);}
 void InitialiseInlineRuns(){
  inlineLoading=true;inlineText.Text=inlineOriginal;var runs=inlineObject==null?new List<TextRun>():TextRuns030.For(inlineObject);int position=0;float factor=(float)canvas.Scale/InlineDpi;
  InlineNative031.Redraw(inlineText,false);
  try{foreach(var run in runs){if(position>=inlineText.TextLength)break;int length=Math.Min(run.Text.Length,inlineText.TextLength-position);inlineText.Select(position,length);using(var f=InlineRunFont(run.Style))inlineText.SelectionFont=f;inlineText.SelectionColor=run.Style.Ink??Color.Black;InlineNative031.CharacterSpacing(inlineText,run.Style.CharacterSpacing,factor);InlineNative031.Paragraph(inlineText,run.Style,factor);position+=length;}
   if(runs.Count==0){inlineText.SelectAll();InlineNative031.Paragraph(inlineText,textStyle,factor);}inlineText.Select(0,0);inlineAppliedStyle=textStyle.Copy();
  }finally{InlineNative031.Redraw(inlineText,true);inlineLoading=false;}
 }
 void SyncInlineSelection031(){
  if(inlineText==null||inlineLoading||inlineFinalising||!HasPalette)return;
  int start=inlineText.SelectionStart,length=inlineText.SelectionLength;var style=textStyle.Copy();inlineLoading=true;
  try{
   // Rich Edit can report the insertion font for a mixed selection. Read its
   // first character, then restore the selection without changing any text.
   if(length>0)inlineText.Select(start,1);
   using(var f=inlineText.SelectionFont){if(f!=null){style.Family=f.FontFamily.Name;style.Size=f.SizeInPoints*InlineDpi/72/(float)canvas.Scale;style.Bold=f.Bold;style.Italic=f.Italic;style.Underline=f.Underline;style.Strike=f.Strikeout;}}
   if(!inlineText.SelectionColor.IsEmpty)style.Ink=inlineText.SelectionColor;
   InlineNative031.ReadParagraph(inlineText,style,(float)canvas.Scale/InlineDpi);style.CharacterSpacing=InlineNative031.ReadCharacterSpacing(inlineText,(float)canvas.Scale/InlineDpi);
   inlineText.Select(start,length);textStyle=style;inlineAppliedStyle=style.Copy();palette.SetStyle(style);
  }finally{inlineLoading=false;}
 }
 void PreviewInlineStyle(){
  if(inlineText==null||inlineLoading)return;
  if(inlineAppliedStyle==null){inlineFont=InlineRunFont(textStyle);inlineText.Font=inlineFont;inlineAppliedStyle=textStyle.Copy();LayoutInline();return;}
  int start=inlineText.SelectionStart,length=inlineText.SelectionLength;var old=inlineAppliedStyle;float dpi=InlineDpi,scale=(float)canvas.Scale;inlineLoading=true;InlineNative031.Redraw(inlineText,false);
  bool chars=old.Family!=textStyle.Family||Math.Abs(old.Size-textStyle.Size)>.1f||Flags(old)!=Flags(textStyle)||old.Ink!=textStyle.Ink||Math.Abs(old.CharacterSpacing-textStyle.CharacterSpacing)>.001f;
  bool paragraphs=old.Alignment!=textStyle.Alignment||Math.Abs(old.LineHeight-textStyle.LineHeight)>.001f||Math.Abs(old.ParagraphGap-textStyle.ParagraphGap)>.001f;
  try{
   if(chars){for(int i=start;i<start+Math.Max(1,length);i++){
    inlineText.Select(i,length==0?0:1);using(var current=inlineText.SelectionFont??(Font)inlineText.Font.Clone()){
     FontStyle flags=current.Style;if(old.Bold!=textStyle.Bold)flags=textStyle.Bold?flags|FontStyle.Bold:flags&~FontStyle.Bold;if(old.Italic!=textStyle.Italic)flags=textStyle.Italic?flags|FontStyle.Italic:flags&~FontStyle.Italic;if(old.Underline!=textStyle.Underline)flags=textStyle.Underline?flags|FontStyle.Underline:flags&~FontStyle.Underline;if(old.Strike!=textStyle.Strike)flags=textStyle.Strike?flags|FontStyle.Strikeout:flags&~FontStyle.Strikeout;
     string family=old.Family!=textStyle.Family?textStyle.Family:current.FontFamily.Name;float pixels=Math.Abs(old.Size-textStyle.Size)>.1f?textStyle.Size*scale:current.SizeInPoints*dpi/72;
     using(var f=new Font(family,Math.Max(1,pixels),flags,GraphicsUnit.Pixel))inlineText.SelectionFont=f;
    }
    if(old.Ink!=textStyle.Ink)inlineText.SelectionColor=textStyle.Ink??Color.Black;
    if(Math.Abs(old.CharacterSpacing-textStyle.CharacterSpacing)>.001f)InlineNative031.CharacterSpacing(inlineText,textStyle.CharacterSpacing,scale/dpi);
   }}
   inlineText.Select(start,length);if(paragraphs)InlineNative031.Paragraph(inlineText,textStyle,scale/dpi);inlineAppliedStyle=textStyle.Copy();
  }finally{InlineNative031.Redraw(inlineText,true);inlineLoading=false;}
  LayoutInline();if(paragraphs||(chars&&length>0))InlineChanged031();
 }
 List<TextRun> CaptureInlineRuns(){
  var result=new List<TextRun>();int start=inlineText.SelectionStart,length=inlineText.SelectionLength;float dpi=InlineDpi,scale=(float)canvas.Scale;string value=inlineText.Text;inlineLoading=true;InlineNative031.Redraw(inlineText,false);
  try{for(int i=0;i<value.Length;i++){inlineText.Select(i,1);var style=textStyle.Copy();using(var f=inlineText.SelectionFont??(Font)inlineText.Font.Clone()){style.Family=f.FontFamily.Name;style.Size=f.SizeInPoints*dpi/72/scale;style.Bold=f.Bold;style.Italic=f.Italic;style.Underline=f.Underline;style.Strike=f.Strikeout;}style.Ink=inlineText.SelectionColor;InlineNative031.ReadParagraph(inlineText,style,scale/dpi);style.CharacterSpacing=InlineNative031.ReadCharacterSpacing(inlineText,scale/dpi);string text=value.Substring(i,1);if(result.Count>0&&SameRunStyle(result[result.Count-1].Style,style))result[result.Count-1].Text+=text;else result.Add(new TextRun{Text=text,Style=style});}inlineText.Select(start,length);
  }finally{InlineNative031.Redraw(inlineText,true);inlineLoading=false;}
  return result;
 }
 internal static bool SameRunStyle(TextStyle a,TextStyle b){return a.Family==b.Family&&Math.Abs(a.Size-b.Size)<.05f&&Flags(a)==Flags(b)&&a.Ink==b.Ink&&a.Alignment==b.Alignment&&Math.Abs(a.LineHeight-b.LineHeight)<.01f&&Math.Abs(a.ParagraphGap-b.ParagraphGap)<.05f&&Math.Abs(a.CharacterSpacing-b.CharacterSpacing)<.01f;}
}
}
