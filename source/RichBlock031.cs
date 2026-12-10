using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
namespace VinsPDF {
// Logical text is retained separately from its rendered lines. A visual wrap
// must never become an explicit paragraph break, or erase a user-entered one.
internal sealed class RichBlock031 {
 public List<TextRun> Runs;public TextStyle Style;public PointF Origin;public int ObjectCount;
 public string Text{get{return string.Concat(Runs.Select(r=>r.Text));}}
}
internal sealed partial class PdfEngine {
 internal sealed class RichStyleRecord031 {
  public string Family;public float Size,LineHeight,ParagraphGap,CharacterSpacing,BoxWidth;public int Flags,Alignment,Ink;public bool Wrap;
  public static RichStyleRecord031 From(TextStyle s){return new RichStyleRecord031{Family=s.Family,Size=s.Size,LineHeight=s.LineHeight,ParagraphGap=s.ParagraphGap,CharacterSpacing=s.CharacterSpacing,BoxWidth=s.BoxWidth,Flags=(s.Bold?1:0)|(s.Italic?2:0)|(s.Underline?4:0)|(s.Strike?8:0),Alignment=s.Alignment,Ink=(s.Ink??Color.Black).ToArgb(),Wrap=s.Wrap};}
  public TextStyle Style(float x,float y){return new TextStyle{Family=Family,Size=Size*y,LineHeight=LineHeight,ParagraphGap=ParagraphGap*y,CharacterSpacing=CharacterSpacing*x,BoxWidth=BoxWidth*x,Bold=(Flags&1)!=0,Italic=(Flags&2)!=0,Underline=(Flags&4)!=0,Strike=(Flags&8)!=0,Alignment=Alignment,Ink=Color.FromArgb(Ink),Wrap=Wrap};}
 }
 internal sealed class RichRunRecord031 {public string Text;public RichStyleRecord031 Style;}
 internal sealed class RichRecord031 {public int Version=1,ObjectCount;public float OriginX,OriginY;public RichStyleRecord031 Style;public List<RichRunRecord031> Runs;}
 static bool RichFinite031(float value){return !float.IsNaN(value)&&!float.IsInfinity(value);}
 static bool ValidRichStyle031(RichStyleRecord031 s,float x,float y){return s!=null&&s.Family!=null&&fontFiles.ContainsKey(s.Family)&&RichFinite031(s.Size)&&s.Size*y>=1&&s.Size*y<=500&&RichFinite031(s.LineHeight)&&s.LineHeight>=.5f&&s.LineHeight<=5&&RichFinite031(s.ParagraphGap)&&s.ParagraphGap*y>=0&&s.ParagraphGap*y<=100&&RichFinite031(s.CharacterSpacing)&&s.CharacterSpacing*x>=-2&&s.CharacterSpacing*x<=30&&RichFinite031(s.BoxWidth)&&s.BoxWidth*x>=0&&s.BoxWidth*x<=100000&&s.Alignment>=0&&s.Alignment<=3&&s.Flags>=0&&s.Flags<=15;}
 static JavaScriptSerializer RichSerializer031(){return new JavaScriptSerializer{MaxJsonLength=16000000,RecursionLimit=32};}
 void MarkRichBlock031(int page,int id,List<TextRun> runs,TextStyle style,PointF position){
  IntPtr obj=ObjectAt(page,id);Native.Matrix m;Check(Native.FPDFPageObj_GetMatrix(obj,out m)!=0,"Could not retain text layout.");
  PointF origin=ToPdf(Page(page),position.X,position.Y);double determinant=m.A*m.D-m.B*m.C;Check(Math.Abs(determinant)>.00000001,"Invalid text layout transform.");
  double dx=origin.X-m.E,dy=origin.Y-m.F;
  int objects=0;for(int i=id;i<Native.FPDFPage_CountObjects(Page(page));i++)if(Native.FPDFPageObj_GetType(Native.FPDFPage_GetObject(Page(page),i))==1)objects++;
  var record=new RichRecord031{ObjectCount=objects,OriginX=(float)((m.D*dx-m.C*dy)/determinant),OriginY=(float)((m.A*dy-m.B*dx)/determinant),Style=RichStyleRecord031.From(style),Runs=runs.Select(r=>new RichRunRecord031{Text=r.Text,Style=RichStyleRecord031.From(r.Style)}).ToList()};
  IntPtr mark=Native.FPDFPageObj_AddMark(obj,"VinsPDF.RichBlock031");
  string value=Convert.ToBase64String(Encoding.UTF8.GetBytes(RichSerializer031().Serialize(record)));
  Check(mark!=IntPtr.Zero&&Native.FPDFPageObjMark_SetStringParam(document,obj,mark,"Data",value)!=0,"Could not retain editable text layout.");
 }
 RichBlock031 ReadRichBlock031(IntPtr page,IntPtr obj){
  for(uint i=0;i<Native.FPDFPageObj_CountMarks(obj);i++){
   IntPtr mark=Native.FPDFPageObj_GetMark(obj,i);uint length;Native.FPDFPageObjMark_GetName(mark,IntPtr.Zero,0,out length);if(length<2||length>256)continue;
   IntPtr name=Marshal.AllocHGlobal((int)length);bool match;try{Native.FPDFPageObjMark_GetName(mark,name,length,out length);match=Marshal.PtrToStringUni(name)=="VinsPDF.RichBlock031";}finally{Marshal.FreeHGlobal(name);}if(!match)continue;
   Native.FPDFPageObjMark_GetParamStringValue(mark,"Data",IntPtr.Zero,0,out length);if(length<2||length>16000000)return null;
   IntPtr data=Marshal.AllocHGlobal((int)length);try{
    if(Native.FPDFPageObjMark_GetParamStringValue(mark,"Data",data,length,out length)==0)return null;
    var record=RichSerializer031().Deserialize<RichRecord031>(Encoding.UTF8.GetString(Convert.FromBase64String(Marshal.PtrToStringUni(data))));
    if(record==null||record.Version!=1||record.ObjectCount<1||record.ObjectCount>200000||record.Runs==null||record.Runs.Count>20000||record.Runs.Any(r=>r==null||r.Text==null||r.Style==null)||record.Runs.Sum(r=>(long)r.Text.Length)>1000000||!RichFinite031(record.OriginX)||!RichFinite031(record.OriginY)||Math.Abs(record.OriginX)>1000000||Math.Abs(record.OriginY)>1000000)return null;
    Native.Matrix m;if(Native.FPDFPageObj_GetMatrix(obj,out m)==0)return null;float sx=(float)Math.Sqrt(m.A*m.A+m.B*m.B),sy=(float)Math.Sqrt(m.C*m.C+m.D*m.D);if(!RichFinite031(sx)||!RichFinite031(sy)||!RichFinite031(m.E)||!RichFinite031(m.F)||sx<=0||sy<=0||!ValidRichStyle031(record.Style,sx,sy)||record.Runs.Any(r=>!ValidRichStyle031(r.Style,sx,sy)))return null;
    return new RichBlock031{ObjectCount=record.ObjectCount,Style=record.Style.Style(sx,sy),Runs=record.Runs.Select(r=>new TextRun{Text=r.Text,Style=r.Style.Style(sx,sy)}).ToList(),Origin=ToDisplay(page,m.E+m.A*record.OriginX+m.C*record.OriginY,m.F+m.B*record.OriginX+m.D*record.OriginY)};
   }catch(ArgumentException){return null;}catch(InvalidOperationException){return null;}catch(FormatException){return null;}catch(OverflowException){return null;}finally{Marshal.FreeHGlobal(data);}
  }return null;
 }
}
}
