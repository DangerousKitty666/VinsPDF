using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace VinsPDF {
internal sealed partial class MainForm {
 RichTextBox inlineText;InlineResizeFrame inlineFrame;RectangleF inlineBounds;bool inlineResized;EditObject inlineObject;PointF inlinePosition;string inlineOriginal;Font inlineFont;
 void BeginInline(EditObject obj){
  if(closing||IsDisposed||Disposing||sizes==null||editBusy||preparingEditor||!canvas.Editing||(obj!=null&&obj.Kind!=1))return;
  if(!FinishInline())return;
  ShowPalette();inlineObject=obj;inlineOriginal=obj==null?"":obj.Text;
  inlinePosition=obj==null?canvas.Normalized(new Point(canvas.Width/2,canvas.Height/2)):new PointF(obj.BaselineX,obj.BaselineY);
  if(obj!=null){
   textStyle=obj.Style==null?new TextStyle():obj.Style.Copy();if(obj.DisplayFontSize>0)textStyle.Size=obj.DisplayFontSize;
   textStyle.Ink=Color.FromArgb((int)obj.Color);textStyle.BoxWidth=obj.IsParagraph&&obj.Style!=null?obj.Style.BoxWidth:obj.Bounds.Width*canvas.PageSize.Width;
   textStyle.Highlight=null;textStyle.ListKind=0;textStyle.Wrap=obj.IsParagraph&&textStyle.Wrap;textStyle.BlockKey=obj.BlockKey;
  }else{textStyle=textStyle.Copy();textStyle.BoxWidth=260/(float)canvas.Scale;textStyle.Wrap=true;textStyle.BlockKey=null;}
  palette.SetStyle(textStyle);palette.ExpandFont();inlineFrame=new InlineResizeFrame();inlineText=inlineFrame.Input;((PermissionTextBox031)inlineText).AllowCopy031=documentCanCopy031;inlineText.Text=inlineOriginal;inlineText.WordWrap=textStyle.Wrap;inlineResized=false;canvas.Controls.Add(inlineFrame);inlineFrame.BringToFront();
  inlineFrame.ResizedByUser+=delegate{
   Rectangle pg=canvas.PageRectangle;inlineBounds=new RectangleF((inlineFrame.Left-pg.X)/(float)pg.Width,(inlineFrame.Top-pg.Y)/(float)pg.Height,inlineFrame.Width/(float)pg.Width,inlineFrame.Height/(float)pg.Height);inlineResized=true;inlineText.WordWrap=true;
   inlinePosition=new PointF(inlineBounds.Left+InlineResizeFrame.Inset/(float)pg.Width,inlineBounds.Top+(InlineResizeFrame.Inset+textStyle.Size*(float)canvas.Scale)/(float)pg.Height);
   textStyle.BoxWidth=Math.Max(10,(inlineFrame.Width-InlineResizeFrame.Inset*2)/(float)canvas.Scale);palette.SetStyle(textStyle);InlineChanged031();
  };
  canvas.InlineActive=true;inlineAppliedStyle=null;UpdateInlineFont();InitialiseInlineRuns();LayoutInline();StartInlineLive031();
  inlineText.TextChanged+=delegate{if(inlineLoading)return;LayoutInline();InlineChanged031();};
  inlineText.SelectionChanged+=delegate{SyncInlineSelection031();};
  inlineText.ClearUndo();inlineText.Focus();Point cursor=inlineText.PointToClient(Cursor.Position);inlineText.Select(inlineText.ClientRectangle.Contains(cursor)?inlineText.GetCharIndexFromPosition(cursor):0,0);SyncInlineSelection031();
  status.Text="Edit text directly · Changes apply automatically · Click outside or press Esc to finish";
 }
 void LayoutInline(){
  if(inlineText==null)return;Rectangle p=canvas.PageRectangle;int pad=InlineResizeFrame.Inset;
  if(inlineResized){inlineFrame.Bounds=Rectangle.Round(new RectangleF(p.X+inlineBounds.X*p.Width,p.Y+inlineBounds.Y*p.Height,inlineBounds.Width*p.Width,inlineBounds.Height*p.Height));return;}
  float x=inlineObject==null?inlinePosition.X:inlineObject.RichBlock!=null?inlinePosition.X:inlineObject.Bounds.X,y=inlineObject==null?inlinePosition.Y-textStyle.Size/canvas.PageSize.Height:inlineObject.RichBlock!=null?LogicalInlineTop031(inlineObject,canvas.PageSize):inlineObject.Bounds.Top;
  int left=p.X+(int)(x*p.Width)-pad,top=p.Y+(int)(y*p.Height)-pad;
  int contentWidth=inlineObject==null?260:(int)Math.Ceiling(Math.Max(inlineObject.Bounds.Width*canvas.PageSize.Width,textStyle.BoxWidth)*canvas.Scale);
  if(!inlineText.WordWrap){var lines=inlineText.Text.Split('\n');foreach(string value in lines)contentWidth=Math.Max(contentWidth,TextRenderer.MeasureText(value+" ",inlineText.Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width+8);}
  left=Math.Max(0,Math.Min(canvas.Width-100,left));top=Math.Max(0,Math.Min(canvas.Height-45,top));int width=Math.Max(60,Math.Min(contentWidth+pad*2+4,canvas.Width-left-6));
  inlineFrame.SetBounds(left,top,width,Math.Max(34,inlineFrame.Height));
  // Rich Edit reports character positions relative to its current scroll
  // origin. Subtract the first character so auto-scroll cannot hide a line
  // from the measured natural height while the user is still typing.
  Point first=inlineText.GetPositionFromCharIndex(0),end=inlineText.GetPositionFromCharIndex(inlineText.TextLength);int height=end.Y-first.Y+(int)Math.Ceiling(Math.Max(inlineText.Font.GetHeight(),textStyle.Size*(float)canvas.Scale*Math.Max(1,textStyle.LineHeight)))+pad*2+5;
  if(inlineObject!=null)height=Math.Max(height,(int)(inlineObject.Bounds.Height*p.Height)+pad*2+5);
  int available=Math.Max(34,canvas.Height-top-6);inlineText.ScrollBars=height>available?RichTextBoxScrollBars.Vertical:RichTextBoxScrollBars.None;inlineFrame.Height=Math.Min(Math.Max(34,height),available);if(height<=available)InlineNative031.ScrollTop(inlineText);
 }
 // Ink bounds begin at the first visible glyph. Authored blocks may start with
 // empty lines or indentation, so their inline editor must use the retained
 // logical origin instead of adding those leading lines a second time.
 static float LogicalInlineTop031(EditObject obj,SizeF page){
  var style=obj.RichBlock.Runs.Count>0?obj.RichBlock.Runs[0].Style:obj.Style;float ascent=style.Size;
  using(var family=new FontFamily(style.Family)){var flags=(style.Bold?FontStyle.Bold:FontStyle.Regular)|(style.Italic?FontStyle.Italic:FontStyle.Regular);ascent*=family.GetCellAscent(flags)/(float)family.GetEmHeight(flags);}
  return obj.BaselineY-ascent/page.Height;
 }
 void UpdateInlineFont(){PreviewInlineStyle();}
 void CancelInline(){
  StopInlineLive031();if(inlineText==null)return;canvas.Controls.Remove(inlineFrame);inlineFrame.Dispose();inlineFrame=null;inlineText=null;inlineObject=null;canvas.InlineActive=false;
  if(inlineFont!=null){inlineFont.Dispose();inlineFont=null;}canvas.Invalidate();canvas.Focus();
 }
 void CommitInline(){FinishInline();}
 bool FinishInline(){return FlushInline031();}
 bool InlineKey(Keys key){
  if(inlineText==null)return false;
  if(key==(Keys.Control|Keys.Enter)||key==Keys.Escape){FinishInline();return true;}
  if(key==(Keys.Control|Keys.B)){palette.ToggleInline031("bold");return true;}
  if(key==(Keys.Control|Keys.I)){palette.ToggleInline031("italic");return true;}
  if(key==(Keys.Control|Keys.U)){palette.ToggleInline031("underline");return true;}
  return false;
 }
 void RotateSelected(float degrees){var obj=canvas.CombinedSelection();if(obj==null||editBusy||!FinishInline())return;ApplyEdit(delegate(PdfEngine e){e.RotateObjects(pageIndex,obj.Ids,obj.Bounds,degrees);return obj.Id;},obj.Ids);}
}
internal sealed partial class PdfEngine {
 public void RotateObjects(int index,int[] ids,RectangleF bounds,float degrees){PointF center=ToPdf(Page(index),bounds.Left+bounds.Width/2,bounds.Top+bounds.Height/2);double angle=-degrees*Math.PI/180,c=Math.Cos(angle),s=Math.Sin(angle);Batch(index,delegate{foreach(int id in ids.Distinct()){IntPtr obj=ObjectAt(index,id);Native.Matrix old;Check(Native.FPDFPageObj_GetMatrix(obj,out old)!=0,"Could not read object transform.");var next=new Native.Matrix{A=(float)(c*old.A-s*old.B),B=(float)(s*old.A+c*old.B),C=(float)(c*old.C-s*old.D),D=(float)(s*old.C+c*old.D),E=(float)(center.X+c*(old.E-center.X)-s*(old.F-center.Y)),F=(float)(center.Y+s*(old.E-center.X)+c*(old.F-center.Y))};Commit(index,delegate{SetObjectMatrix(obj,old);},delegate{SetObjectMatrix(obj,next);});}});}
}
}
