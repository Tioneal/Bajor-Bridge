using System;
using System.IO;
using System.Media;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
static class UsbCues {
 static readonly Guid Usb=new Guid("A5DCBF10-6530-11D2-901F-00C04FB951ED");
 [StructLayout(LayoutKind.Sequential)]struct Filter{public int size,type,reserved;public Guid category;public ushort name;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr RegisterDeviceNotification(IntPtr window,ref Filter filter,int flags);
 [DllImport("user32.dll")]static extern bool UnregisterDeviceNotification(IntPtr registration);
 static IntPtr registration;
 static EventWaitHandle ready;
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string[] files={"Device connected.wav","Device disconnected.wav"};
 static readonly string[] flags={"UsbConnect.disabled","UsbDisconnect.disabled"};
 static volatile bool connect=Enabled(0),disconnect=Enabled(1);
 static bool Enabled(int i){return !File.Exists(Path.Combine(root,flags[i]));}
 static bool On(int i){return i==0?connect:disconnect;}
 static readonly object audio=new object();
 static volatile int epoch;
 static volatile bool asleep;
 static int resumed=Environment.TickCount;
 static readonly FilterState events=new FilterState();
 sealed class FilterState{
  int previous=-1,when;
  public int Accept(int reason,int type,Guid guid,int tick){
   if(type!=5||guid!=Usb)return -1;
   int index=reason==0x8000?0:reason==0x8004?1:-1;
   if(index<0||index==previous&&unchecked((uint)(tick-when))<950)return -1;
   previous=index;when=tick;return index;
  }
 }
 public static void Register(IntPtr h){
  var f=new Filter{size=Marshal.SizeOf(typeof(Filter)),type=5,category=Usb};
  registration=RegisterDeviceNotification(h,ref f,0);
  if(registration!=IntPtr.Zero)ready=new EventWaitHandle(true,EventResetMode.ManualReset,@"Local\BajorUsbReady_"+System.Diagnostics.Process.GetCurrentProcess().Id);
 }
 public static void Close(){epoch++;if(registration!=IntPtr.Zero)UnregisterDeviceNotification(registration);if(ready!=null)ready.Dispose();}
 public static void Power(int reason){
  if(reason==4){asleep=true;epoch++;}
  if(reason==18||reason==7){resumed=Environment.TickCount;asleep=false;epoch++;}
 }
 public static int Play(int i){
  try{using(var p=new SoundPlayer(Path.Combine(root,files[i]))){p.Load();p.PlaySync();}return 0;}catch{return 1;}
 }
 public static void Notify(int reason,IntPtr data){
  if((reason!=0x8000&&reason!=0x8004)||data==IntPtr.Zero||asleep)return;
  int tick=Environment.TickCount;
  if(unchecked((uint)(tick-resumed))<5500||Marshal.ReadInt32(data)<28||Marshal.ReadInt32(data,4)!=5)return;
  var category=(Guid)Marshal.PtrToStructure(IntPtr.Add(data,12),typeof(Guid));
  int i=events.Accept(reason,5,category,tick);
  if(i<0||!On(i)||(RedAlert.Active||Voice.Silent||Mission.Quiet))return;int alert=RedAlert.Generation;
  int seq=epoch;
  ThreadPool.QueueUserWorkItem(delegate{
   Thread.Sleep(650);
   lock(audio){
    if(!(RedAlert.Active||Voice.Silent||Mission.Quiet)&&alert==RedAlert.Generation&&seq==epoch&&!asleep&&On(i)&&unchecked((uint)(Environment.TickCount-tick))<4200)Play(i);
   }
  });
 }
 public static void Menu(ContextMenuStrip menu){
  var group=new ToolStripMenuItem("USB device sounds");
  for(int i=0;i<2;i++){
   int index=i;
   var toggle=new ToolStripMenuItem(i==0?"Play on connection":"Play on disconnection"){Checked=On(i),CheckOnClick=true};
   toggle.Click+=(s,e)=>{
    try{string f=Path.Combine(root,flags[index]);if(toggle.Checked)File.Delete(f);else File.WriteAllText(f,"off");if(index==0)connect=toggle.Checked;else disconnect=toggle.Checked;}
    catch{toggle.Checked=On(index);}
   };
   group.DropDownItems.Add(toggle);
   group.DropDownItems.Add(i==0?"Preview connection":"Preview disconnection",null,(s,e)=>ThreadPool.QueueUserWorkItem(_=>{lock(audio)Play(index);}));
  }
  menu.Items.Add(group);
 }
 public static int Check(){
  var t=new FilterState();
  if(t.Accept(0x8000,5,Usb,0)!=0||t.Accept(0x8000,5,Usb,150)!=-1||t.Accept(0x8004,5,Usb,300)!=1||t.Accept(0x8004,5,Usb,400)!=-1||t.Accept(0x8000,5,Usb,500)!=0||t.Accept(0x8000,5,Usb,1600)!=0)return 31;
  if(t.Accept(0x8004,2,Usb,2100)!=-1||t.Accept(0x8004,5,Guid.Empty,2200)!=-1||t.Accept(0x8001,5,Usb,2400)!=-1)return 32;
  foreach(var file in files)using(var p=new SoundPlayer(Path.Combine(root,file)))p.Load();
  return SessionCues.Check();
 }
}



