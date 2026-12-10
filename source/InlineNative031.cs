using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace VinsPDF {
// Rich Edit paragraph/character settings use twips; factor converts PDF points
// through the current zoom and monitor DPI without changing the saved sizes.
internal static class InlineNative031 {
 [StructLayout(LayoutKind.Sequential)]struct Para {
  public uint cbSize,mask;public ushort numbering,reserved;public int indent,right,offset;public ushort alignment,tabCount;
  [MarshalAs(UnmanagedType.ByValArray,SizeConst=32)]public int[] tabs;
  public int before,after,spacing;public short style;public byte rule,outline;public ushort shadingWeight,shadingStyle,numberStart,numberStyle,numberTab,borderSpace,borderWidth,borders;
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Char {
  public uint cbSize,mask,effects;public int height,offset;public uint color;public byte charset,pitch;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string face;
  public ushort basePadding,weight;public short spacing;public uint backColor,locale,reserved;public short style;public ushort kerning;public byte underline,animation,author,unused;
 }
 [DllImport("user32.dll",EntryPoint="SendMessageW")]static extern IntPtr Send(IntPtr h,int m,IntPtr w,ref Para p);
 [DllImport("user32.dll",EntryPoint="SendMessageW")]static extern IntPtr SendChar(IntPtr h,int m,IntPtr w,ref Char p);
 [DllImport("user32.dll",EntryPoint="SendMessageW")]static extern IntPtr SendRaw(IntPtr h,int m,IntPtr w,IntPtr l);
 internal static void Redraw(Control box,bool value){SendRaw(box.Handle,11,value?new IntPtr(1):IntPtr.Zero,IntPtr.Zero);if(value)box.Invalidate();}
 internal static void ScrollTop(RichTextBox box){SendRaw(box.Handle,0x00b5,new IntPtr(6),IntPtr.Zero);}
 internal static void Paragraph(RichTextBox box,TextStyle style,float factor){var p=new Para{cbSize=(uint)Marshal.SizeOf(typeof(Para)),tabs=new int[32],mask=0x188,alignment=(ushort)(style.Alignment==1?3:style.Alignment==2?2:style.Alignment==3?4:1),rule=4,spacing=(int)Math.Round(style.Size*style.LineHeight*factor*1440),after=(int)Math.Round(style.ParagraphGap*factor*1440)};Send(box.Handle,1095,IntPtr.Zero,ref p);}
 internal static void ReadParagraph(RichTextBox box,TextStyle style,float factor){var p=new Para{cbSize=(uint)Marshal.SizeOf(typeof(Para)),tabs=new int[32]};Send(box.Handle,1085,IntPtr.Zero,ref p);if((p.mask&8)!=0)style.Alignment=p.alignment==3?1:p.alignment==2?2:p.alignment==4?3:0;if((p.mask&0x100)!=0){if(p.rule==4)style.LineHeight=Math.Max(.5f,Math.Min(5,p.spacing/(factor*1440*Math.Max(1,style.Size))));else if(p.rule==5)style.LineHeight=p.spacing/20f;}if((p.mask&0x80)!=0)style.ParagraphGap=Math.Max(0,p.after/(factor*1440));}
 internal static void CharacterSpacing(RichTextBox box,float value,float factor){var p=new Char{cbSize=(uint)Marshal.SizeOf(typeof(Char)),mask=0x200000,face="",spacing=(short)Math.Round(value*factor*1440)};SendChar(box.Handle,1092,new IntPtr(1),ref p);}
 internal static float ReadCharacterSpacing(RichTextBox box,float factor){var p=new Char{cbSize=(uint)Marshal.SizeOf(typeof(Char)),face=""};SendChar(box.Handle,1082,new IntPtr(1),ref p);return (p.mask&0x200000)!=0?p.spacing/(factor*1440):0;}
}
}
