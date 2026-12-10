using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace VinsPDF {
internal sealed class BlankDocumentDialog031 : StyledDialog {
 readonly ComboBox paper,orientation;readonly NumericUpDown pages;
 internal SizeF PageSize {get{SizeF size=paper.SelectedIndex==1?new SizeF(841.8898f,1190.551f):paper.SelectedIndex==2?new SizeF(612,792):new SizeF(595.2756f,841.8898f);return orientation.SelectedIndex==1?new SizeF(size.Height,size.Width):size;}}
 internal int PageCount {get{return (int)pages.Value;}}
 public BlankDocumentDialog031():base("New blank document",330,230){
  var panel=new Panel{Dock=DockStyle.Fill,Padding=new Padding(14)};Controls.Add(panel);
  panel.Controls.Add(new Label{Text="Paper",Left=14,Top=18,Width=85,ForeColor=Color.Gainsboro});
  paper=Choice(panel,new[]{"A4 · 210 × 297 mm","A3 · 297 × 420 mm","Letter · 8.5 × 11 in"},105,14,195);
  panel.Controls.Add(new Label{Text="Orientation",Left=14,Top=54,Width=85,ForeColor=Color.Gainsboro});orientation=Choice(panel,new[]{"Portrait","Landscape"},105,50,195);
  panel.Controls.Add(new Label{Text="Pages",Left=14,Top=90,Width=85,ForeColor=Color.Gainsboro});pages=new NumericUpDown{Left=105,Top=86,Width=75,Minimum=1,Maximum=100,Value=1,BackColor=Color.FromArgb(28,32,36),ForeColor=Color.White};panel.Controls.Add(pages);
  var cancel=ActionButton("Cancel",delegate{DialogResult=DialogResult.Cancel;});cancel.SetBounds(76,136,108,30);var create=ActionButton("Create",delegate{DialogResult=DialogResult.OK;});create.SetBounds(192,136,108,30);panel.Controls.AddRange(new Control[]{cancel,create});AcceptButton=create;CancelButton=cancel;Ready();
 }
 static ComboBox Choice(Control parent,string[] values,int x,int y,int width){var box=new DarkComboBox{Left=x,Top=y,Width=width,DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Color.FromArgb(28,32,36),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};box.Items.AddRange(values);box.SelectedIndex=0;parent.Controls.Add(box);return box;}
}
internal sealed partial class PdfEngine {
 public void CreateBlank(SizeF size,int count){
  if(size.Width<10||size.Height<10||size.Width>14400||size.Height>14400||count<1||count>100)throw new ArgumentException("Choose a valid page size and between 1 and 100 pages.");
  Close();openedFile=null;groupsPrepared=true;document=Native.FPDF_CreateNewDocument();Check(document!=IntPtr.Zero,"Could not create a blank document.");
  try{Sizes=Enumerable.Repeat(size,count).ToArray();for(int i=0;i<count;i++){IntPtr page=Native.FPDFPage_New(document,i,size.Width,size.Height);Check(page!=IntPtr.Zero,"Could not add a blank page.");try{Check(Native.FPDFPage_GenerateContent(page)!=0,"Could not initialise a blank page.");}finally{Native.FPDF_ClosePage(page);}}}catch{Close();throw;}
 }
}
internal sealed partial class MainForm {
 static int blankNumber;
 internal void NewBlankDocument(){var host=TopLevelControl as TabWindow;if(host!=null){host.NewBlank();return;}using(var dialog=new BlankDocumentDialog031())if(dialog.ShowDialog(this)==DialogResult.OK)CreateBlank(dialog.PageSize,dialog.PageCount);}
 internal void CreateBlank(SizeF size,int count){
  if(!ConfirmDiscard())return;CloseDocument();int token=generation;
  do{currentPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Untitled "+(++blankNumber)+".pdf");}while(File.Exists(currentPath));savedOnce=false;dirty=true;UpdateDocumentTitle();status.Text="Creating blank document…";
  worker.Command(delegate(PdfEngine engine){try{engine.CreateBlank(size,count);var result=(SizeF[])engine.Sizes.Clone();Post(delegate{
   if(token!=generation)return;sizes=result;pageLabels=Enumerable.Range(1,count).Select(n=>n.ToString()).ToArray();rotations=new int[count];pageIndex=0;pages.BeginUpdate();for(int i=0;i<count;i++)pages.Items.Add("Page "+(i+1));pages.EndUpdate();pageTotal.Text="/ "+count;documentLabel.Text=Path.GetFileName(currentPath)+" · "+count+" blank page"+(count==1?"":"s");EnableDocument(true);canvas.FitMode="page";Navigate(0);UpdateDocumentTitle();
  },null);}catch(Exception ex){string message=ex.Message;Post(delegate{if(token!=generation)return;CloseDocument();DarkMessage.Show(this,message,"Could not create document");},null);}});
 }
}
internal sealed partial class TabWindow {
 internal void NewBlank(){using(var dialog=new BlankDocumentDialog031())if(dialog.ShowDialog(this)==DialogResult.OK)NewBlank(dialog.PageSize,dialog.PageCount);}
 internal MainForm NewBlank(SizeF size,int count){var document=new MainForm(null);Attach(document);document.CreateBlank(size,count);return document;}
}
}
