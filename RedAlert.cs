using System;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

sealed class RedAlert:IDisposable {
 public static volatile bool GamingNow,Active,Full;
 public static volatile int Generation;
 enum Mode {Automatic,On,Off}
 Mode mode;
 readonly string preference=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"RedAlert.off");
 readonly Engineering panel;
 
 readonly NotifyIcon tray;
 readonly ToolStripMenuItem group=new ToolStripMenuItem("Red Alert");
 readonly ToolStripMenuItem[] options=new ToolStripMenuItem[3];
 readonly ToolStripMenuItem status=new ToolStripMenuItem("Checking for games..."){Enabled=false};
 readonly System.Windows.Forms.Timer timer;
 readonly Icon normal,red;
 volatile bool ended;
 string logged="";
  string detected="";
 int misses;
 static string Stable(string previous,string next,ref int missing){
  if(next.Length!=0){missing=0;return next;}
  if(previous.Length!=0&&missing++==0)return previous;
  missing=0;return "";
 }
 bool covered;
 delegate bool Each(IntPtr hwnd,IntPtr arg);
 [DllImport("user32.dll")]static extern bool EnumWindows(Each cb,IntPtr arg);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Box b);
 [StructLayout(LayoutKind.Sequential)]struct Box{public int l,t,r,b;}
 [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint access,bool inherit,int pid);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr h,int flags,StringBuilder text,ref int length);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
 static Icon Signal(){
 using(var b=new Bitmap(32,32))using(var g=Graphics.FromImage(b)){
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 g.FillEllipse(Brushes.Firebrick,1,1,30,30);g.DrawEllipse(Pens.Salmon,1,1,30,30);
 g.FillPolygon(Brushes.Moccasin,new[]{new Point(16,4),new Point(7,26),new Point(16,21),new Point(25,26)});
 var h=b.GetHicon();try{using(var ic=Icon.FromHandle(h))return (Icon)ic.Clone();}finally{DestroyIcon(h);}
 }}
 static string PathOf(int id){
 var h=OpenProcess(0x1000,false,id);if(h==IntPtr.Zero)return "";
 try{int n=2048;var t=new StringBuilder(n);return QueryFullProcessImageName(h,0,t,ref n)?t.ToString():"";}finally{CloseHandle(h);}
 }
 public int Choice{get{return (int)mode;}} public string Detected{get{return detected;}} public string LibraryStatus(){return Active?"ACTIVE":mode==Mode.Off?"OFF":"AUTO";}
 public static bool Matches(string path,string name){return Game(path)==name;}
 static string Game(string path){
 if(String.IsNullOrEmpty(path))return "";
 string n=Path.GetFileNameWithoutExtension(path).ToLowerInvariant(),p=path.ToLowerInvariant();
 if(n=="bf6"&&p.Contains(@"\ea\battlefield 6\"))return "Battlefield 6";if(n=="aces"&&p.Contains(@"\war thunder\"))return "War Thunder";
 if(n=="xonotic"||n=="xonotic-wgl"||n=="xonotic-x86"||n=="xonotic-x86-wgl")return "Xonotic";if(n=="hoi4")return "Hearts of Iron IV";
 if(n=="bioshock2hd")return "BioShock 2 Remastered";
 if(n=="pioneergame"||n=="pioneergame-win64-shipping")return "ARC Raiders";
 if(n=="halocampaignevolved")return "Halo: Campaign Evolved";
 if(n=="dowser"||n=="start_protected_game"||n=="steam"||n=="steamwebhelper"||n=="xboxpcapp"||n=="eadesktop"||n=="epicgameslauncher"||n=="gamebar"||n=="gamebarftserver")return "";
 foreach(var term in new[]{"launcher","launchhelper","helper","crash","install","setup","prereq","anticheat","updater","webview","redist","bootstrap","shaderpackager","configurator","reporter","overlay","benchmark","wallpaper32","wallpaper64"})if(n.Contains(term))return "";
 if(p.Contains(@"\steamworks shared\")||p.Contains(@"\steamvr\")||p.Contains(@"\steam controller configs\")||p.Contains(@"\wallpaper_engine\"))return "";
 foreach(var dir in new[]{@"\steamapps\common\",@"\xboxgames\",@"\ea games\",@"\epic games\",@"\riot games\",@"\gog games\",@"\ubisoft game launcher\games\",@"\battle.net\games\",@"\xbox\"}){
 int i=p.IndexOf(dir,StringComparison.Ordinal);if(i<0)continue;
 string[] rest=path.Substring(i+dir.Length).Split('\\');
 if(rest.Length<2||rest[0].Equals("Launcher",StringComparison.OrdinalIgnoreCase)||rest[0]=="GameSave")return "";
 if(dir==@"\xbox\"&&!p.Contains(@"\content\"))return "";
 return rest[0];
 }
 return "";
 }
 static bool Covers(IntPtr h){try{
 Box r;if(!GetWindowRect(h,out r))return false;
 return Rectangle.FromLTRB(r.l,r.t,r.r,r.b).Contains(Screen.FromHandle(h).Bounds);}catch{return false;}
 }
 static string Detect(out bool fullscreen){int id;return Detect(out fullscreen,out id);} static string Detect(out bool fullscreen,out int ownerId){
 IntPtr fg=GetForegroundWindow();int top;GetWindowThreadProcessId(fg,out top);
 string game=Game(PathOf(top));fullscreen=game!=""&&Covers(fg);
 ownerId=top;if(game!="")return game;int found=0;
 var seen=new HashSet<int>{top};
 EnumWindows(delegate(IntPtr h,IntPtr arg){
 if(!IsWindowVisible(h))return true;
 int pid;GetWindowThreadProcessId(h,out pid);
 if(!seen.Add(pid))return true;
 try{game=Game(PathOf(pid));if(game!="")found=pid;}catch{}
 return game=="";
 },IntPtr.Zero);ownerId=found;return game;
 }
 sealed class Sample {public int pid;public string name;public bool full;}
 System.Threading.Tasks.Task<Sample> scan;
 long launched;
 bool voiceOn;int lastPid;
 static Mode Resolve(Mode m,bool voice,string title){return voice&&m==Mode.On&&title!=""?Mode.Automatic:m;}
 void Poll(){
 if(ended)return;
 long now=Stopwatch.GetTimestamp()/Stopwatch.Frequency;
 if(scan!=null){
 if(!scan.IsCompleted&&now-launched<6)return;
 Sample next=null;
 if(scan.Status==System.Threading.Tasks.TaskStatus.RanToCompletion)next=scan.Result;
 if(next==null){GameFocus.Note("Scan timed out or failed. Checking again.");if(lastPid!=0){try{using(var previous=Process.GetProcessById(lastPid)){if(previous.HasExited)next=new Sample{name=""};}}catch(ArgumentException){next=new Sample{name=""};}catch{}}}
 scan=null;
 if(next!=null){
 if(next.name!="")lastPid=next.pid;detected=Stable(detected,next.name,ref misses);if(detected=="")lastPid=0;covered=next.full;
 if(voiceOn&&detected!=""){mode=Resolve(mode,voiceOn,detected);voiceOn=false;}
 Apply();
 }
 }
 launched=now;
 scan=System.Threading.Tasks.Task.Run(()=>{try{bool fs;int pid;string n=Detect(out fs,out pid);return new Sample{name=n,full=fs,pid=pid};}catch{return null;}});
 } static bool IsActive(Mode m,string title){return m==Mode.On||(m==Mode.Automatic&&title.Length>0);}
 bool once;
 static readonly EventWaitHandle hold=new EventWaitHandle(true,EventResetMode.ManualReset,@"Local\BajorMaintenanceHold_"+Process.GetCurrentProcess().Id); public void Command(string cmd){
 once=cmd=="stand down"&&detected!="";
  if(cmd=="red alert"&&mode==Mode.On&&!voiceOn)return;
 voiceOn=cmd=="red alert"&&detected=="";
 mode=voiceOn?Mode.On:(once?Mode.Off:Mode.Automatic);
 if(cmd=="automatic mode")try{if(File.Exists(preference))File.Delete(preference);}catch{}
 Apply();}
 void Apply(){
 if(once&&detected==""){once=false;mode=Mode.Automatic;}
 GamingNow=detected.Length>0;bool on=IsActive(mode,detected);
 GameFocus.Set(on?Mission.Flag(1,64):Mission.Focus);Full=on&&covered;if(on||GamingNow)hold.Set();else hold.Reset();
 string label=on?(detected==""?"Manual":detected):mode==Mode.Off?"Off":"Standing by";
  string state=(voiceOn?"Voice":mode.ToString())+" / "+(GamingNow?"game detected":"no game")+" / "+(on?"alert":"clear");
 if(state!=logged){logged=state;GameFocus.Note(state);}
 string caption="Red Alert  |  "+label;
 if(status.Text!=label){status.Text=label;tray.Text=on?caption.Substring(0,Math.Min(62,caption.Length)):"Bajor Bridge  |  Shift + Start for Windows";}
 if(Active!=on){
  Active=on;Generation++;Watch.Sync();AlertSounds.Changed(on);panel.Gaming(on);tray.Icon=on?red:normal;
  group.Text=on?"Red Alert  •  ACTIVE":"Red Alert";
 }
 for(int i=0;i<3;i++)options[i].Checked=(int)mode==i;
 }
 public RedAlert(Control owner,Engineering desktop,NotifyIcon icon,ContextMenuStrip menu){
 panel=desktop;tray=icon;normal=icon.Icon;red=Signal();mode=File.Exists(preference)?Mode.Off:Mode.Automatic;
 group.DropDownItems.Add(status);group.DropDownItems.Add(new ToolStripSeparator());
 string[] labels={"Automatic","Force on until Bridge exits","Off"};
 for(int i=0;i<3;i++){int j=i;var item=new ToolStripMenuItem(labels[i]);options[i]=item;
 item.Click+=(s,e)=>{voiceOn=false;once=false;mode=(Mode)j;try{if(mode==Mode.Off)File.WriteAllText(preference,"off");else if(mode==Mode.Automatic&&File.Exists(preference))File.Delete(preference);}catch{}Apply();};group.DropDownItems.Add(item);}
 AlertSounds.Menu(group);menu.Items.Insert(1,group);Apply();timer=new System.Windows.Forms.Timer{Interval=1000};timer.Tick+=(s,e)=>Poll();Poll();timer.Start();
 }
 public void Dispose(){ended=true;timer.Dispose();red.Dispose();}
 public static int Check(){if(Resolve(Mode.On,true,"Xonotic")!=Mode.Automatic||Resolve(Mode.On,false,"Xonotic")!=Mode.On||Resolve(Mode.On,true,"")!=Mode.On)return 68;if(Game(@"C:\Games\Xonotic\xonotic.exe")!="Xonotic"||Game(@"C:\Games\Xonotic\xonotic-dedicated.exe")!="")return 67;if(Game(@"E:\EA\Battlefield 6\EAAntiCheat.GameServiceLauncher.exe")!=""||Game(@"E:\EA\Battlefield 6\SP\bf6.exe")!="Battlefield 6")return 62;
 foreach(string n in new[]{@"C:\Program Files (x86)\Steam\steam.exe",@"E:\SteamLibrary\steamapps\common\War Thunder\launcher.exe",@"E:\SteamLibrary\steamapps\common\Hearts of Iron IV\dowser.exe",@"E:\xbox\ARC Raiders\Content\gamelaunchhelper.exe",@"C:\Program Files\WindowsApps\Microsoft.GamingApp\XboxPcApp.exe",@"C:\Program Files\Microsoft\Edge\msedge.exe",@"C:\Program Files\Electronic Arts\EA Desktop\EA Desktop\EADesktop.exe"})if(Game(n)!="")return 50;
 foreach(string n in new[]{@"E:\SteamLibrary\steamapps\common\War Thunder\win64\aces.exe",@"E:\SteamLibrary\steamapps\common\Hearts of Iron IV\hoi4.exe",@"E:\SteamLibrary\steamapps\common\BioShock 2 Remastered\Bioshock2HD.exe",@"E:\xbox\ARC Raiders\Content\PioneerGame.exe",@"E:\xbox\Halo- Campaign Evolved\Content\HaloCampaignEvolved.exe",@"D:\SteamLibrary\steamapps\common\Sample\Game.exe"})if(Game(n)=="")return 51;
 if(IsActive(Mode.Automatic,"")||!IsActive(Mode.Automatic,"sample")||!IsActive(Mode.On,"")||IsActive(Mode.Off,"sample"))return 52;
  int changes=0,miss=0;string current="";bool previous=false;
 foreach(string next in new[]{"","one","one","","one","two","two","","","",""}){
 current=Stable(current,next,ref miss);
 bool now=IsActive(Mode.Automatic,current);
 if(now!=previous){changes++;previous=now;}
 }
 if(changes!=2||previous)return 60;
 if(AlertSounds.Check()!=0)return 61;
 bool full;string live=Detect(out full);
 return live.Length>0?54:0;
 }
}















