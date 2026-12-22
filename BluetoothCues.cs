using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Threading;
using System.Windows.Forms;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

static class BluetoothCues {
 const string Container="System.Devices.Aep.ContainerId",Connected="System.Devices.Aep.IsConnected";
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string[] files={"Bluetooth device connected.wav","Bluetooth device disconnected.wav"};
 static readonly string[] flags={"BTConnect.disabled","BTDisconnect.disabled"};
 static bool Enabled(int i){return !File.Exists(Path.Combine(root,flags[i]));}
 static volatile bool connect=Enabled(0),disconnect=Enabled(1);
 static bool On(int i){return i==0?connect:disconnect;}
 static readonly object gate=new object(),audio=new object();
 static readonly DeviceWatcher[] watchers=new DeviceWatcher[2];
 static readonly EventWaitHandle ready=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\BajorBluetoothReady_"+System.Diagnostics.Process.GetCurrentProcess().Id);
 static int complete,epoch,resumed;
 static bool asleep,retrying,closing;
 static readonly Devices devices=new Devices();
 sealed class Devices{
  readonly Dictionary<string,string> active=new Dictionary<string,string>();
  public void Clear(){active.Clear();}
  public int Change(string id,string group,bool present){
   string old;
   if(present){
    if(active.ContainsKey(id))return -1;
    bool duplicate=active.ContainsValue(group);active[id]=group;return duplicate?-1:0;
   }
   if(!active.TryGetValue(id,out old))return -1;
   active.Remove(id);return active.ContainsValue(old)?-1:1;
  }
 }
 static void Change(DeviceWatcher sender,string id,string key,bool present){
  lock(gate){
   if(closing||retrying||Array.IndexOf(watchers,sender)<0)return;
   int i=devices.Change(id,key,present);
   if((RedAlert.Active||Voice.Silent||Mission.Quiet)||i<0||complete!=3||asleep||!On(i)||unchecked((uint)(Environment.TickCount-resumed))<6000)return;
   int alert=RedAlert.Generation;int seq=epoch,tick=Environment.TickCount;
   ThreadPool.QueueUserWorkItem(delegate{
    Thread.Sleep(720);
    lock(audio){
     lock(gate){if((RedAlert.Active||Voice.Silent||Mission.Quiet)||alert!=RedAlert.Generation||seq!=epoch||closing||asleep||!On(i)||unchecked((uint)(Environment.TickCount-tick))>4600)return;}
     Play(i);
    }
   });
  }
 }
 static string Group(string id,System.Collections.Generic.IReadOnlyDictionary<string,object> props){
  object v;if(props.TryGetValue(Container,out v)&&v is Guid&&(Guid)v!=Guid.Empty)return v.ToString();return id;
 }
 static void Added(DeviceWatcher sender,DeviceInformation item){
  try{object state;if(item.Properties.TryGetValue(Connected,out state)&&state is bool&&!(bool)state)return;
   Change(sender,item.Id,Group(item.Id,item.Properties),true);}catch{}
 }
 static void Updated(DeviceWatcher sender,DeviceInformationUpdate item){
  try{object state;if(item.Properties.TryGetValue(Connected,out state)&&state is bool)Change(sender,item.Id,Group(item.Id,item.Properties),(bool)state);}catch{}
 }
 static void Removed(DeviceWatcher sender,DeviceInformationUpdate item){try{Change(sender,item.Id,null,false);}catch{}}
 static void Complete(DeviceWatcher sender,object args){
  lock(gate){int index=Array.IndexOf(watchers,sender);if(index<0||retrying||closing)return;complete|=1<<index;if(complete==3)ready.Set();}
 }
 static void Stopped(DeviceWatcher sender,object args){lock(gate){if(Array.IndexOf(watchers,sender)>=0)Retry();}}
 static void Retry(){
  if(closing||retrying)return;retrying=true;ready.Reset();epoch++;
  ThreadPool.QueueUserWorkItem(delegate{Thread.Sleep(10000);Start();});
 }
 static void Clear(){
  for(int i=0;i<2;i++){var w=watchers[i];watchers[i]=null;if(w==null)continue;
   try{w.Added-=Added;w.Removed-=Removed;w.Updated-=Updated;w.EnumerationCompleted-=Complete;w.Stopped-=Stopped;
   if(w.Status==DeviceWatcherStatus.Started||w.Status==DeviceWatcherStatus.EnumerationCompleted)w.Stop();}catch{}
  }
  complete=0;devices.Clear();ready.Reset();
 }
 static void Start(){
  lock(gate){
   if(closing)return;
   Clear();retrying=false;
   try{
    var selectors=new[]{BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected),BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected)};
    for(int i=0;i<2;i++){
     var w=DeviceInformation.CreateWatcher(selectors[i],new[]{Container,Connected},DeviceInformationKind.AssociationEndpoint);
     watchers[i]=w;w.Added+=Added;w.Updated+=Updated;w.Removed+=Removed;w.EnumerationCompleted+=Complete;w.Stopped+=Stopped;w.Start();
    }
   }catch{Retry();}
  }
 }
 public static void Power(int reason){lock(gate){
  if(reason==4){asleep=true;epoch++;}
  if(reason==18||reason==7){resumed=Environment.TickCount;asleep=false;epoch++;}
 }}
 public static void Close(){lock(gate){closing=true;Clear();}}
 public static int Play(int i){try{using(var p=new SoundPlayer(Path.Combine(root,files[i]))){p.Load();p.PlaySync();}return 0;}catch{return 1;}}
 public static void Menu(ContextMenuStrip menu){
  var group=new ToolStripMenuItem("Bluetooth device sounds");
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
  menu.Items.Add(group);resumed=unchecked(Environment.TickCount-6100);ThreadPool.QueueUserWorkItem(_=>Start());
 }
 public static int Check(){
  var t=new Devices();
  if(t.Change("a","x",true)!=0||t.Change("a","x",true)!=-1||t.Change("b","x",true)!=-1||t.Change("c","y",true)!=0)return 41;
  if(t.Change("a",null,false)!=-1||t.Change("b",null,false)!=1||t.Change("b",null,false)!=-1||t.Change("c",null,false)!=1||t.Change("a","x",true)!=0)return 42;
  foreach(var file in files)using(var player=new SoundPlayer(Path.Combine(root,file)))player.Load();
  Start();bool ok=ready.WaitOne(8000);Close();if(!ok)return 43;
  return UsbCues.Check();
 }
}



