using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
namespace VinsPDF {
internal sealed partial class MainForm {
 const string logical031Key="VinsPDF.Block.logical-origin-test";
 PointF logical031Origin;int logical031Top;
 internal bool LogicalTextUi031Step(ref int stage,string directory){
  if(stage==0){ToggleEditing();stage++;return false;}
  if(stage==1){if(preparingEditor)return false;var style=new TextStyle{Size=14,BoxWidth=250,Wrap=true,LineHeight=1.4f,ParagraphGap=3,BlockKey=logical031Key};ApplyEdit(delegate(PdfEngine e){return e.PutRichTextBlock(0,new int[0],new List<TextRun>{new TextRun{Text="\n\n   Leading blank lines and indentation.\n",Style=style}},style,new PointF(.12f,.3f));});stage++;return false;}
  if(stage==2){if(preparingEditor)return false;Version030Tests.Check(SaveBeforeClose(Path.Combine(directory,"logical-origin.pdf")),"Logical origin test save failed");stage++;return false;}
  if(stage==3){if(preparingEditor)return false;var block=canvas.Objects.Single(o=>o.BlockKey==logical031Key);Version030Tests.Check(block.RichBlock!=null&&block.Text.StartsWith("\n\n   "),"Saved leading blank lines/indentation disappeared");logical031Origin=new PointF(block.BaselineX,block.BaselineY);BeginInline(block);var page=canvas.PageRectangle;
   int expectedTop=page.Y+(int)(LogicalInlineTop031(block,canvas.PageSize)*page.Height)-InlineResizeFrame.Inset;int inkTop=page.Y+(int)(block.Bounds.Top*page.Height)-InlineResizeFrame.Inset;
   Version030Tests.Check(Math.Abs(inlineFrame.Top-expectedTop)<=1&&inlineFrame.Top<inkTop-10,"Inline editor used first ink instead of the logical origin");
   Version030Tests.Check(Math.Abs(inlineFrame.Left-(page.X+(int)(block.BaselineX*page.Width)-InlineResizeFrame.Inset))<=1,"Indentation shifted the inline editor origin");
   logical031Top=inlineFrame.Top;Version028Tests.Capture(inlineFrame,Path.Combine(directory,"logical-leading-lines.png"));inlineText.Select(0,1);inlineText.SelectedText="";Version030Tests.Check(FinishInline(),"Removing a leading blank line failed");stage++;return false;
  }
  if(stage==4){if(preparingEditor)return false;var block=canvas.Objects.Single(o=>o.BlockKey==logical031Key);Version030Tests.Check(block.Text.StartsWith("\n   ")&&!block.Text.StartsWith("\n\n")&&Math.Abs(block.BaselineX-logical031Origin.X)<.00001&&Math.Abs(block.BaselineY-logical031Origin.Y)<.00001,"Changing leading blank lines moved the logical anchor");BeginInline(block);Version030Tests.Check(Math.Abs(inlineFrame.Top-logical031Top)<=1,"Re-entering the editor moved the logical origin");Version030Tests.Check(FinishInline(),"Finishing unchanged text failed");return true;}
  return false;
 }
}
}
