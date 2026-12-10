using System.Windows.Forms;
namespace VinsPDF {
internal sealed partial class TabWindow {
 internal bool IsActiveDocument031(MainForm document){return active==document;}
}
internal sealed partial class MainForm {
 internal void FocusDocument031(){
  if(closing||IsDisposed||Disposing||!Visible)return;
  var host=TopLevelControl as TabWindow;if(host!=null&&!host.IsActiveDocument031(this))return;
  if(inlineText!=null&&inlineText.CanFocus)inlineText.Focus();else if(canvas.CanFocus)canvas.Focus();
 }
 // Top-row tab/Home/Tools buttons belong to TabWindow rather than this child
 // form. Forward only document commands: text-entry copy/cut/paste and native
 // text undo continue to be processed by their focused control.
 internal bool ShellCommand031(Keys key){
  if(closing||IsDisposed||Disposing)return false;
  if(key==(Keys.Control|Keys.E)||key==(Keys.Control|Keys.S)||key==(Keys.Control|Keys.Shift|Keys.S)||key==(Keys.Control|Keys.W)||key==(Keys.Control|Keys.D0)||key==(Keys.Control|Keys.D1)||key==(Keys.Control|Keys.D2)||key==Keys.F9)return EditorShortcut(key);
  if(!ContainsFocus&&(key==(Keys.Control|Keys.Z)||key==(Keys.Control|Keys.Y)))return EditorShortcut(key);
  return false;
 }
}
}
