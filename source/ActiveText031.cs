using System;
using System.Collections.Generic;
namespace VinsPDF {
internal sealed partial class PdfEngine {
 // PDFium's text deduplication can compare a new word against inactive undo
 // objects at the same position before filtering those inactive objects out.
 // This made repeated live edits lose unchanged middle words in search/copy,
 // although rendering and a saved/reopened PDF were correct. Displace only
 // inactive text while building the text page, then restore every matrix.
 // Native object order/IDs and undo closures remain untouched.
 IntPtr LoadActiveTextPage031(IntPtr page){
  var displaced=new Dictionary<IntPtr,Native.Matrix>();IntPtr text=IntPtr.Zero;
  try{
   for(int i=0;i<Native.FPDFPage_CountObjects(page);i++){
    IntPtr obj=Native.FPDFPage_GetObject(page,i);int active;Native.Matrix matrix;
    if(Native.FPDFPageObj_GetType(obj)!=1||Native.FPDFPageObj_GetIsActive(obj,out active)==0||active!=0||Native.FPDFPageObj_GetMatrix(obj,out matrix)==0)continue;
    displaced.Add(obj,matrix);matrix.E=1000000+i*64;matrix.F=1000000;
    Check(Native.FPDFPageObj_SetMatrix(obj,ref matrix)!=0,"Could not prepare text selection.");
   }
   text=Native.FPDFText_LoadPage(page);return text;
  }finally{
   bool restored=true;foreach(var pair in displaced){var matrix=pair.Value;if(Native.FPDFPageObj_SetMatrix(pair.Key,ref matrix)==0)restored=false;}
   if(!restored){if(text!=IntPtr.Zero)Native.FPDFText_ClosePage(text);throw new System.IO.IOException("Could not restore text selection geometry.");}
  }
 }
}
}
