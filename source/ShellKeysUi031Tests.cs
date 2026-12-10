using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace VinsPDF {
internal sealed partial class TabWindow {
 internal bool TestShellKey031(Keys key,bool tabFocus){if(tabFocus){Activate();buttons[active].Focus();}Message message=Message.Create(Handle,0x100,IntPtr.Zero,IntPtr.Zero);return ProcessCmdKey(ref message,key);}
}
internal sealed partial class MainForm {
 string shell031Text;MainForm shell031Home,shell031Opened;
 internal bool ShellKeysUi031Step(ref int stage,TabWindow shell,string directory){
  if(stage==0){Version030Tests.Check(shell.TestShellKey031(Keys.Control|Keys.E,true),"Shell did not route Ctrl+E");stage++;return false;}
  if(stage==1){if(preparingEditor)return false;Version030Tests.Check(canvas.Editing,"Ctrl+E with a document tab focused did not open editing");Version030Tests.Check(SaveBeforeClose(Path.Combine(directory,"shortcut-save.pdf")),"Shortcut test copy could not save");stage++;return false;}
  if(stage==2){if(preparingEditor)return false;var list=canvas.Objects.Single(o=>o.Kind==1&&o.Text.StartsWith("1. Inspect drawing"));BeginInline(list);inlineText.Select(inlineText.TextLength,0);inlineText.SelectedText=" - saved by shortcut";shell031Text=inlineText.Text;
   Version030Tests.Check(!ShellCommand031(Keys.Control|Keys.C)&&!ShellCommand031(Keys.Control|Keys.X)&&!ShellCommand031(Keys.Control|Keys.V),"Shell captured native text clipboard commands");
   inlineText.Focus();Version030Tests.Check(!ShellCommand031(Keys.Control|Keys.Z),"Shell captured focused text undo");
   Version030Tests.Check(shell.TestShellKey031(Keys.Control|Keys.S,false),"Shell did not route Ctrl+S while text has focus");stage++;return false;
  }
  if(stage==3){if(editBusy||preparingEditor)return false;Version030Tests.Check(!dirty&&inlineText==null,"Ctrl+S did not finish and save pending text");using(var e=new PdfEngine()){e.Open(Path.Combine(directory,"shortcut-save.pdf"));Version030Tests.Check(Frame031Tests.Group(e,0).Any(o=>o.Text==shell031Text),"Ctrl+S lost pending inline text on reopen");}
   Version030Tests.Check(shell.TestShellKey031(Keys.Control|Keys.E,true)&&!canvas.Editing,"Ctrl+E from the tab strip did not leave editing");
   // Exercise the same OpenInTab callback as the Home file picker, leaving
   // the former Home form alive while the new document opens asynchronously.
   shell.Open(null);shell031Home=shell.Documents.Single(d=>d.DocumentPath==null);shell031Home.FocusDocument031();Version030Tests.Check(shell031Home.ContainsFocus,"Home did not receive test focus");
   string fresh=Path.Combine(directory,"opened-from-home.pdf");File.Copy(currentPath,fresh,true);shell031Home.OpenInTab(fresh);shell031Opened=shell.Documents.Single(d=>d!=this&&d!=shell031Home);stage++;return false;
  }
  if(stage==4){if(!shell031Opened.LifecycleReady)return false;Version030Tests.Check(shell031Opened.canvas.Focused&&!shell031Home.ContainsFocus,"Opening from Home left focus in the hidden form");
   Message message=Message.Create(shell031Home.Handle,0x100,IntPtr.Zero,IntPtr.Zero);Version030Tests.Check(shell031Home.ProcessCmdKey(ref message,Keys.Control|Keys.E),"Former Home did not forward document shortcut");stage++;return false;
  }
  if(stage==5){if(!shell031Opened.LifecycleReady)return false;Version030Tests.Check(shell031Opened.canvas.Editing&&!shell031Home.canvas.Editing,"Former Home consumed Ctrl+E instead of the active document");shell031Opened.FocusDocument031();shell031Home.OpenFile(currentPath);stage++;return false;}
  if(stage==6){if(shell031Home.sizes==null)return false;Version030Tests.Check(shell031Opened.ContainsFocus&&!shell031Home.ContainsFocus,"A background document load stole keyboard focus");shell031Opened.LifecycleDiscard();return true;}return false;
 }
}
}
