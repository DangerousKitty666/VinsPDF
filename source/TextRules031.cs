using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
namespace VinsPDF {
internal static class TextRules031 {
 // Page-space table rules prevent geometric grouping across separate cells.
 internal static bool Between(EditObject a,EditObject b,bool sameLine){
  if(a.Separators==null)return false;
  foreach(var r in a.Separators){
   if(sameLine){float y=(a.Bounds.Top+a.Bounds.Bottom+b.Bounds.Top+b.Bounds.Bottom)/4;
    if(r.Width==0&&r.X>a.Bounds.Right&&r.X<b.Bounds.Left&&r.Top<y&&r.Bottom>y)return true;
   }else {float left=Math.Max(a.Bounds.Left,b.Bounds.Left),right=Math.Min(a.Bounds.Right,b.Bounds.Right);
    if(r.Height==0&&r.Y>a.Bounds.Bottom&&r.Y<b.Bounds.Top&&r.Left<right&&r.Right>left)return true;
   }
  }return false;
 }
}
internal sealed partial class PdfEngine {
 void ReadTextSeparators(IntPtr page,IntPtr obj,List<RectangleF> output){
  int fill,stroke;if(Native.FPDFPath_GetDrawMode(obj,out fill,out stroke)==0||stroke==0)return;
  int count=Native.FPDFPath_CountSegments(obj);if(count<2||count>128)return;
  Native.Matrix m;if(Native.FPDFPageObj_GetMatrix(obj,out m)==0)return;
  PointF previous=PointF.Empty,start=PointF.Empty;bool have=false;
  for(int i=0;i<count;i++){IntPtr segment=Native.FPDFPath_GetPathSegment(obj,i);float x,y;if(Native.FPDFPathSegment_GetPoint(segment,out x,out y)==0){have=false;continue;}
   var point=new PointF(m.A*x+m.C*y+m.E,m.B*x+m.D*y+m.F);int type=Native.FPDFPathSegment_GetType(segment);
   if(type==2){start=point;have=true;}else if(type==0&&have)AddTextSeparator(page,previous,point,output);
   previous=point;if(Native.FPDFPathSegment_GetClose(segment)!=0&&have){AddTextSeparator(page,previous,start,output);previous=start;}
  }
 }
 void AddTextSeparator(IntPtr page,PointF a,PointF b,List<RectangleF> output){
  bool vertical=Math.Abs(a.X-b.X)<.05f&&Math.Abs(a.Y-b.Y)>3,horizontal=Math.Abs(a.Y-b.Y)<.05f&&Math.Abs(a.X-b.X)>3;if(!vertical&&!horizontal)return;
  a=ToDisplay(page,a.X,a.Y);b=ToDisplay(page,b.X,b.Y);
  if(Math.Abs(a.X-b.X)<.00001f)output.Add(new RectangleF((a.X+b.X)/2,Math.Min(a.Y,b.Y),0,Math.Abs(a.Y-b.Y)));
  else if(Math.Abs(a.Y-b.Y)<.00001f)output.Add(new RectangleF(Math.Min(a.X,b.X),(a.Y+b.Y)/2,Math.Abs(a.X-b.X),0));
 }
}
internal static partial class Native {
 [DllImport("pdfium.dll")]internal static extern int FPDFPath_GetDrawMode(IntPtr path,out int fill,out int stroke);
 [DllImport("pdfium.dll")]internal static extern int FPDFPath_CountSegments(IntPtr path);
 [DllImport("pdfium.dll")]internal static extern IntPtr FPDFPath_GetPathSegment(IntPtr path,int index);
 [DllImport("pdfium.dll")]internal static extern int FPDFPathSegment_GetPoint(IntPtr segment,out float x,out float y);
 [DllImport("pdfium.dll")]internal static extern int FPDFPathSegment_GetType(IntPtr segment);
 [DllImport("pdfium.dll")]internal static extern int FPDFPathSegment_GetClose(IntPtr segment);
}
}
