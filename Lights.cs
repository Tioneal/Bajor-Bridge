using System;
using System.Net.Sockets;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
class Lights{
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\BajorRGB");
 static string exe=Path.Combine(root,@"OpenRGB Windows 64-bit\OpenRGB.exe");

 static string flag=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Lighting.disabled");
 static volatile bool enabled=!File.Exists(flag),locked,closed;
 static System.Threading.Timer timer;static int busy,last=-1,loops;
 static volatile string info="Starting lighting";
 static string Str(BinaryReader b){return Encoding.UTF8.GetString(b.ReadBytes(b.ReadUInt16())).TrimEnd('\0');}
 static void Send(BinaryWriter w,int id,int cmd,byte[] data){
 w.Write(0x4247524F);w.Write(id);w.Write(cmd);w.Write(data.Length);w.Write(data);w.Flush();}
 static byte[] Get(BinaryReader r,BinaryWriter w,int id,int cmd){
 Send(w,id,cmd,new byte[0]);if(r.ReadInt32()!=0x4247524F||r.ReadInt32()!=id||r.ReadInt32()!=cmd)throw new IOException();
 int n=r.ReadInt32();if(n<4||n>2000000)throw new IOException();return r.ReadBytes(n);}
 static string Apply(int color){
 string result="";
 using(var t=new TcpClient("127.0.0.1",16742)){
 t.ReceiveTimeout=2500;t.SendTimeout=2000;var stream=t.GetStream();var r=new BinaryReader(stream);var w=new BinaryWriter(stream);
 Send(w,0,40,BitConverter.GetBytes(3));if(r.ReadBytes(20).Length!=20)throw new IOException();int count=BitConverter.ToInt32(Get(r,w,0,0),0);
 for(int i=0;i<Math.Min(32,count);i++){
 Send(w,i,1,BitConverter.GetBytes(3));r.ReadBytes(12);int length=r.ReadInt32();if(length<10||length>2000000)throw new IOException();var bytes=r.ReadBytes(length);var b=new BinaryReader(new MemoryStream(bytes));
 b.ReadInt32();int type=b.ReadInt32();string name=Str(b);
 if(name!="B650M C V3-Y1"&&name!="PRO Gaming Keyboard")continue;
  if(name=="B650M C V3-Y1"&&color>=0){
 var ascii=Encoding.ASCII.GetString(bytes);
 for(int z=0;z<2;z++){
 int at=ascii.IndexOf("D_LED"+(z+1),StringComparison.Ordinal);
 if(at>0&&BitConverter.ToInt32(bytes,at+19)==0&&BitConverter.ToInt32(bytes,at+15)>=30){
 Send(w,i,1000,new byte[]{(byte)z,0,0,0,30,0,0,0});Thread.Sleep(180);}
 }
 Send(w,i,1,BitConverter.GetBytes(3));r.ReadBytes(12);int len=r.ReadInt32();if(len<266||len>2000000)throw new IOException();
 var resized=r.ReadBytes(len);
 if(BitConverter.ToUInt16(resized,len-266)==66){
 Send(w,i,1100,new byte[0]);Thread.Sleep(90);
 var data=new MemoryStream();var output=new BinaryWriter(data);output.Write(270);output.Write((ushort)66);for(int k=0;k<66;k++)output.Write(color);
 Send(w,i,1050,data.ToArray());result+=name+" ";continue;}
 }
 for(int j=0;j<5;j++)Str(b);
 int modes=b.ReadUInt16(),current=b.ReadInt32();
 if(modes>128)throw new IOException();
 for(int m=0;m<modes;m++){
 int start=(int)b.BaseStream.Position;string label=Str(b);
 int[] a=new int[12];for(int k=0;k<12;k++)a[k]=b.ReadInt32();
 int n=b.ReadUInt16();byte[] prior=b.ReadBytes(n*4);
 if(label!="Static")continue;
 Console.WriteLine(name+" active "+current+" static "+m+" "+string.Join(",",a)+" colors "+BitConverter.ToString(prior));
 if(color>=0){
 int size=(int)b.BaseStream.Position-start-n*4+12;
 var ms=new MemoryStream();var p=new BinaryWriter(ms);p.Write(size);p.Write(m);p.Write(bytes,start,size-14);p.Write((ushort)1);p.Write(color);
 Send(w,i,1101,ms.ToArray());}
 result+=name+" ";
 }
 }
 }return result;}
 static Process Run(string path,string args){return Process.Start(new ProcessStartInfo(path,args){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=Path.GetDirectoryName(path)});}
 static int usbColor=-1; static bool displayOK;
 static void Tick(object o){
 if(!enabled||closed||Interlocked.Exchange(ref busy,1)!=0)return;
 try{
 int rgb=Holo.Palette;int color=rgb==0?0:locked?0x481637:((rgb>>16)|(rgb&65280)|((rgb&255)<<16));
  if(last==color&&++loops<5)return;
 if(usbColor!=color||!displayOK){try{displayOK=AlienLight.MonitorColor(color);}catch{displayOK=false;}}
 
 usbColor=color;
 loops=0;
 if(last!=color){
 string hex=((color>>16)|(color&65280)|((color&255)<<16)).ToString("X6");
 string launcher=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"VortxEngine\SignalRgbLauncher.exe");
 if(Process.GetProcessesByName("OpenRGB").Length>0){info="Close OpenRGB for SignalRGB";return;}
 Run(launcher,"--url=signalrgb://effect/apply/Solid%20Color?breathe=false&color=%23"+hex+"&-silentlaunch-").Dispose();
 last=color;info="SignalRGB"; }
 }catch{info="SignalRGB unavailable";last=usbColor;} finally{Interlocked.Exchange(ref busy,0);}}
 public static string State{get{return enabled?info+(displayOK?" + AlienFX":""):"Paused";}} public static void Reset(){last=-1;usbColor=-1;}
 public static void Lock(bool value){locked=value;Reset();}
 public static void Close(){closed=true;timer.Dispose();}
 public static void Setup(ToolStripMenuItem group){
 var item=new ToolStripMenuItem("Sync RGB with Bridge"){Checked=enabled,CheckOnClick=true};
 item.Click+=(s,e)=>{enabled=item.Checked;Reset();try{if(enabled)File.Delete(flag);else File.WriteAllText(flag,"off");}catch{}};
 group.DropDownItems.Add(item);var note=group.DropDownItems.Add(info);group.DropDownOpening+=(s,e)=>note.Text=enabled?info+(displayOK?"  •  AlienFX":""):"Lighting paused";
 timer=new System.Threading.Timer(Tick,null,200,1100);}
 public static void Main(string[] args){Console.WriteLine(Apply(args.Length==0?-1:Convert.ToInt32(args[0],16)));}
}















