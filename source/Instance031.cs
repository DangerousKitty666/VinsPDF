using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace VinsPDF {
// All normal launches use one UI process so moving tabs preserves live edits,
// undo history and editor state rather than saving/reopening a temporary PDF.
internal static class Instance031 {
 static Mutex owner;static string pipe;static bool listening;static Control dispatcher;
 static string Name(){using(var sha=SHA256.Create()){string key=Application.ExecutablePath.ToLowerInvariant()+"|"+Environment.UserName+"|"+Process.GetCurrentProcess().SessionId;return "VinsPDF-031-"+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-","").Substring(0,24);}}
 internal static bool TryForward(string path){
  pipe=Name();bool created;owner=new Mutex(true,"Local\\"+pipe,out created);if(created)return false;
  try{using(var client=new NamedPipeClientStream(".",pipe,PipeDirection.InOut,PipeOptions.Asynchronous)){client.Connect(3000);byte[] value=Encoding.UTF8.GetBytes(path==null?"":Path.GetFullPath(path));using(var writer=new BinaryWriter(client,Encoding.UTF8,true)){writer.Write(value.Length);writer.Write(value);writer.Flush();}var answer=new byte[1];if(ReadExact(client,answer,3000)&&answer[0]==1)return true;}}catch(IOException){}catch(TimeoutException){}
  // A startup race or an old hung instance must not discard the requested file.
  owner.Dispose();owner=null;return false;
 }
 static bool ReadExact(Stream stream,byte[] data,int timeout){var clock=Stopwatch.StartNew();int offset=0;try{while(offset<data.Length){int remaining=Math.Max(1,timeout-(int)clock.ElapsedMilliseconds);var read=stream.ReadAsync(data,offset,data.Length-offset);if(!read.Wait(remaining)){stream.Dispose();read.ContinueWith(t=>{var ignored=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);return false;}if(read.Result==0)return false;offset+=read.Result;}return true;}catch(AggregateException){return false;}catch(IOException){return false;}}
 internal static void Listen(TabWindow firstWindow){if(owner==null||listening)return;listening=true;dispatcher=new Control();dispatcher.CreateControl();Application.ApplicationExit+=delegate{dispatcher.Dispose();};var thread=new Thread(delegate(){while(!dispatcher.IsDisposed){try{using(var server=new NamedPipeServerStream(pipe,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous)){server.WaitForConnection();var header=new byte[4];if(!ReadExact(server,header,3000))continue;int length=BitConverter.ToInt32(header,0);if(length<0||length>65536)continue;var data=new byte[length];if(!ReadExact(server,data,3000))continue;string path=Encoding.UTF8.GetString(data);bool valid=path.Length<32768&&(path.Length==0||File.Exists(path));if(valid)dispatcher.BeginInvoke((Action)delegate{if(WindowSession.Current!=null)WindowSession.Current.NewWindow(null,path.Length==0?null:path);});server.WriteByte(valid?(byte)1:(byte)0);server.Flush();}}catch(IOException){}catch(InvalidOperationException){break;}}});thread.Name="VinsPDF window requests";thread.IsBackground=true;thread.Start();}
}
}
