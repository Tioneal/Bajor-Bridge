using System;
using System.IO;
using System.Threading;
using System.Media;
using System.Windows.Forms;

static class AlertSounds {
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string[] clips={"Red Alert.wav","Standing down from Red Alert.wav"};
 static readonly string[] off={"RedAlertEntry.disabled","RedAlertExit.disabled"};
 static volatile bool entry=!Disabled(0),exit=!Disabled(1);
 static bool Disabled(int i){return File.Exists(Path.Combine(root,off[i]));}
 static bool Enabled(int i){return i==0?entry:exit;}
 internal static readonly object gate=new object();
 static int latest;public static volatile bool Playing;
 static void Queue(int i,bool preview){
  int ticket=Interlocked.Increment(ref latest);
  if(!preview&&!Enabled(i))return;
  ThreadPool.QueueUserWorkItem(delegate{
   lock(gate){
    if(ticket!=Volatile.Read(ref latest)||(!preview&&(!Enabled(i)||RedAlert.Active!=(i==0))))return;
    try{Playing=true;using(var p=new SoundPlayer(Path.Combine(root,clips[i]))){p.LoadTimeout=700;p.Load();p.PlaySync();}}catch{}finally{Voice.BriefEnded();Playing=false;}
   }
  });
 }
 public static void Changed(bool active){Queue(active?0:1,false);}
 public static void Menu(ToolStripMenuItem menu){
  menu.DropDownItems.Add(new ToolStripSeparator());
  for(int i=0;i<2;i++){
   int index=i;
   var toggle=new ToolStripMenuItem(i==0?"Announce Red Alert":"Announce stand-down"){Checked=Enabled(i),CheckOnClick=true};
   toggle.Click+=(s,e)=>{try{string path=Path.Combine(root,off[index]);if(toggle.Checked)File.Delete(path);else File.WriteAllText(path,"off");if(index==0)entry=toggle.Checked;else exit=toggle.Checked;}catch{toggle.Checked=Enabled(index);}};
   menu.DropDownItems.Add(toggle);
   menu.DropDownItems.Add(i==0?"Preview Red Alert":"Preview stand-down",null,(s,e)=>Queue(index,true));
  }
 }
 public static int Check(){try{foreach(var f in clips)using(var p=new SoundPlayer(Path.Combine(root,f)))p.Load();return 0;}catch{return 61;}}
}


