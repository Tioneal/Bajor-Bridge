using System;
using System.IO;
using System.Media;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class SleepWake {
 const int Suspend=4,Automatic=18,Interactive=7;
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string[] clips={"Entering standby mode, Captain.wav","Systems online, Captain.wav"};
 static readonly string[] flags={"Standby.disabled","Wake.disabled"};
 static volatile bool sleepOn=!File.Exists(Path.Combine(root,flags[0])),wakeOn=!File.Exists(Path.Combine(root,flags[1]));
 static volatile int generation;
 static volatile Listener listener;
 [DllImport("winmm.dll")]static extern uint waveOutGetNumDevs();
 sealed class Cycle{
  bool waiting;
  public int Step(int reason,bool sleep,bool wake){
   if(reason==Suspend){if(waiting)return -1;waiting=true;return sleep?0:-1;}
   if(reason==Interactive&&waiting){waiting=false;return wake?1:-1;}
   return -1;
  }
 }
 static SoundPlayer Load(int index){
  var p=new SoundPlayer(Path.Combine(root,clips[index]));p.LoadTimeout=350;p.Load();return p;
 }
 public static int Play(int index){
  try{using(var p=Load(index)){p.PlaySync();return 0;}}catch{return 1;}
 }
 sealed class Listener:NativeWindow{
  readonly Cycle cycle=new Cycle();
  readonly SoundPlayer standby=Load(0);
  public Listener(){CreateHandle(new CreateParams{Caption="Bajor power notifications",Style=0});SessionCues.Register(Handle);UsbCues.Register(Handle);}
  protected override void WndProc(ref Message m){
   if(m.Msg==0x219){UsbCues.Notify(m.WParam.ToInt32(),m.LParam);}if(m.Msg==0x2B1){int state=m.WParam.ToInt32();if(state==7||state==8){Dusk.Locked=state==7;Voice.Pause(state==7);Lights.Lock(state==7);}SessionCues.Notify(state);m.Result=IntPtr.Zero;return;}if(m.Msg==0x10){BluetoothCues.Close();UsbCues.Close();SessionCues.Close(Handle);DestroyHandle();standby.Dispose();Application.ExitThread();return;}
   if(m.Msg==0x218){
    try{
     int reason=m.WParam.ToInt32();StationMonitor.Power(reason);if(reason==Suspend){Dusk.Suspended=true;Voice.Power(true);}else if(reason==Automatic||reason==Interactive){Dusk.Suspended=false;Watch.Sync();Voice.Power(false);Lights.Reset();}UsbCues.Power(reason);BluetoothCues.Power(reason);
     if(reason==Suspend){generation++;SessionCues.Suspend();}else if(reason==Automatic||reason==Interactive)SessionCues.Resume();
     int cue=cycle.Step(reason,sleepOn,wakeOn);
     if(RedAlert.Active)cue=-1;if(cue==0){
      var audio=new Thread(new ThreadStart(delegate{try{standby.PlaySync();}catch{}})){IsBackground=true};
      audio.Start();if(!audio.Join(1930))standby.Stop();
     }
     if(cue==1){
      int alert=RedAlert.Generation;int seq=generation;var done=SessionCues.BeginWake();
      ThreadPool.QueueUserWorkItem(delegate{
       try{Thread.Sleep(1650);
       for(int i=0;i<20&&!RedAlert.Active&&alert==RedAlert.Generation&&seq==generation&&wakeOn;i++){
        if(waveOutGetNumDevs()>0&&SessionCues.Wake(()=>!RedAlert.Active&&alert==RedAlert.Generation&&seq==generation&&wakeOn))break;
        Thread.Sleep(350);
       }}finally{done.Set();}
      });
     }
    }catch{}
    m.Result=(IntPtr)1;return;
   }
   base.WndProc(ref m);
  }
 }
 public static void Setup(ContextMenuStrip menu){
  var items=new ToolStripMenuItem("Sleep and wake sounds");
  for(int i=0;i<2;i++){
   int index=i;
   var toggle=new ToolStripMenuItem(i==0?"Play on sleep":"Play on wake"){Checked=i==0?sleepOn:wakeOn,CheckOnClick=true};
   toggle.Click+=(s,e)=>{
    try{string f=Path.Combine(root,flags[index]);if(toggle.Checked)File.Delete(f);else File.WriteAllText(f,"off");if(index==0)sleepOn=toggle.Checked;else wakeOn=toggle.Checked;}
    catch{toggle.Checked=index==0?sleepOn:wakeOn;}
   };
   items.DropDownItems.Add(toggle);
   items.DropDownItems.Add(i==0?"Preview standby":"Preview wake",null,(s,e)=>ThreadPool.QueueUserWorkItem(_=>Play(index)));
  }
  menu.Items.Add(items);
  var thread=new Thread(new ThreadStart(delegate{try{listener=new Listener();Application.Run();}catch{}})){IsBackground=true};
  thread.SetApartmentState(ApartmentState.STA);thread.Start();
 }
 public static int Check(){
  var c=new Cycle();
  int[] events={Interactive,Suspend,Suspend,Automatic,Interactive,Interactive,Suspend,Interactive,Automatic};
  int[] expected={-1,0,-1,-1,1,-1,0,1,-1};
  for(int i=0;i<events.Length;i++)if(c.Step(events[i],true,true)!=expected[i])return 2;
  if(c.Step(Suspend,false,true)!=-1||c.Step(Interactive,false,true)!=1||c.Step(Suspend,true,false)!=0||c.Step(Interactive,true,false)!=-1)return 3;
  try{using(var a=Load(0))using(var b=Load(1)){} }catch{return 4;}
  return Goodnight.Check();
 }
}









