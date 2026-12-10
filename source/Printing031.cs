using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
namespace VinsPDF {
internal static class PrintLayout031 {
 // All paper coordinates are hundredths of an inch; PDF sizes are points.
 internal static RectangleF Fit(SizeF page,RectangleF paper,RectangleF printable){
  if(page.Width<=0||page.Height<=0)throw new ArgumentException("Invalid PDF page size.");
  RectangleF area=RectangleF.Intersect(paper,printable);
  if(area.Width<=0||area.Height<=0)area=paper;
  float scale=Math.Min(area.Width/page.Width,area.Height/page.Height);
  return new RectangleF(area.Left+(area.Width-page.Width*scale)/2,area.Top+(area.Height-page.Height*scale)/2,page.Width*scale,page.Height*scale);
 }
 internal static Size Raster(RectangleF box,float dpiX,float dpiY){
  double x=Math.Max(150,Math.Min(600,dpiX)),y=Math.Max(150,Math.Min(600,dpiY));
  double w=Math.Max(1,box.Width*x/100),h=Math.Max(1,box.Height*y/100);
  double limit=Math.Min(1,Math.Sqrt(18000000/(w*h)));
  return new Size(Math.Max(1,(int)Math.Round(w*limit)),Math.Max(1,(int)Math.Round(h*limit)));
 }
 internal static bool Landscape(SizeF page){return page.Width>page.Height;}
}
internal sealed partial class PdfEngine {
 public void PaintPrintPage(int index,PrintPageEventArgs args){
  RectangleF printable=args.PageBounds;float hardX=0,hardY=0;
  try{if(args.PageSettings.PrinterSettings.IsValid){printable=args.PageSettings.PrintableArea;hardX=args.PageSettings.HardMarginX;hardY=args.PageSettings.HardMarginY;}}catch(InvalidPrinterException){}
  PaintPrintPage(index,args.Graphics,args.PageBounds,printable,new PointF(hardX,hardY));
 }
 internal void PaintPrintPage(int index,Graphics graphics,RectangleF paper,RectangleF printable,PointF hardMargin){
  RequirePrint031();RectangleF box=PrintLayout031.Fit(Sizes[index],paper,printable);Size pixels=PrintLayout031.Raster(box,CanPrintQuality031?graphics.DpiX:150,CanPrintQuality031?graphics.DpiY:150);
  // OriginAtMargins=false puts the graphics origin at the hardware printable
  // corner. Subtract that origin once; otherwise borders get shifted/clipped.
  box.Offset(-hardMargin.X,-hardMargin.Y);
  GraphicsState state=graphics.Save();try{graphics.PageUnit=GraphicsUnit.Inch;graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
   var inches=new RectangleF(box.X/100,box.Y/100,box.Width/100,box.Height/100);
   using(var image=Render(index,0,pixels.Width,pixels.Height,0,0,pixels.Width,pixels.Height))graphics.DrawImage(image,inches);
  }finally{graphics.Restore(state);}
 }
 public void Print(PrintDocument job,int first,int last){RequirePrint031();
  if(first<0||last<first||last>=Count)throw new ArgumentOutOfRangeException("first","The selected print range is outside the document.");
  PrepareExport();int index=first;job.OriginAtMargins=false;
  QueryPageSettingsEventHandler settings=delegate(object sender,QueryPageSettingsEventArgs args){args.PageSettings.Margins=new Margins(0,0,0,0);args.PageSettings.Landscape=PrintLayout031.Landscape(Sizes[index]);};
  PrintPageEventHandler page=delegate(object sender,PrintPageEventArgs args){PaintPrintPage(index,args);args.HasMorePages=++index<=last;};
  job.QueryPageSettings+=settings;job.PrintPage+=page;
  try{job.Print();}finally{job.QueryPageSettings-=settings;job.PrintPage-=page;}
 }
}
}
