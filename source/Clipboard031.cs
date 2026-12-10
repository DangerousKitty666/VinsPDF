using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
namespace VinsPDF {
internal sealed class ObjectClipboard031 {
 internal const string Format="VinsPDF.SelectedObjects.1";
 internal byte[] Pdf;internal SizeF PageSize;internal RectangleF Bounds;
 internal byte[] Encode(){using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){writer.Write(Encoding.ASCII.GetBytes("VINSPDF1"));writer.Write(PageSize.Width);writer.Write(PageSize.Height);writer.Write(Bounds.X);writer.Write(Bounds.Y);writer.Write(Bounds.Width);writer.Write(Bounds.Height);writer.Write(Pdf.Length);writer.Write(Pdf);return stream.ToArray();}}
 internal static ObjectClipboard031 Decode(byte[] bytes){if(bytes==null||bytes.Length<37||bytes.Length>128*1024*1024)throw new IOException("The copied objects are not valid.");using(var stream=new MemoryStream(bytes))using(var reader=new BinaryReader(stream)){if(Encoding.ASCII.GetString(reader.ReadBytes(8))!="VINSPDF1")throw new IOException("The copied objects use an unsupported format.");var v=new float[6];for(int i=0;i<v.Length;i++){v[i]=reader.ReadSingle();if(float.IsNaN(v[i])||float.IsInfinity(v[i]))throw new IOException("Invalid copied object dimensions.");}int length=reader.ReadInt32();if(v[0]<=0||v[1]<=0||v[2]<-10||v[3]<-10||v[4]<0||v[5]<0||v[4]>20||v[5]>20||length<5||length!=stream.Length-stream.Position)throw new IOException("Invalid copied objects.");return new ObjectClipboard031{PageSize=new SizeF(v[0],v[1]),Bounds=new RectangleF(v[2],v[3],v[4],v[5]),Pdf=reader.ReadBytes(length)};}}
 internal static byte[] ReadBytes(object value){var bytes=value as byte[];if(bytes!=null)return bytes;var stream=value as MemoryStream;return stream==null?null:stream.ToArray();}
 // Read our byte format directly; never deserialize arbitrary CLR objects from
 // another process's clipboard payload.
 internal static byte[] ReadSystemBytes(){if(!OpenClipboard(IntPtr.Zero))throw new ExternalException("Clipboard is busy. Try again.");try{IntPtr handle=GetClipboardData(RegisterClipboardFormat(Format));if(handle==IntPtr.Zero)return null;ulong length=GlobalSize(handle).ToUInt64();if(length<37||length>128*1024*1024)throw new IOException("The copied objects are too large or invalid.");IntPtr data=GlobalLock(handle);if(data==IntPtr.Zero)throw new IOException("Could not read copied objects.");try{var bytes=new byte[(int)length];Marshal.Copy(data,bytes,0,bytes.Length);return bytes;}finally{GlobalUnlock(handle);}}finally{CloseClipboard();}}
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern uint RegisterClipboardFormat(string format);
 [DllImport("user32.dll")]static extern bool OpenClipboard(IntPtr owner);
 [DllImport("user32.dll")]static extern bool CloseClipboard();
 [DllImport("user32.dll")]static extern IntPtr GetClipboardData(uint format);
 [DllImport("kernel32.dll")]static extern UIntPtr GlobalSize(IntPtr handle);
 [DllImport("kernel32.dll")]static extern IntPtr GlobalLock(IntPtr handle);
 [DllImport("kernel32.dll")]static extern bool GlobalUnlock(IntPtr handle);
}
internal sealed partial class PdfEngine {
 // Copy actual PDF objects and their resources. Text keeps its embedded font and
 // remains text; images retain their original pixels, alpha and transform.
 internal ObjectClipboard031 CopyObjects031(int index,int[] ids,RectangleF bounds){
  RequireCopy031();EnsureEditableGroups();if(ids==null||ids.Length==0)throw new IOException("Select the items to copy.");
  IntPtr page=Page(index),copy=IntPtr.Zero,copyPage=IntPtr.Zero;var suppressed=new List<IntPtr>();string raw=Scratch(),packed=Scratch();
  try{
   var selected=new HashSet<int>(ids);foreach(int id in selected){IntPtr obj=ObjectAt(index,id);int active;Check(Native.FPDFPageObj_GetIsActive(obj,out active)!=0&&active!=0,"An item is no longer available to copy.");}
   // Parsed CAD glyphs can share marked-content containers. Adding temporary
   // selection marks to them can also mark unselected glyphs. Active flags are
   // per-object: isolate only for serialization and restore in the same worker turn.
   try{for(int n=0;n<Native.FPDFPage_CountObjects(page);n++){if(selected.Contains(n))continue;IntPtr obj=Native.FPDFPage_GetObject(page,n);int active;if(Native.FPDFPageObj_GetIsActive(obj,out active)!=0&&active!=0){suppressed.Add(obj);Check(Native.FPDFPageObj_SetIsActive(obj,0)!=0,"Could not isolate the selection.");}}
    Generate(index);copy=Native.FPDF_CreateNewDocument();Check(copy!=IntPtr.Zero&&Native.FPDF_ImportPagesByIndex(copy,document,new[]{index},1,0)!=0,"Could not copy the selected objects.");copyPage=Native.FPDF_LoadPage(copy,0);Check(copyPage!=IntPtr.Zero,"Could not prepare copied objects.");
   }finally{foreach(var obj in suppressed)Native.FPDFPageObj_SetIsActive(obj,1);suppressed.Clear();Generate(index);}
   Check(Native.FPDFPage_CountObjects(copyPage)>0,"Nothing was copied.");for(int n=Native.FPDFPage_GetAnnotCount(copyPage)-1;n>=0;n--)Native.FPDFPage_RemoveAnnot(copyPage,n);
   Check(Native.FPDFPage_GenerateContent(copyPage)!=0,"Could not prepare copied content.");WriteDocument(copy,raw);
   // Drop unused page resources, so unrelated images/fonts do not travel with a selection.
   PackClipboardFonts031(raw,packed);
   var data=File.ReadAllBytes(packed);if(data.Length>128*1024*1024-64)throw new IOException("This selection is too large for the clipboard. Copy fewer items at once.");
   return new ObjectClipboard031{Pdf=data,PageSize=Sizes[index],Bounds=bounds};
  }finally{foreach(var obj in suppressed)Native.FPDFPageObj_SetIsActive(obj,1);if(copyPage!=IntPtr.Zero)Native.FPDF_ClosePage(copyPage);if(copy!=IntPtr.Zero)Native.FPDF_CloseDocument(copy);ReleaseScratch(raw);ReleaseScratch(packed);}
 }
 // PDFium's writer identifies simple fonts by the base name without the subset
 // prefix. Two documents may both use AAAAAB+Arial but encode different glyphs.
 // Give copied embedded fonts a unique identity before they enter another PDF.
 static void PackClipboardFonts031(string source,string target){
  var json=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=int.MaxValue,RecursionLimit=256};
  var root=json.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(NestedText030.Capture(source,"--json=2","--json-key=qpdf","--json-stream-data=none")));
  var q=((System.Collections.IEnumerable)root["qpdf"]).Cast<object>().ToArray();var all=(Dictionary<string,object>)q[1];var updates=new Dictionary<string,object>();int next=Convert.ToInt32(((Dictionary<string,object>)q[0])["maxobjectid"])+1;string suffix="_VinsClip"+Guid.NewGuid().ToString("N");
  Func<object,Dictionary<string,object>> resolve=delegate(object value){string reference=value as string;object found;if(reference!=null&&all.TryGetValue("obj:"+reference,out found))value=GetClipboardValue031((Dictionary<string,object>)found,"value");return value as Dictionary<string,object>;};
  var renamed=new HashSet<string>();
  foreach(var pair in all){var entry=pair.Value as Dictionary<string,object>;var font=entry==null?null:resolve(GetClipboardValue031(entry,"value"));if(font==null||GetClipboardValue031(font,"/Type") as string!="/Font"||!(GetClipboardValue031(font,"/BaseFont") is string))continue;
   var descriptor=resolve(GetClipboardValue031(font,"/FontDescriptor"));if(descriptor==null||GetClipboardValue031(descriptor,"/FontFile")==null&&GetClipboardValue031(descriptor,"/FontFile2")==null&&GetClipboardValue031(descriptor,"/FontFile3")==null)continue;
   var copy=new Dictionary<string,object>(font);string name=(string)font["/BaseFont"]+suffix;copy["/BaseFont"]=name;var fd=new Dictionary<string,object>(descriptor);fd["/FontName"]=name;string id=next+++" 0 R";copy["/FontDescriptor"]=id;updates[pair.Key]=new Dictionary<string,object>{{"value",copy}};updates["obj:"+id]=new Dictionary<string,object>{{"value",fd}};renamed.Add(pair.Key.Substring(4));
  }
  foreach(var pair in all){var entry=pair.Value as Dictionary<string,object>;var font=entry==null?null:resolve(GetClipboardValue031(entry,"value"));if(font==null||GetClipboardValue031(font,"/Subtype") as string!="/Type0"||!(GetClipboardValue031(font,"/BaseFont") is string))continue;var children=GetClipboardValue031(font,"/DescendantFonts") as System.Collections.IEnumerable;if(children==null||!children.Cast<object>().OfType<string>().Any(renamed.Contains))continue;var copy=new Dictionary<string,object>(font);copy["/BaseFont"]=(string)font["/BaseFont"]+suffix;updates[pair.Key]=new Dictionary<string,object>{{"value",copy}};}
  string update=target+".json";try{if(updates.Count>0){File.WriteAllText(update,json.Serialize(new Dictionary<string,object>{{"qpdf",new object[]{new Dictionary<string,object>{{"jsonversion",2}},updates}}}),new UTF8Encoding(false));PdfTools.Run(source,"--update-from-json="+update,"--remove-unreferenced-resources=yes","--object-streams=generate","--stream-data=preserve","--decode-level=none",target);}else PdfTools.Run(source,"--remove-unreferenced-resources=yes","--object-streams=generate","--stream-data=preserve","--decode-level=none",target);}finally{if(File.Exists(update))File.Delete(update);}
 }
 static object GetClipboardValue031(Dictionary<string,object> dictionary,string key){object result;return dictionary.TryGetValue(key,out result)?result:null;}
 static string MarkName031(IntPtr mark){uint n;if(Native.FPDFPageObjMark_GetName(mark,IntPtr.Zero,0,out n)==0||n<2||n>2000000)return "";IntPtr b=Marshal.AllocHGlobal((int)n);try{Native.FPDFPageObjMark_GetName(mark,b,n,out n);return Marshal.PtrToStringUni(b)??"";}finally{Marshal.FreeHGlobal(b);}}
 static string MarkString031(IntPtr mark,string key){uint n;if(Native.FPDFPageObjMark_GetParamStringValue(mark,key,IntPtr.Zero,0,out n)==0||n<2||n>16000000)return null;IntPtr b=Marshal.AllocHGlobal((int)n);try{return Native.FPDFPageObjMark_GetParamStringValue(mark,key,b,n,out n)!=0?Marshal.PtrToStringUni(b):null;}finally{Marshal.FreeHGlobal(b);}}
 void RemapCopyMarks031(IntPtr obj,Dictionary<string,string> names){
  for(int i=Native.FPDFPageObj_CountMarks(obj)-1;i>=0;i--){IntPtr mark=Native.FPDFPageObj_GetMark(obj,(uint)i);string old=MarkName031(mark),prefix=null,key=old;if(old.StartsWith("VinsPDF.Block."))prefix="VinsPDF.Block.";else if(old.StartsWith("VinsPDF.Line."))prefix="VinsPDF.Line.";else if(old.StartsWith("VinsPDF.Decoration.")){prefix="VinsPDF.Line.";key=old.Substring("VinsPDF.Decoration.".Length);}if(prefix==null)continue;
   string next;if(!names.TryGetValue(key,out next)){next=prefix+Guid.NewGuid().ToString("N");names[key]=next;names[next]=next;}if(old.StartsWith("VinsPDF.Decoration."))next="VinsPDF.Decoration."+next;if(old==next)continue;
   string fragment=MarkString031(mark,"FragmentText");Check(Native.FPDFPageObj_RemoveMark(obj,mark)!=0,"Could not separate the pasted text block.");IntPtr added=Native.FPDFPageObj_AddMark(obj,next);Check(added!=IntPtr.Zero,"Could not retain pasted text grouping.");if(fragment!=null)Check(Native.FPDFPageObjMark_SetStringParam(document,obj,added,"FragmentText",fragment)!=0,"Could not retain pasted text.");
  }
 }
 internal int[] PasteObjects031(int index,ObjectClipboard031 data,PointF topLeft){
  EnsureEditableGroups();if(data==null||data.Pdf==null)throw new IOException("There are no copied objects to paste.");
  IntPtr source=IntPtr.Zero,imported=IntPtr.Zero,target=Page(index);GCHandle memory=GCHandle.Alloc(data.Pdf,GCHandleType.Pinned);int temporaryPage=Count;bool appended=false;var objects=new List<IntPtr>();var ids=new List<int>();
  try{
   source=Native.FPDF_LoadMemDocument64(memory.AddrOfPinnedObject(),new UIntPtr((uint)data.Pdf.Length),null);Check(source!=IntPtr.Zero&&Native.FPDF_GetPageCount(source)==1,"The copied PDF cannot be opened.");Check(Native.FPDF_ImportPagesByIndex(document,source,new[]{0},1,temporaryPage)!=0,"Could not paste copied objects.");appended=true;imported=Native.FPDF_LoadPage(document,temporaryPage);Check(imported!=IntPtr.Zero,"Could not load pasted objects.");
   Func<PointF,PointF> map=delegate(PointF pt){PointF display=ToDisplay(imported,pt.X,pt.Y);return ToPdf(target,topLeft.X+(display.X-data.Bounds.X)*data.PageSize.Width/Sizes[index].Width,topLeft.Y+(display.Y-data.Bounds.Y)*data.PageSize.Height/Sizes[index].Height);};
   PointF origin=map(PointF.Empty),x=map(new PointF(100,0)),y=map(new PointF(0,100));double a=(x.X-origin.X)/100,b=(x.Y-origin.Y)/100,c=(y.X-origin.X)/100,d=(y.Y-origin.Y)/100;var names=new Dictionary<string,string>();
   while(Native.FPDFPage_CountObjects(imported)>0){IntPtr obj=Native.FPDFPage_GetObject(imported,0);RemapCopyMarks031(obj,names);Native.FPDFPageObj_Transform(obj,a,b,c,d,origin.X,origin.Y);Native.FPDFPageObj_TransformClipPath(obj,a,b,c,d,origin.X,origin.Y);Check(Native.FPDFPage_RemoveObject(imported,obj)!=0,"Could not transfer pasted object.");
    try{Native.FPDFPageObj_SetIsActive(obj,0);int id=Native.FPDFPage_CountObjects(target);Native.FPDFPage_InsertObject(target,obj);objects.Add(obj);ids.Add(id);}catch{Native.FPDFPageObj_Destroy(obj);throw;}
   }
   Check(objects.Count>0,"No editable objects were copied.");Commit(index,delegate{foreach(var obj in objects)Native.FPDFPageObj_SetIsActive(obj,0);},delegate{foreach(var obj in objects)Native.FPDFPageObj_SetIsActive(obj,1);});return ids.ToArray();
  }catch{foreach(var obj in objects)Native.FPDFPageObj_SetIsActive(obj,0);throw;}
  finally{if(imported!=IntPtr.Zero)Native.FPDF_ClosePage(imported);if(appended)Native.FPDFPage_Delete(document,temporaryPage);if(source!=IntPtr.Zero)Native.FPDF_CloseDocument(source);memory.Free();}
 }
}
internal sealed partial class MainForm {
 ContextMenuStrip objectClipboardMenu;PointF? clipboardPastePoint;string lastClipboardKey;int repeatedPaste;
 void InstallClipboard031(){
  var viewerMenu=canvas.ContextMenuStrip;objectClipboardMenu=new ContextMenuStrip{Renderer=new DarkRenderer(),BackColor=Color.Black,ForeColor=Color.Gainsboro};
  var copy=(ToolStripMenuItem)objectClipboardMenu.Items.Add("Copy",null,delegate{CopySelection031(false);});copy.ShortcutKeyDisplayString="Ctrl+C";var cut=(ToolStripMenuItem)objectClipboardMenu.Items.Add("Cut",null,delegate{CopySelection031(true);});cut.ShortcutKeyDisplayString="Ctrl+X";var paste=(ToolStripMenuItem)objectClipboardMenu.Items.Add("Paste",null,delegate{PasteSelection031(clipboardPastePoint);});paste.ShortcutKeyDisplayString="Ctrl+V";
  objectClipboardMenu.Items.Add(new ToolStripSeparator());objectClipboardMenu.Items.Add("Delete selection",null,delegate{DeleteSelection();});
  objectClipboardMenu.Opening+=delegate(object s,System.ComponentModel.CancelEventArgs e){e.Cancel=!canvas.Editing||editBusy||preparingEditor||inlineText!=null;var chosen=canvas.CombinedSelection();copy.Enabled=cut.Enabled=chosen!=null&&!chosen.Locked;paste.Enabled=HasClipboard031();};
  canvas.MouseDown+=delegate(object s,MouseEventArgs e){if(e.Button!=MouseButtons.Right)return;clipboardPastePoint=canvas.Normalized(e.Location);canvas.ContextMenuStrip=canvas.Editing?objectClipboardMenu:viewerMenu;};
  Disposed+=delegate{objectClipboardMenu.Dispose();};
 }
 static bool HasClipboard031(){try{return Clipboard.ContainsData(ObjectClipboard031.Format)||Clipboard.ContainsText()||Clipboard.ContainsImage();}catch(ExternalException){return false;}}
 static bool TextEntryFocused031(Control control){if(control==null)return false;if(control.ContainsFocus&&(control is TextBoxBase||control is ComboBox||control is UpDownBase))return true;foreach(Control child in control.Controls)if(child.ContainsFocus&&TextEntryFocused031(child))return true;return false;}
 bool ClipboardShortcut031(Keys key){if(inlineText!=null||!canvas.Editing||TextEntryFocused031(Form.ActiveForm))return false;if(key==(Keys.Control|Keys.C)){CopySelection031(false);return true;}if(key==(Keys.Control|Keys.X)){CopySelection031(true);return true;}if(key==(Keys.Control|Keys.V)){PasteSelection031(null);return true;}return false;}
 void CopySelection031(bool cut){
  if(sizes==null||!canvas.Editing||editBusy||preparingEditor||inlineText!=null)return;var chosen=canvas.CombinedSelection();if(chosen==null||chosen.Locked)return;
  int[] ids=chosen.Ids;RectangleF bounds=chosen.Bounds;string plain=chosen.Text??"";int index=pageIndex,token=generation;editBusy=true;UpdateEditorTools();status.Text=cut?"Cutting selection…":"Copying selection…";
  worker.Command(delegate(PdfEngine engine){try{var copied=engine.CopyObjects031(index,ids,bounds);Post(delegate{if(token!=generation)return;editBusy=false;UpdateEditorTools();try{var data=new DataObject();data.SetData(ObjectClipboard031.Format,false,new MemoryStream(copied.Encode(),false));data.SetData("Portable Document Format",false,new MemoryStream(copied.Pdf,false));if(plain.Length>0)data.SetText(plain,TextDataFormat.UnicodeText);Clipboard.SetDataObject(data,true,4,30);if(cut)ApplyEdit(delegate(PdfEngine e){e.DeleteObjects(index,ids);return -1;});else status.Text="Selection copied · Ctrl+V pastes editable objects";}catch(ExternalException){status.Text="Clipboard is busy. Try copying again.";}},null);}catch(Exception ex){string message=ex.Message;Post(delegate{if(token!=generation)return;editBusy=false;UpdateEditorTools();status.Text="Could not copy selection: "+message;},null);}});
 }
 void PasteSelection031(PointF? requested){
  if(sizes==null||!canvas.Editing||editBusy||preparingEditor||inlineText!=null)return;
  PointF centre=canvas.Normalized(new Point(canvas.Width/2,canvas.Height/2));PointF anchor=requested??new PointF(Math.Max(.03f,Math.Min(.9f,centre.X-.1f)),Math.Max(.03f,Math.Min(.9f,centre.Y-.05f)));
  try{
   if(Clipboard.ContainsData(ObjectClipboard031.Format)){var bytes=ObjectClipboard031.ReadSystemBytes();var data=ObjectClipboard031.Decode(bytes);if(!requested.HasValue){string key;using(var hash=System.Security.Cryptography.SHA256.Create())key=Convert.ToBase64String(hash.ComputeHash(bytes));if(key!=lastClipboardKey){lastClipboardKey=key;repeatedPaste=0;}float offset=(repeatedPaste++%8)*12;float width=data.Bounds.Width*data.PageSize.Width/sizes[pageIndex].Width,height=data.Bounds.Height*data.PageSize.Height/sizes[pageIndex].Height;anchor=new PointF(Math.Max(.02f,Math.Min(.98f-width,centre.X-width/2+offset/sizes[pageIndex].Width)),Math.Max(.02f,Math.Min(.98f-height,centre.Y-height/2+offset/sizes[pageIndex].Height)));}int[] pasted=null;int page=pageIndex,token=generation;ApplyEdit(delegate(PdfEngine e){pasted=e.PasteObjects031(page,data,anchor);return pasted[0];});worker.Command(delegate(PdfEngine e){Post(delegate{if(token==generation&&page==pageIndex&&pasted!=null)canvas.SelectMembers(pasted);},null);});return;}
   if(Clipboard.ContainsImage()){using(var image=Clipboard.GetImage()){if(image==null)return;string path=Path.Combine(Path.GetTempPath(),"VinsPDF-paste-"+Guid.NewGuid().ToString("N")+".png");image.Save(path,System.Drawing.Imaging.ImageFormat.Png);float width=Math.Min(.4f,Math.Max(.05f,image.Width*72f/96/sizes[pageIndex].Width)),height=width*sizes[pageIndex].Width*image.Height/image.Width/sizes[pageIndex].Height;if(height>.6f){width*=.6f/height;height=.6f;}var rect=new RectangleF(anchor.X,anchor.Y,width,height);int page=pageIndex;ApplyEdit(delegate(PdfEngine e){try{return e.PutImage(page,path,rect);}finally{try{File.Delete(path);}catch(IOException){}}});}return;}
   if(Clipboard.ContainsText()){string text=Clipboard.GetText(TextDataFormat.UnicodeText);if(string.IsNullOrWhiteSpace(text))return;TextStyle style=textStyle.Copy();style.BlockKey=null;style.Wrap=true;style.BoxWidth=Math.Min(280,sizes[pageIndex].Width*(1-anchor.X));style.ListKind=0;int page=pageIndex;ApplyEdit(delegate(PdfEngine e){return e.PutRichTextBlock(page,new int[0],new List<TextRun>{new TextRun{Text=text,Style=style}},style,new PointF(anchor.X,anchor.Y+style.Size/sizes[page].Height));});}
  }catch(Exception ex){status.Text="Could not paste: "+ex.Message;}
 }
}
internal static partial class Native {
 [DllImport("pdfium.dll")]internal static extern int FPDFPage_RemoveObject(IntPtr page,IntPtr obj);
 [DllImport("pdfium.dll")]internal static extern void FPDFPage_Delete(IntPtr document,int pageIndex);
 [DllImport("pdfium.dll")]internal static extern IntPtr FPDF_LoadMemDocument64(IntPtr data,UIntPtr length,byte[] password);
 [DllImport("pdfium.dll")]internal static extern void FPDFPageObj_TransformClipPath(IntPtr obj,double a,double b,double c,double d,double e,double f);
}
}
