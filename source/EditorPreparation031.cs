using System.Drawing;
using System.Windows.Forms;
namespace VinsPDF {
internal sealed partial class MainForm {
 bool preparingEditor;volatile int editorLoadRequest;
 readonly Label editorPreparation=new Label{Text="Preparing editor…",AutoSize=false,Size=new Size(230,32),Location=new Point(12,12),Padding=new Padding(10,0,0,0),TextAlign=ContentAlignment.MiddleLeft,BackColor=Color.FromArgb(27,42,54),ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle,Visible=false};
 void SetPreparingEditor(bool value){
  preparingEditor=value;
  if(editorPreparation.Parent==null)documentArea.Controls.Add(editorPreparation);
  editorPreparation.Visible=value;editorPreparation.BringToFront();
  if(value)status.Text="Preparing editor…";
  UpdateEditorTools();canvas.Invalidate();
 }
 void CancelEditorPreparation(){editorLoadRequest++;if(preparingEditor)SetPreparingEditor(false);}
}
}
