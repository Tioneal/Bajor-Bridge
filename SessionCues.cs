using System;
using System.IO;
using System.Threading;
using System.Media;
using System.Windows.Forms;
using System.Runtime.InteropServices;
static class SessionCues {
 [DllImport("wtsapi32.dll",SetLastError=true)]static extern bool WTSRegisterSessionNotification(IntPtr h,uint scope);
 [DllImport("wtsapi32.dll")]static extern bool WTSUnRegisterSessionNotification(IntPtr h);
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string[] files={"Security protocols engaged.wav","Access granted, Captain.wav"};
 static readonly string[] flags={"Lock.disabled","Unlock.disabled"};
 static volatile bool lockOn=!Off(0),unlockOn=!Off(1);
 static bool Off(int i){return File.Exists(Path.Combine(root,flags[i]));}
 static readonly object gate=new object();
 static volatile int serial;
 static volatile bool suspended;
 static volatile ManualResetEventSlim waking;
 static EventWaitHandle ready;
 static bool registered;
 static System.Windows.Forms.Timer retry;
 static readonly Transition state=new Transition();
 sealed class Transition {
  bool locked;
  public int Step(int reason,bool l,bool u){
   if(reason==7&&!locked){locked=true;return l?0:-1;}
   if(reason==8&&locked){locked=false;return u?1:-1;}
   return -1;
  }
 }
 public static void Register(IntPtr h){
  if(registered)return;
  if(WTSRegisterSessionNotification(h,0)){
   registered=true;
   ready=new EventWaitHandle(true,EventResetMode.ManualReset,@"Local\BajorSessionCuesReady_"+System.Diagnostics.Process.GetCurrentProcess().Id);
   if(retry!=null){retry.Stop();retry.Dispose();retry=null;}
  }else if(retry==null){
   retry=new System.Windows.Forms.Timer{Interval=5000};retry.Tick+=(s,e)=>Register(h);retry.Start();
  }
 }
 public static void Close(IntPtr h){if(registered){WTSUnRegisterSessionNotification(h);registered=false;if(ready!=null)ready.Dispose();}}
 public static void Suspend(){suspended=true;serial++;waking=null;}
 public static void Resume(){suspended=false;}
 public static ManualResetEventSlim BeginWake(){return waking=new ManualResetEventSlim(false);}
 public static bool Wake(Func<bool> current){
  lock(gate){return current()&&SleepWake.Play(1)==0;}
 }
 public static int Play(int i){
  try{using(var player=new SoundPlayer(Path.Combine(root,files[i]))){player.Load();player.PlaySync();}return 0;}catch{return 1;}
 }
 public static void Notify(int reason){
  if(reason!=7&&reason!=8)return;
  int cue=state.Step(reason,lockOn,unlockOn);
  if(cue<0)return;
  int id=++serial;int alert=RedAlert.Generation;if((RedAlert.Active||Voice.Silent||Mission.Quiet))return;
  if(suspended&&cue==0)return;
  ThreadPool.QueueUserWorkItem(delegate{
   Thread.Sleep(cue==0?450:350);
   if(serial!=id||suspended)return;
   var wake=waking;if(wake!=null&&!wake.Wait(12000))return;
   lock(gate){
    if(!(RedAlert.Active||Voice.Silent||Mission.Quiet)&&alert==RedAlert.Generation&&id==serial&&!suspended&&(cue==0?lockOn:unlockOn))Play(cue);
   }
  });
 }
 public static void Setup(ContextMenuStrip menu){
  var group=new ToolStripMenuItem("Lock and unlock sounds");
  for(int i=0;i<2;i++){
   int index=i;
   var toggle=new ToolStripMenuItem(i==0?"Play on lock":"Play on unlock"){Checked=i==0?lockOn:unlockOn,CheckOnClick=true};
   toggle.Click+=(s,e)=>{
    try{var f=Path.Combine(root,flags[index]);if(toggle.Checked)File.Delete(f);else File.WriteAllText(f,"off");if(index==0)lockOn=toggle.Checked;else unlockOn=toggle.Checked;}
    catch{toggle.Checked=index==0?lockOn:unlockOn;}
   };
   group.DropDownItems.Add(toggle);
   group.DropDownItems.Add(i==0?"Preview lock":"Preview unlock",null,(s,e)=>ThreadPool.QueueUserWorkItem(_=>{lock(gate)Play(index);}));
  }
  menu.Items.Add(group);
 }
 public static int Check(){
  var t=new Transition();int[] events={5,8,7,7,8,8,6,7,8};int[] expected={-1,-1,0,-1,1,-1,-1,0,1};
  for(int i=0;i<events.Length;i++)if(t.Step(events[i],true,true)!=expected[i])return 11;
  if(t.Step(7,false,true)!=-1||t.Step(8,false,true)!=1||t.Step(7,true,false)!=0||t.Step(8,true,false)!=-1)return 12;
  foreach(var f in files)using(var p=new SoundPlayer(Path.Combine(root,f)))p.Load();
  return SleepWake.Check();
 }
}




