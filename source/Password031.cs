using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
namespace VinsPDF {
internal sealed class PermissionTextBox031 : RichTextBox {
 internal bool AllowCopy031=true;
 protected override bool ProcessCmdKey(ref Message message,Keys key){if(!AllowCopy031&&(key==(Keys.Control|Keys.C)||key==(Keys.Control|Keys.X)||key==(Keys.Control|Keys.Insert)||key==(Keys.Shift|Keys.Delete)))return true;return base.ProcessCmdKey(ref message,key);}
 protected override void WndProc(ref Message message){if(!AllowCopy031&&(message.Msg==0x300||message.Msg==0x301)){message.Result=IntPtr.Zero;return;}base.WndProc(ref message);}
}
internal sealed class PdfPasswordException031 : IOException {internal PdfPasswordException031():base("A password is required to open this PDF.") {}}
internal sealed class PdfPasswordDialog031 : StyledDialog {
 internal readonly TextBox Password=new TextBox{UseSystemPasswordChar=true,BorderStyle=BorderStyle.FixedSingle,BackColor=Color.FromArgb(27,32,37),ForeColor=Color.White,MaxLength=1024};
 internal PdfPasswordDialog031(string name,bool retry):base("Open protected PDF",390,205){
  var panel=new Panel{Dock=DockStyle.Fill};Controls.Add(panel);panel.Controls.Add(new Label{Text=name,AutoEllipsis=true,Left=14,Top=12,Width=360,Height=24,ForeColor=Color.Gainsboro});
  panel.Controls.Add(new Label{Text=retry?"That password did not work. Try again.":"Enter the password for this document.",Left=14,Top=42,Width=360,Height=22,ForeColor=retry?Color.FromArgb(255,174,144):Color.Silver});
  Password.SetBounds(14,70,360,26);panel.Controls.Add(Password);var cancel=ActionButton("Cancel",delegate{DialogResult=DialogResult.Cancel;});cancel.SetBounds(146,116,108,30);var open=ActionButton("Open",delegate{DialogResult=DialogResult.OK;});open.SetBounds(266,116,108,30);panel.Controls.AddRange(new Control[]{cancel,open});AcceptButton=open;CancelButton=cancel;Ready();Shown+=delegate{Password.Focus();};FormClosed+=delegate{Password.Clear();};
 }
}
internal static class QpdfPassword031 {
 internal static byte[] Capture(string password,params string[] args){
  if(password==null)return NestedText030.Capture(args);
  if(password.IndexOfAny(new[]{'\r','\n','\0'})>=0)throw new IOException("This password format is not supported by PDF editing tools.");
  string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qpdf","qpdf.exe");var arguments=new[]{"--password-file=-"}.Concat(args);
  var info=new ProcessStartInfo(exe,string.Join(" ",arguments.Select(PdfTools.Quote))){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
  bool held=Monitor.IsEntered(PdfEngine.NativeGate);if(held)Monitor.Exit(PdfEngine.NativeGate);
  try{using(var process=Process.Start(info))using(var buffer=new MemoryStream()){
   var errors=process.StandardError.ReadToEndAsync();var output=process.StandardOutput.BaseStream.CopyToAsync(buffer);byte[] secret=Encoding.UTF8.GetBytes(password+"\n");try{process.StandardInput.BaseStream.Write(secret,0,secret.Length);process.StandardInput.Close();}finally{Array.Clear(secret,0,secret.Length);}
   if(!process.WaitForExit(300000)){process.Kill();throw new IOException("Preparing this protected PDF took too long.");}output.Wait();string ignored=errors.Result;if(process.ExitCode!=0&&process.ExitCode!=3)throw new IOException("Could not process this protected PDF. Check its password and document permissions.");return buffer.ToArray();
  }}finally{if(held)Monitor.Enter(PdfEngine.NativeGate);}
 }
 internal static void Run(string password,params string[] args){if(password==null)PdfTools.Run(args);else Capture(password,args);}
}
internal sealed partial class PdfEngine {
 byte[] password031;uint permissions031=uint.MaxValue;bool protected031;
 internal bool IsProtected031 {get{return protected031;}}
 internal bool CanModify031 {get{return (permissions031&8)!=0;}}
 internal bool CanCopy031 {get{return (permissions031&16)!=0;}}
 internal bool CanPrint031 {get{return (permissions031&4)!=0;}}
 internal bool CanPrintQuality031 {get{return (permissions031&2048)!=0;}}
 internal string PasswordText031(){return password031==null?null:Encoding.UTF8.GetString(password031);}
 void ClearPassword031(){if(password031!=null)Array.Clear(password031,0,password031.Length);password031=null;permissions031=uint.MaxValue;protected031=false;}
 internal void RequireAssemble031(){if(!CanModify031&&(permissions031&1024)==0)throw new IOException("Rearranging or extracting pages is restricted by this PDF. Open it with its owner password to organise pages.");}
 internal void RequireModify031(){if(!CanModify031)throw new IOException("Editing is restricted by this PDF. Open it with its owner password to edit.");}
 internal void RequireCopy031(){if(!CanCopy031)throw new IOException("Copying is restricted by this PDF. Open it with its owner password to copy content.");}
 internal void RequirePrint031(){if(!CanPrint031)throw new IOException("Printing is restricted by this PDF. Open it with its owner password to print.");}
 // Use the protected source as the security template, replacing its page tree.
 // qpdf retains the original encryption key, both passwords and permissions.
 void WriteProtectedDocument031(IntPtr content,string target){
  if(!IsProtected031){WriteDocument(content,target);return;}
  string raw=Scratch(),security=Scratch(),result=Scratch();
  try{WriteDocument(content,raw);ExportCopy(security);QpdfPassword031.Run(PasswordText031(),security,"--pages",raw,"1-z","--",result);using(var check=new PdfEngine()){check.Open(result,PasswordText031());Check(check.IsProtected031,"Export did not retain PDF protection.");}PdfTools.InstallFile(result,target);}
  finally{ReleaseScratch(raw);ReleaseScratch(security);ReleaseScratch(result);}
 }
}
internal static partial class Native {
 [DllImport("pdfium.dll")]internal static extern uint FPDF_GetDocPermissions(IntPtr document);
 [DllImport("pdfium.dll")]internal static extern int FPDF_GetSecurityHandlerRevision(IntPtr document);
}
internal sealed partial class MainForm {
 bool documentProtected031;bool documentCanEdit031=true,documentCanCopy031=true,documentCanPrint031=true;
 void PromptPassword031(string path,int token,bool retry){
  if(token!=generation||closing||IsDisposed)return;
  using(var dialog=new PdfPasswordDialog031(Path.GetFileName(path),retry)){
   // Capture on the button event, before the dialog clears its input at close.
   string password=null;dialog.FormClosing+=delegate{if(dialog.DialogResult==DialogResult.OK)password=dialog.Password.Text;};
   if(dialog.ShowDialog(TopLevelControl as Form??this)!=DialogResult.OK){if(token==generation){CloseDocument();status.Text="Opening cancelled";}return;}
   if(token==generation)OpenPasswordAttempt031(path,password,token,true);password=null;
  }
 }
 void OpenPasswordAttempt031(string path,string password,int token,bool retry){
  worker.Command(delegate(PdfEngine engine){
   try{if(token!=generation||closing)return;engine.Open(path,password);SizeF[] result=(SizeF[])engine.Sizes.Clone();string[] labels=engine.PageLabels();bool encrypted=engine.IsProtected031,edit=engine.CanModify031,copy=engine.CanCopy031,print=engine.CanPrint031;long ms=openClock.ElapsedMilliseconds;
    Post(delegate{if(token!=generation)return;documentProtected031=encrypted;documentCanEdit031=edit;documentCanCopy031=copy;documentCanPrint031=print;sizes=result;pageLabels=labels;rotations=new int[sizes.Length];pageIndex=0;pages.BeginUpdate();for(int i=0;i<sizes.Length;i++)pages.Items.Add("Page "+PageLabel(i));pages.EndUpdate();pageTotal.Text="/ "+sizes.Length;Text=Path.GetFileName(path)+" — VinsPDF";documentLabel.Text=Path.GetFileName(path)+"    /    "+sizes.Length+" pages    /    "+(new FileInfo(path).Length/1000000.0).ToString("0.0")+" MB";EnableDocument(true);status.Text="Opened in "+ms+" ms · Drawing first page…";Trace("open_ms="+ms);canvas.FitMode="page";Navigate(0);FocusDocument031();},null);
   }catch(PdfPasswordException031){Post(delegate{PromptPassword031(path,token,retry);},null);}
   catch(Exception ex){string message=ex.Message;Post(delegate{if(token!=generation)return;CloseDocument();status.Text=message;DarkMessage.Show(this,message,"Cannot open PDF",MessageBoxButtons.OK,MessageBoxIcon.Warning);},null);}
   finally{password=null;}
  });
 }
}
}
