using System;
using System.Drawing;
using System.IO;
using System.Linq;
namespace VinsPDF {
internal sealed partial class MainForm {
 int wrap031Height;string wrap031Original,wrap031Expanded;
 void CheckWrapVisible031(string step){
  var first=inlineText.GetPositionFromCharIndex(0);var end=inlineText.GetPositionFromCharIndex(inlineText.TextLength);
  File.AppendAllText(Path.Combine(wrap031Directory,"wrap-measurements.txt"),step+": frame="+inlineFrame.Height+" input="+inlineText.ClientSize+" first="+first+" end="+end+" caret="+inlineText.SelectionStart+Environment.NewLine);
  Version030Tests.Check(first.Y>=0,step+": first line is scrolled out of the fitted editor");
  Version030Tests.Check(end.Y+inlineText.Font.GetHeight()<=inlineText.ClientSize.Height+2,step+": final line is clipped");
 }
 string wrap031Directory;
 internal bool WrapTextUi031Step(ref int stage,string directory){
  if(stage==0){wrap031Directory=directory;ToggleEditing();stage++;return false;}
  if(stage==1){if(preparingEditor||canvas.Objects.Count==0)return false;var list=canvas.Objects.Single(o=>o.Kind==1&&o.Text.StartsWith("1. Inspect drawing"));BeginInline(list);wrap031Original=inlineText.Text;wrap031Height=inlineFrame.Height;
   inlineText.Select(inlineText.TextLength,0);inlineText.SelectedText=" - checked with the revised drawing and additional notes";wrap031Expanded=inlineText.Text;inlineText.ScrollToCaret();int caret=inlineText.SelectionStart;LayoutInline();
   Version030Tests.Check(inlineFrame.Height>wrap031Height+5,"Wrapping a list did not grow the inline editor");Version030Tests.Check(inlineText.SelectionStart==caret,"Fitting the editor moved the caret");CheckWrapVisible031("expanded");Version028Tests.Capture(inlineFrame,Path.Combine(directory,"wrapped-list.png"));stage++;return false;
  }
  if(stage==2){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;
   // Force native Rich Edit to scroll well beyond its original viewport. A
   // subsequent short edit must discard that obsolete vertical scroll offset.
   inlineText.SelectAll();inlineText.SelectedText=string.Join("\n",Enumerable.Range(1,120).Select(n=>n+". Long list line"));inlineText.Select(inlineText.TextLength,0);inlineText.ScrollToCaret();LayoutInline();
   Version030Tests.Check(inlineText.ScrollBars==System.Windows.Forms.RichTextBoxScrollBars.Vertical,"Long text did not retain scrolling within the viewport");
   inlineText.SelectAll();inlineText.SelectedText=wrap031Expanded;inlineText.Select(inlineText.TextLength,0);inlineText.ScrollToCaret();int caret=inlineText.SelectionStart;LayoutInline();CheckWrapVisible031("shrunk after native scrolling");Version030Tests.Check(inlineText.SelectionStart==caret,"Restoring scroll moved the caret");stage++;return false;
  }
  if(stage==3){if(inlineWritePending||inlineAppliedVersion!=inlineVersion)return false;CheckWrapVisible031("after automatic apply");Version030Tests.Check(SaveBeforeClose(Path.Combine(directory,"wrapped-list-saved.pdf")),"Wrapped list could not save");stage++;return false;}
  if(stage==4){if(preparingEditor)return false;Version030Tests.Check(canvas.Objects.Any(o=>o.Text==wrap031Expanded),"Wrapped list did not retain its exact text after saving");return true;}return false;
 }
}
}
