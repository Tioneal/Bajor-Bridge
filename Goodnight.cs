using System;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Threading;
using System.Media;
using System.Windows.Forms;

static class Goodnight {
 static readonly string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Goodnight, Captain.wav");
 static readonly string disabled=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Goodnight.disabled");
 static volatile bool enabled=!File.Exists(disabled);
  static readonly string restart=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Reinitializing systems, Captain.wav");
 static readonly string restartOff=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Restart.disabled");
 static volatile bool restartEnabled=!File.Exists(restartOff);
 static readonly string signout=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Logging off, Captain.wav");
 static readonly string signoutOff=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"SignOut.disabled");
 static volatile bool signoutEnabled=!File.Exists(signoutOff);
 const uint Logoff=0x80000000u;
 static uint? pending;
 static bool Confirm(int message,long flags,bool confirmed){
  uint code=unchecked((uint)flags);
  if(message==0x11){pending=code;return false;}
  if(message!=0x16)return false;
  bool ok=confirmed&&pending==code&&(code==0||code==Logoff);
  pending=null;
  return ok;
 }
 static bool PowerOff(string action){
  switch((action??"").Trim().ToLowerInvariant()){
   case "power off":case "shutdown":case "shut down":case "poweroff":case "hybrid shutdown":return true;
   default:return false;
  }
 }
 static string RecentAction(){
  var query=new EventLogQuery("System",PathType.LogName,"*[System[Provider[@Name='User32'] and (EventID=1074) and TimeCreated[timediff(@SystemTime) <= 120000]]]");
  query.ReverseDirection=true;
  using(var reader=new EventLogReader(query))
  using(var ev=reader.ReadEvent(TimeSpan.FromMilliseconds(350))){
   if(ev==null||ev.Properties.Count<5)return "";
   return ev.Properties[4].Value as string;
  }
 }
 static bool Play(string path){
  try{using(var player=new SoundPlayer(path)){player.LoadTimeout=500;player.Load();player.PlaySync();return true;}}
  catch{return false;}
 }
  static string SelectClip(bool query,bool confirmed,long flags,string kind,bool shutdownOn,bool rebootOn,bool logoffOn=false){
  if(!query||!confirmed)return null;
  if(unchecked((uint)flags)==Logoff)return logoffOn?signout:null;
  if(flags!=0)return null;
  if(PowerOff(kind))return shutdownOn?file:null;
  switch((kind??"").Trim().ToLowerInvariant()){
   case "restart":case "reboot":return rebootOn?restart:null;
   default:return null;
  }
 }
 public static void Handle(Message m){
  uint flags=unchecked((uint)m.LParam.ToInt64());
  if(!Confirm(m.Msg,flags,m.WParam!=IntPtr.Zero))return;
  if(flags==Logoff?!signoutEnabled:(!enabled&&!restartEnabled))return;
  try{
   var worker=new Thread(new ThreadStart(delegate{
    try{
     string clip=SelectClip(true,true,flags,flags==Logoff?"":RecentAction(),enabled,restartEnabled,signoutEnabled);
     if(clip!=null)Play(clip);
    }catch{}
   })){IsBackground=true};
   worker.Start();worker.Join(flags==Logoff?3150:3950);
  }catch{}
 } public static void Menu(ContextMenuStrip menu){
  var off=new ToolStripMenuItem("Play on sign-out"){Checked=signoutEnabled,CheckOnClick=true};
  off.Click+=(s,e)=>{try{if(off.Checked)File.Delete(signoutOff);else File.WriteAllText(signoutOff,"off");signoutEnabled=off.Checked;}catch{off.Checked=signoutEnabled;}};
  menu.Items.Add(off);
  menu.Items.Add("Preview sign-out sound",null,(s,e)=>ThreadPool.QueueUserWorkItem(_=>Play(signout)));
  var item=new ToolStripMenuItem("Play Goodnight on shutdown"){Checked=enabled,CheckOnClick=true};
  item.Click+=(s,e)=>{try{if(item.Checked)File.Delete(disabled);else File.WriteAllText(disabled,"off");enabled=item.Checked;}catch{item.Checked=enabled;}};
  menu.Items.Add(item);
  menu.Items.Add("Preview Goodnight, Captain",null,(s,e)=>ThreadPool.QueueUserWorkItem(_=>Play(file)));
 
  var reboot=new ToolStripMenuItem("Play Reinitializing systems on restart"){Checked=restartEnabled,CheckOnClick=true};
  reboot.Click+=(s,e)=>{try{if(reboot.Checked)File.Delete(restartOff);else File.WriteAllText(restartOff,"off");restartEnabled=reboot.Checked;}catch{reboot.Checked=restartEnabled;}};
  menu.Items.Add(reboot);
  menu.Items.Add("Preview restart sound",null,(s,e)=>ThreadPool.QueueUserWorkItem(_=>Play(restart)));
 }
 public static int PreviewSignOut(){return Play(signout)?0:8;}
 public static int Check(){
  if(Confirm(0x11,Logoff,false)||Confirm(0x11,Logoff,false)||!Confirm(0x16,int.MinValue,true)||Confirm(0x16,Logoff,true))return 20;
  if(Confirm(0x11,Logoff,false)||Confirm(0x16,Logoff,false)||Confirm(0x16,Logoff,true))return 21;
  if(Confirm(0x11,0,false)||!Confirm(0x16,0,true)||Confirm(0x11,Logoff|1,false)||Confirm(0x16,Logoff|1,true))return 22;
  if(SelectClip(true,true,Logoff,"restart",true,true,true)!=signout||SelectClip(true,true,int.MinValue,"",false,false,true)!=signout||SelectClip(true,false,Logoff,"",true,true,true)!=null||SelectClip(true,true,0,"",false,false,true)!=null)return 23;
  if(SelectClip(true,true,0,"power off",true,true)!=file||SelectClip(true,true,0,"shutdown",true,false)!=file)return 1;
  if(SelectClip(true,true,0,"restart",true,true)!=restart||SelectClip(true,true,0,"Reboot",false,true)!=restart)return 2;
  foreach(string k in new[]{"power off","restart"}){
   if(SelectClip(true,true,0x80000000L,k,true,true)!=null||SelectClip(true,false,0,k,true,true)!=null||SelectClip(true,true,1,k,true,true)!=null||SelectClip(false,true,0,k,true,true)!=null)return 3;
  }
  if(SelectClip(true,true,0,"restart",true,false)!=null||SelectClip(true,true,0,"shutdown",false,true)!=null||SelectClip(true,true,0,"",true,true)!=null)return 4;
  try{RecentAction();foreach(string path in new[]{file,restart,signout})using(var player=new SoundPlayer(path)){player.Load();}}catch{return 5;}
  return 0;
 }
 public static int Preview(){return Play(file)?0:6;}
 public static int PreviewRestart(){return Play(restart)?0:7;}
}

