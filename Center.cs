using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using T=System.Threading;
sealed partial class Center:Form{
 const string signalName=@"Local\BajorCenter26";
 static T.EventWaitHandle signal;
 static T.RegisteredWaitHandle wait;
 static Center instance;static ContextMenuStrip menu;static RedAlert alert;
 static string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),maintenance=Path.Combine(local,"BajorMaintenance");
 const string recovery=@"D:\Starfleet Recovery",snapshots=recovery+@"\Phase20\Snapshots";
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 public static void Setup(Control owner,ContextMenuStrip m,RedAlert a){
 menu=m;alert=a;
 m.Items.Insert(0,new ToolStripMenuItem("Away missions",null,(s,e)=>Exploration()));m.Items.Insert(0,new ToolStripMenuItem("Stellar navigation",null,(s,e)=>Chart()));m.Items.Insert(0,new ToolStripMenuItem("Mission Control",null,(s,e)=>Missions()));m.Items.Insert(0,new ToolStripMenuItem("BAJOR   /   COMMAND CENTER",null,(s,e)=>Open()));
 signal=new T.EventWaitHandle(false,T.EventResetMode.AutoReset,signalName);
 wait=T.ThreadPool.RegisterWaitForSingleObject(signal,(s,b)=>{try{owner.BeginInvoke(new Action(Open));}catch(InvalidOperationException){}},null,-1,false);}
 public static void Request(){try{using(var h=T.EventWaitHandle.OpenExisting(signalName))h.Set();}catch(T.WaitHandleCannotBeOpenedException){}}
 public static void Shutdown(){if(wait!=null)wait.Unregister(null);if(signal!=null)signal.Dispose();if(instance!=null&&!instance.IsDisposed)instance.Close();}
 [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr h,int cmd); public static void Open(){
 try{if(instance==null||instance.IsDisposed)instance=new Center(false);
 if(instance.WindowState==FormWindowState.Minimized)instance.WindowState=FormWindowState.Normal;
 if(!instance.Visible)instance.Show();ShowWindow(instance.Handle,5);instance.BringToFront();instance.Activate();SetForegroundWindow(instance.Handle);}
 catch(Exception e){MessageBox.Show(e.Message,"Command Center");}}
 static Color H(int v){return Color.FromArgb(255,Color.FromArgb(v));}
 static Color ink=H(0x080e1d),panel=H(0x14223a),hovered=H(0x223b54),dim=H(0xa9bbd4),white=H(0xf4f6ff),gold=H(0xffd28e),orange=H(0xffb579),mint=H(0x81ddca),blue=H(0x90bffc),violet=H(0xc3a5f5),pink=H(0xff9d92),red=H(0xff706b);
 static Color[] colors={gold,blue,pink,mint,violet,orange,blue,mint,violet};
 static string[] sections={"Overview","Engineering","Gaming","Desktop & RGB","Voice & AI","Ambience","Voice cues","Security","Recovery"};
 static string[] captions={"Bajor Bridge","Performance & sensors","Gaming profiles","Desktop & lighting","Voice & local intelligence","Ship ambience","Voice announcements","Windows security","Maintenance & recovery","System voice cues","Mission Control","Operating profiles","Holodeck"};
 static string[] modes={"Automatic","Force on","Off"};
 static string[] watches={"Automatic   •   7 AM – 7 PM daylight","Day","Night","Original wallpaper only"};
 static string[] sound={"Background ship sounds","Soft","Standard","Full","Ventilation","Day watch console tones","Shuttle flybys • sound and lights"};
 const string game="Gaming background controls",voice="Starfleet voice";
 class Tile{public string name,value;public Action run;public Color c;public int toggle;public double percent;public Rectangle area;}
 List<Tile> items=new List<Tile>();
 int page,hover=-1,focus=-1,artScene=-1;string notice="";DateTime clearAt;
 PrivateFontCollection fonts=new PrivateFontCollection();Font display,heading,nav,body,mono,small;
 Bitmap art;
 Telemetry meter;Telemetry.Data d=new Telemetry.Data();
 readonly object gate=new object();
 bool pending,testing,busySecurity;volatile bool done;
 Timer pulse=new Timer();
 DateTime sampleAt,securityAt,filesAt;
 string summary="Checking schedule",checkTime="Waiting",backup="Checking snapshots",disk="Checking drive",focusState="No events",security="Select Refresh",network="Sampling",feedback="";
 string[] protection=Enumerable.Repeat("Not checked",8).ToArray();
 static volatile bool running;
 Center(bool test){
 testing=test;Text="Bajor  •  Starfleet Command Center";DoubleBuffered=true;BackColor=ink;KeyPreview=true;ResizeRedraw=true;
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(850,560);
 ClientSize=new Size(1160,710);
 var bounds=Screen.FromPoint(Cursor.Position).WorkingArea;if(!test&&(bounds.Width<Width||bounds.Height<Height))WindowState=FormWindowState.Maximized;
 fonts.AddFontFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"bebasneue-BebasNeue-Regular.ttf"));
 display=new Font(fonts.Families[0],48,GraphicsUnit.Pixel);heading=new Font(fonts.Families[0],30,GraphicsUnit.Pixel);
 nav=new Font(fonts.Families[0],23,GraphicsUnit.Pixel);body=new Font("Segoe UI",16,FontStyle.Bold,GraphicsUnit.Pixel);
 mono=new Font("Consolas",14,FontStyle.Bold,GraphicsUnit.Pixel);small=new Font("Segoe UI",14,GraphicsUnit.Pixel);
 Shown+=(s,e)=>{if(!testing)CheckBindings();int a=1,b=ColorTranslator.ToWin32(ink),c=ColorTranslator.ToWin32(mint);DwmSetWindowAttribute(Handle,20,ref a,4);DwmSetWindowAttribute(Handle,35,ref b,4);DwmSetWindowAttribute(Handle,34,ref c,4);Tick();pulse.Start();};
 pulse.Interval=1500;pulse.Tick+=(s,e)=>Tick();
 FormClosed+=(s,e)=>Release();
 }
 void Release(){if(done)return;done=true;pulse.Dispose();if(siteArt!=null)siteArt.Dispose();if(art!=null)art.Dispose();foreach(var f in new[]{display,heading,nav,body,mono,small})f.Dispose();fonts.Dispose();
 T.ThreadPool.QueueUserWorkItem(_=>{lock(gate){if(meter!=null)meter.Dispose();}});}
 void Post(Action action){if(done)return;try{BeginInvoke(action);}catch(InvalidOperationException){}}
 void Notify(string s){notice=s;clearAt=DateTime.Now.AddSeconds(5);Invalidate();}
 void Tick(){
 pulse.Interval=RedAlert.GamingNow||!ContainsFocus?4000:1500;
 if(WindowState==FormWindowState.Minimized||RedAlert.GamingNow&&!ContainsFocus)return;
 if(page==7&&DateTime.Now-securityAt>TimeSpan.FromMinutes(5)&&!busySecurity)Security();
 if(pending)return;
 pending=true;bool fetch=DateTime.Now-filesAt>TimeSpan.FromSeconds(8);
 T.ThreadPool.QueueUserWorkItem(_=>{
 Telemetry.Data a=null;string net="Unavailable";
 try{lock(gate){if(done)return;if(meter==null)meter=new Telemetry();a=meter.Read();}net=StationMonitor.Network;if(fetch)Files();}
 catch{}Post(()=>{pending=false;if(a!=null){d=a;network=net;sampleAt=DateTime.Now;}Invalidate();});});}
 void Files(){
 string line="No diagnostic report",stamp="No checks yet",latest="No snapshots",free="Unavailable",eventText="No events";
 try{string f=Path.Combine(maintenance,"Status.txt");line=File.ReadLines(f).First().Split(new[]{"    "},StringSplitOptions.None)[0];var t=File.GetLastWriteTime(f);stamp=t.ToString("MMM d   HH:mm");if(DateTime.Now-t>TimeSpan.FromHours(26))line="Check overdue";}catch{}
 try{var f=new DirectoryInfo(snapshots).GetFiles("Bajor-*.zip").OrderByDescending(a=>a.LastWriteTime).First();latest=f.LastWriteTime.ToString("MMM d   HH:mm")+"    "+(f.Length/1048576.0).ToString("0.0")+" MiB";}catch{}
 try{free=(new DriveInfo("D").AvailableFreeSpace/1073741824.0).ToString("0")+" GiB free";}catch{}
 try{eventText=File.ReadLines(Path.Combine(maintenance,"Focus.log")).Last();}catch{}
 Action set=()=>{summary=line;checkTime=stamp;backup=latest;disk=free;focusState=eventText;filesAt=DateTime.Now;};
 if(testing)set();else Post(set);}
 static string[] Probe(){
 string cmd="$ErrorActionPreference='Stop';$p=Get-MpComputerStatus;$f=Get-NetFirewallProfile;$q=Get-MpPreference;[int]$p.RealTimeProtectionEnabled;[int]$p.IsTamperProtected;@($f|Where-Object Enabled -eq True).Count;$p.AntivirusSignatureAge;$p.QuickScanEndTime.ToString('yyyy-MM-dd HH:mm');[int]$q.PUAProtection;[int](New-Object -ComObject Microsoft.Update.SystemInfo).RebootRequired;@(Get-MpThreat|Where-Object IsActive).Count";
 var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),"-NoLogo -NoProfile -NonInteractive -Command \""+cmd+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
 using(var p=Process.Start(psi)){var output=p.StandardOutput.ReadToEndAsync();p.BeginErrorReadLine();if(!p.WaitForExit(35000)){p.Kill();throw new TimeoutException();}
 var v=output.Result.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
 if(p.ExitCode!=0||v.Length!=8)throw new IOException("Security query unavailable");
 return new[]{v[0]=="1"?"Enabled":"Disabled",v[1]=="1"?"Enabled":"Disabled",v[2]+" of 3 profiles enabled",v[3]+" days old",v[4],v[5]=="2"?"Audit only":v[5]=="1"?"Blocking":"Off",v[6]=="1"?"Restart required":"No restart requested",v[7]+" active threats"};}}
 void Security(){
 if(busySecurity)return;if(RedAlert.Active||RedAlert.GamingNow){security="Refresh after gaming";return;}
 busySecurity=true;security="Reading Windows Security…";
 T.ThreadPool.QueueUserWorkItem(_=>{string[] result=null;try{result=Probe();}catch{}Post(()=>{busySecurity=false;securityAt=DateTime.Now;protection=result??Enumerable.Repeat("Unavailable",8).ToArray();security=result==null?"Windows query unavailable":"Checked "+securityAt.ToString("HH:mm:ss");Invalidate();});});}
 void Backup(){
 if(running){Notify("A backup is already running");return;}
 if(RedAlert.Active||RedAlert.GamingNow){Notify("Backups wait until gaming ends");return;}
 string file=Path.Combine(maintenance,"Operations.ps1");
 if(!File.Exists(file)||!Directory.Exists(snapshots)){Notify("Check the maintenance script and drive D");return;}
 running=true;Notify("Creating and verifying a Bajor snapshot");
 T.ThreadPool.QueueUserWorkItem(_=>{string message="Backup unavailable";
 try{string exe=Path.Combine(Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName),"pwsh.exe");
 var task=Path.Combine(maintenance,"ShellPath.txt");if(File.Exists(task))exe=File.ReadAllText(task).Trim();
 if(!File.Exists(exe)||!Path.GetFullPath(exe).StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)+"\\",StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(exe).Equals("pwsh.exe",StringComparison.OrdinalIgnoreCase))throw new FileNotFoundException();
 var start=File.GetLastWriteTimeUtc(Path.Combine(maintenance,"Status.txt"));
 using(var p=Process.Start(new ProcessStartInfo(exe,"-NoProfile -NonInteractive -File \""+file+"\" -ForceSnapshot"){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=maintenance})){
 p.WaitForExit();var f=Path.Combine(maintenance,"Status.txt");message=p.ExitCode==0&&File.GetLastWriteTimeUtc(f)>start&&File.ReadAllText(f).Contains("Created and verified")?"Snapshot verified":"Review the diagnostic report";}}
 catch{}finally{running=false;}Post(()=>{filesAt=DateTime.MinValue;feedback=message;Notify(message);Tick();});});}


 static ToolStripMenuItem Find(string group,string name){
 if(menu==null)return null;var list=menu.Items;
 if(group!=""){var parent=list.OfType<ToolStripMenuItem>().FirstOrDefault(x=>x.Text==group||x.Text.StartsWith(group+"  •"));if(parent==null)return null;list=parent.DropDownItems;}
 return list.OfType<ToolStripMenuItem>().FirstOrDefault(x=>x.Text==name);}
 void TileAdd(string title,string sub,Action run,Color color,int toggle=-1,double pct=-1){
 items.Add(new Tile{name=title,value=sub,run=run,c=color,toggle=toggle,percent=pct});}
 void Link(string title,string sub,string path,Color color){TileAdd(title,sub,()=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true}),color);}
 void CheckBindings(){
 int old=page;checking=true;
 try{for(page=0;page<15;page++)Build();
 if(Find("Maintenance and backups","Run scheduled check now")==null)absent.Add("Diagnostics");
 File.WriteAllLines(Path.Combine(maintenance,"CenterBindings.txt"),new[]{"Missing = "+absent.Count}.Concat(absent).ToArray());}
 catch(Exception ex){Debug.WriteLine(ex);}finally{page=old;checking=false;Build();}}
 bool checking;
 List<string> absent=new List<string>();
 void Option(string title,string group,string key,Color c,bool? value=null,string hint=null){
 var ctl=Find(group,key);
 bool state=value??(ctl!=null&&ctl.Checked);
 if(checking&&ctl==null)absent.Add(group+"/"+key);
 TileAdd(title,ctl==null&&!testing?"Unavailable":hint??(state?"Enabled":"Disabled"),ctl==null?(Action)null:()=>ctl.PerformClick(),c,state?1:0);}
 static string F(double value,string suffix){return value<0?"N/A":value.ToString("0")+suffix;}
 string desc="";
 void Build(){
 items.Clear();
 var ram=d.mem>0?100*d.ram/d.mem:-1;
 string gameState=alert==null?"Automatic":alert.Detected!=""?alert.Detected:modes[alert.Choice];
 switch(page){
 case 0:
 desc=(Mission.Current==2||Mission.Current==4)?Mission.Title+"   /   CPU "+F(d.chip," °C")+"   /   GPU "+F(d.temp," °C"):Watch.Title+"    /    "+network;
 TileAdd("Processor",F(d.cpu,"%")+"   ·   "+F(d.chip," °C"),()=>Go(1),orange,-1,d.cpu);
 TileAdd("Graphics",F(d.gpu,"%")+"   ·   "+F(d.temp," °C"),()=>Schematic.Open(),mint,-1,d.gpu);
 TileAdd("Memory",ram<0?"Sampling":d.ram.ToString("0.0")+" / "+d.mem.ToString("0.0")+" GiB",()=>Go(1),violet,-1,ram);
 TileAdd("Captain’s dashboard","Log and daily briefing",()=>Captain.Open(),gold);
 TileAdd("Game library",gameState,()=>GameDeck.Open(),pink);
 TileAdd("Main engineering","Interactive ship schematic",()=>Schematic.Open(),blue);
 TileAdd("Voice computer",Voice.Listening,()=>Go(4),violet);
 TileAdd("Ship ambience",Ambience.State,()=>Go(5),orange);
 TileAdd("Maintenance",summary+"   ·   "+checkTime,()=>Go(8),mint);break;
 case 1:
 desc=network+"     /     Uptime   "+(d.uptime??"sampling");
 TileAdd("Ryzen 7 7800X3D",F(d.cpu,"%")+"    "+F(d.chip," °C"),()=>Schematic.Open(),orange,-1,d.cpu);
 TileAdd("RTX 4070 SUPER",F(d.gpu,"%")+"    "+F(d.temp," °C")+"    "+F(d.power," W"),()=>Schematic.Open(),mint,-1,d.gpu);
 TileAdd("DDR5 memory",ram<0?"Sampling":(d.mem-d.ram).ToString("0.0")+" GiB free",()=>Schematic.Open(),violet,-1,ram);
 for(int i=0;i<3;i++){var drive="CDE"[i]+@":\";TileAdd(new[]{"Windows   /   C","USS Apollo   /   D","USS Enterprise   /   E"}[i],d.disks[i]<0?"Unavailable":F(d.free[i]," GiB free"),()=>Process.Start("explorer.exe",drive),colors[3+i],-1,d.disks[i]*100);}
 TileAdd("Cooling","GPU fan  "+F(d.fan,"%")+"   ·   CPU  "+F(d.rpm," rpm"),()=>Schematic.Open(),gold);
 Link("Network",d.down<0?"Reading transfer rates":"↓ "+(d.down/125000).ToString("0.0")+"   ↑ "+(d.up/125000).ToString("0.0")+" Mb/s","ms-settings:network",blue);
 Option("Desktop sensor panel","","Show engineering panel",mint);
 TileAdd("Ship schematic","Open live station trends",()=>Schematic.Open(),blue);
 TileAdd("Bajor files","Browse the ship’s drives",()=>FleetMenu.Launch(""),orange);
 TileAdd("System controls","Open the LCARS settings panel",()=>FleetMenu.Launch("--systems"),violet);break;
 case 2:
 desc="Detection   /   "+gameState+"     ·     "+GameFocus.State;
 for(int i=0;i<3;i++)Option(modes[i],"Red Alert",new[]{"Automatic","Force on until Bridge exits","Off"}[i],colors[i],alert!=null&&alert.Choice==i,new[]{"Follow detected games","Until changed or Bridge exits","Disable automatic Red Alert"}[i]);
 Option("SignalRGB to tray",game,"Send SignalRGB to tray on game start",mint);
 Option("Launcher management",game,"Lower hidden launcher helper priority",violet);
 TileAdd("Stand down","Release the current alert",()=>alert.Command("stand down"),gold);
 TileAdd("Game library","Browse games and favorites",()=>GameDeck.Open(),orange);
 Link("Windows Game Mode","View system setting","ms-settings:gaming-gamemode",blue);
 Link("Game captures","Recording settings","ms-settings:gaming-gamedvr",mint);
 Link("Focus log",focusState,Path.Combine(maintenance,"Focus.log"),violet);
 Link("Post-EXPO results","Phase 24 report",Path.Combine(maintenance,@"Audit24\Phase24.txt"),gold);
 Link("Gaming benchmarks","Phase 22 comparison",recovery+@"\Phase22\Performance.html",pink);break;
 case 3:
 desc=Watch.Title+"    /    "+Lights.State;
 for(int i=0;i<4;i++)Option(new[]{"Auto watch","Day watch","Night watch","Original wallpaper"}[i],"Desktop themes",watches[i],colors[i],Watch.Choice==i,i==0?"Daylight from 7 am to 7 pm":Watch.Choice==i?"Selected":"Select theme");
 Option("Desktop animation","Animated desktop","Animate day and night",mint);
 Option("Gentle motion","Animated desktop","Gentle motion • no birds or meteors",violet);
 Option("Bridge lighting",voice,"Sync RGB with Bridge",mint,null,Lights.State);
 TileAdd("Resync lights","Reapply the current palette",()=>{Lights.Reset();Notify("Lighting refresh requested");},gold);
 Link("SignalRGB","Open device controls",Path.Combine(local,@"VortxEngine\SignalRgbLauncher.exe"),blue);
 Option("Starfleet emblem","","Show Starfleet emblem",gold);
 Option("LCARS taskbar","","Show LCARS panel",violet);
 Option("Taskbar icons","","Theme taskbar apps",orange);break;
 case 4:
 desc=Voice.Listening;
 Option("Microphone",voice,"Listen on default microphone",mint,Voice.ListeningOn);
 TileAdd(Voice.Silent?"Resume alerts":"Quiet mode",Voice.Silent?"Resume routine announcements":"Pause routine alerts for 30 min",()=>Voice.ToggleQuiet(),gold,Voice.Silent?1:0);
 TileAdd("Clear conversation","Forget the previous AI exchange",()=>{Voice.ClearMemory();Notify("Conversation cleared");},pink);
 TileAdd("Daily briefing","Read aloud on request",()=>Captain.RequestBrief(),violet);
 TileAdd("Captain’s log","Open the personal dashboard",()=>Captain.Open(),gold);
 Link("Audio devices","Windows sound settings","ms-settings:sound",blue);
 TileAdd("Ask a question","“Computer, question” • wait for chirp",null,mint);
 TileAdd("Continue a conversation","“Computer, follow up”",null,violet);
 TileAdd("Read live telemetry","“Computer, status report”",null,orange);
 TileAdd("Local inference",File.Exists(Path.Combine(local,@"BajorAI\qwen.gguf"))?"Qwen model installed":"Model missing",null,blue);
 TileAdd("Offline transcription",File.Exists(Path.Combine(local,@"BajorAI\base.en.bin"))?"Whisper model installed":"Model missing",null,blue);
 TileAdd("Voice alerts","Choose announcement types",()=>Go(6),mint);break;
 case 5:
 desc=Ambience.State+"    /    Pauses during games, lock and sleep";
 for(int i=0;i<7;i++)Option(new[]{"Ship sounds","Soft mix","Standard mix","Full mix","Ventilation","Console tones","Shuttle flybys"}[i],"Ship ambience",sound[i],colors[i],Ambience.Choice(i),i>=1&&i<=3?(Ambience.Choice(i)?"Selected":"Select volume"):i==5?"Day watch only":i==6?"Sound and lights":null);
 Option("Sleep cue","Sleep and wake sounds","Play on sleep",violet);
 Option("Wake cue","Sleep and wake sounds","Play on wake",mint);
 Option("Lock cue","Lock and unlock sounds","Play on lock",blue);
 Option("Unlock cue","Lock and unlock sounds","Play on unlock",mint);
 Link("Volume mixer","Adjust individual app levels","ms-settings:apps-volume",gold);break;
 case 6:
 desc="Routine announcements respect quiet mode. Thermal and memory warnings can still sound.";
 string[] warnings={"Link lost","Link restored","CPU temperature","GPU temperature","Storage","Memory","Download complete"};
 for(int i=0;i<warnings.Length;i++)Option(warnings[i],"Computer monitoring",warnings[i],colors[i]);
 Option("USB connected","USB device sounds","Play on connection",blue);
 Option("USB disconnected","USB device sounds","Play on disconnection",gold);
 Option("Bluetooth connected","Bluetooth device sounds","Play on connection",mint);
 Option("Bluetooth disconnected","Bluetooth device sounds","Play on disconnection",violet);
 TileAdd("Session sounds","Power and gaming announcements",()=>Go(9),pink);break;
 case 7:
 desc=security;
 string[] labels={"Real-time protection","Tamper protection","Firewall","Security intelligence","Last quick scan","Unwanted apps","Windows Update","Defender detections"};
 for(int i=0;i<8;i++){bool issue=protection[i]=="Disabled"||protection[i]=="Restart required"||protection[i]=="Audit only"||i==2&&!protection[i].StartsWith("3")||i==7&&!protection[i].StartsWith("0 ");
 Link(labels[i],protection[i],i==6?"ms-settings:windowsupdate":i==2?"windowsdefender://network":"windowsdefender:",issue?orange:colors[i]);}
 TileAdd("Refresh status",busySecurity?"Checking…":"Read current Windows status",()=>Security(),mint);
 Link("Windows Security","Protection and scan controls","windowsdefender:",mint);
 Link("Check for updates","Open Windows Update","ms-settings:windowsupdate",blue);
 Link("Security report","Phase 25 audit",Path.Combine(maintenance,@"Audit25\Phase25.txt"),violet);break;
 case 8:
 desc=summary+"    /    "+checkTime+"    /    "+disk+" on D";
 TileAdd("Create snapshot",running?"Backup in progress…":feedback==""?"Bajor setup and preferences":feedback,()=>Backup(),mint);
 Link("Latest snapshots",backup,snapshots,gold);
 Link("Recovery archives","USS Apollo   /   D",recovery,blue);
 TileAdd("Run diagnostics","Check Bridge and verify backup",()=>{if(running||RedAlert.Active||RedAlert.GamingNow){Notify("Wait until gaming or backup ends");return;}Find("Maintenance and backups","Run scheduled check now").PerformClick();Notify("Scheduled check requested");filesAt=DateTime.MinValue;},violet);
 Link("Diagnostic report",summary,Path.Combine(maintenance,"Status.txt"),mint);
 Link("Check history","Recent maintenance results",Path.Combine(maintenance,"History.txt"),gold);
 Link("Recovery guide","Restore selected components",recovery+@"\Phase20\Readme.txt",blue);
 Link("Memory diagnostics","Last boot test",Path.Combine(maintenance,@"Audit24\BootResult.txt"),violet);
 Link("Windows recovery","View Windows recovery options","ms-settings:recovery",pink);
 TileAdd("Backup policy","Daily   ·   14 retained snapshots",null,orange);
 TileAdd("Scope","No game saves or personal files",null,mint);
 TileAdd("Maintenance schedule","Sign-in + every four hours",null,gold);break;
 case 14:AwayItems();break;
 case 13:ChartItems();break;
 case 12:
 desc=Dusk.HoloState+"    /    "+(Live.Weather==""?"Weather unavailable":Live.Weather)+"    /    Ambience: "+Ambience.State;
 for(int j=0;j<8;j++){int i=j;TileAdd(Holo.Names[i],Holo.Descriptions[i],()=>Holo.Change(i),new[]{mint,gold,violet,blue,pink,mint,blue,violet}[i],Holo.Enabled&&Holo.Pick==i?1:0);}
 TileAdd("Local weather","Bajor and Night Watch",()=>Holo.Change(8),mint,Holo.Weather?1:0);
 TileAdd("Frame rate",new[]{"Eco   /   10 fps","Balanced   /   20 fps","Smooth   /   30 fps"}[Holo.Quality],()=>Holo.Change(9),blue);
 TileAdd("Effect density",new[]{"Subtle","Standard","Rich"}[Holo.Intensity],()=>Holo.Change(10),gold);
 TileAdd("Environmental effects","Esc returns to Mission Control",()=>Holo.Change(11),orange,Holo.Enabled?1:0);
 TileAdd("Stellar navigation","Galaxy map   /   N",()=>Go(13),gold);break;
 case 10:
 desc=Mission.Title+"    /    "+Mission.Reason+"    /    "+(Mission.Manual<0?"No manual profile":"Selected: "+Mission.Names[Mission.Manual]);
 for(int j=0;j<7;j++){int i=j;
 TileAdd(Mission.Names[i],Mission.Shade(i)+"   ·   "+(i==2||i==4?"2s sensor checks":Mission.Hint[i]),()=>Mission.Pick(i),Tint(i),Mission.Current==i?1:0);}
 TileAdd("Automatic mode","Clear override, enable game rules",()=>Mission.Auto(),mint);
 TileAdd("Edit profiles","Lighting, sound and performance",()=>{edit=Mission.Current;Go(11);},gold);
 TileAdd("App switching","Media and science apps",()=>{Mission.Apps=!Mission.Apps;Mission.Save();},blue,Mission.Apps?1:0);
 TileAdd("Night schedule","22:00 – 07:00   /   local time",()=>{Mission.Nights=!Mission.Nights;Mission.Save();},violet,Mission.Nights?1:0);
 TileAdd("Holodeck",Holo.Enabled?Holo.Names[Holo.Scene]:"Effects off",()=>Go(12),orange);break;
 case 11:
 desc="Editing   /   "+Mission.Names[edit]+"    ·    Saved locally    /    Voice: Computer, "+Mission.Commands[edit];
 TileAdd("Previous profile",Mission.Names[(edit+6)%7],()=>edit=(edit+6)%7,gold);
 TileAdd(Mission.Names[edit],"Apply this profile",()=>Mission.Pick(edit),Tint(edit));
 TileAdd("Next profile",Mission.Names[(edit+1)%7],()=>edit=(edit+1)%7,gold);
 TileAdd("Lighting palette",Mission.Shade(edit)+"   /   click to cycle",()=>Mission.Edit(edit,0),Tint(edit));
 Setting("Quiet announcements","Keep critical warnings",8);
 Setting("Pause ambience","Keep saved volume",16);
 Setting("Pause desktop motion","Keep wallpaper",32);
 Setting("Game focus","Use gaming helper preferences",64);
 TileAdd("Restore profile defaults","Only this profile",()=>Mission.Edit(edit,-1),orange);
 TileAdd("Mode announcements","Outside quiet modes",()=>{Mission.Speech=!Mission.Speech;Mission.Save();},orange,Mission.Speech?1:0);
 TileAdd("Game preferences","Red Alert and background apps",()=>Go(2),pink);
 TileAdd("Mission Control","Return to modes",()=>Go(10),mint);break;
 case 9:
 desc="System and Red Alert voice cues";
 Option("Sign out","","Play on sign-out",orange);
 Option("Shutdown","","Play Goodnight on shutdown",pink);
 Option("Restart","","Play Reinitializing systems on restart",blue);
 Option("Red Alert entry","Red Alert","Announce Red Alert",pink);Option("Stand-down cue","Red Alert","Announce stand-down",mint);TileAdd("Alerts","Return to announcements",()=>Go(6),gold);break;
 }
 }


 float ScaleUI{get{return Math.Min(ClientSize.Width/1160f,ClientSize.Height/710f);}}
 int edit;
 static Color Tint(int i){int v=Mission.ColorOf(i);return v==0?dim:v==0x170529?violet:v==0x102338?blue:H(v);}
 void Setting(string name,string sub,int bit){bool forced=edit==1&&bit!=64;
 TileAdd(name,forced?"Required during Red Alert":sub,forced?(Action)null:()=>Mission.Edit(edit,bit),mint,forced||Mission.Flag(edit,bit)?1:0);}
 public static void Holodeck(){Open();if(instance!=null)instance.Go(12);}
 public static void Missions(){Open();if(instance!=null)instance.Go(10);}
 void Go(int n){page=n;focus=hover=-1;items.Clear();if(!testing)Tick();Invalidate();}
 Rectangle Tab(int i){return new Rectangle(20,109+56*i,185,51);}
 void LayoutItems(){if(page==14){AwayLayout();return;}if(page==13){ChartLayout();return;}
 int h=page==0?103:109;int y=page==0?315:194;
 for(int i=0;i<items.Count;i++)items[i].area=page==12&&i==12?new Rectangle(838,86,296,94):new Rectangle(226+(i%3)*306,y+i/3*(h+9),296,h);}
 int Hit(Point q){
 float k=ScaleUI;if(k<=0)return -1;
 var p=new Point((int)((q.X-ClientSize.Width*.5)/k+580),(int)((q.Y-ClientSize.Height*.5)/k+355));
 if(new Rectangle(20,613,185,76).Contains(p)||new Rectangle(792,18,342,60).Contains(p))return 99;for(int i=0;i<9;i++)if(Tab(i).Contains(p))return i;
 for(int i=0;i<items.Count;i++)if(items[i].run!=null&&items[i].area.Contains(p))return i+9;
 return -1;}
 void Fire(int i){
 if(i==99){Go(10);return;}if(i<0)return;if(i<9){Go(i);return;}
 try{if(i-9<items.Count&&items[i-9].run!=null)items[i-9].run();}
 catch{Notify("Unable to open this control. Check the application or drive.");}Invalidate();}
 protected override void OnMouseMove(MouseEventArgs e){var n=Hit(e.Location);if(n==hover)return;hover=n;focus=-1;Cursor=n==-1?Cursors.Default:Cursors.Hand;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();}
 protected override void OnMouseClick(MouseEventArgs e){if(e.Button==MouseButtons.Left)Fire(Hit(e.Location));}
 protected override bool ProcessCmdKey(ref Message m,Keys k){
 if(k==Keys.A){Go(14);return true;}if(k==Keys.N){Go(13);return true;}if(k==Keys.H){Go(12);return true;}if(k==Keys.M){Go(10);return true;}if(k==Keys.Escape){if(page==14)Go(13);else if(page==13)Go(12);else if(page>=11)Go(10);else if(page==9)Go(6);else Close();return true;}
 if(k>=Keys.D1&&k<=Keys.D9){Go((int)k-49);return true;}
 if(k==Keys.Tab||k==(Keys.Tab|Keys.Shift)){
 int len=items.Count+9;if(focus<0)focus=k==Keys.Tab?-1:0;
 do{focus=(focus+(k==Keys.Tab?1:len-1))%len;}while(focus>=9&&items[focus-9].run==null);Invalidate();return true;}
 if(k==Keys.Enter||k==Keys.Space){Fire(focus);return true;}
 return base.ProcessCmdKey(ref m,k);}
 void R(Graphics g,Color c,int x,int y,int w,int h,int radius=0){
 if(w<=0||h<=0)return;using(var b=new SolidBrush(c)){
 if(radius==0){g.FillRectangle(b,x,y,w,h);return;}
 int a=2*Math.Min(radius,Math.Min(w,h)/2);
 using(var path=new GraphicsPath()){path.AddArc(x,y,a,a,180,90);path.AddArc(x+w-a,y,a,a,270,90);path.AddArc(x+w-a,y+h-a,a,a,0,90);path.AddArc(x,y+h-a,a,a,90,90);path.CloseFigure();g.FillPath(b,path);}}}
 void Txt(Graphics g,string s,Font f,Color c,int x,int y,int w,int h,bool right=false){
 using(var b=new SolidBrush(c))using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=right?StringAlignment.Far:StringAlignment.Near,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(s??"—",f,b,new RectangleF(x,y,w,h),fmt);}
 void Hero(Graphics g){
 if(artScene!=Watch.Scene){try{using(var src=new Bitmap(Watch.Art)){
 var bmp=new Bitmap(908,205);using(var bg=Graphics.FromImage(bmp)){bg.InterpolationMode=InterpolationMode.HighQualityBicubic;int h=src.Width*205/908;bg.DrawImage(src,new Rectangle(0,0,908,205),new Rectangle(0,(int)((src.Height-h)*.46),src.Width,h),GraphicsUnit.Pixel);}
 if(art!=null)art.Dispose();art=bmp;}}catch{}artScene=Watch.Scene;}
 if(art!=null)g.DrawImage(art,new Rectangle(226,100,908,205));
 using(var wash=new LinearGradientBrush(new Rectangle(225,100,910,205),Color.FromArgb(250,8,14,29),Color.FromArgb(10,8,14,29),0f)){g.FillRectangle(wash,226,100,908,205);}
 Txt(g,"SECTOR  001    /    BAJOR",mono,gold,251,119,380,28);
 Txt(g,"Welcome, Captain",display,white,248,154,520,64);
 Txt(g,desc,body,white,250,224,520,30);
 R(g,mint,254,270,88,6);R(g,blue,348,270,35,6);R(g,violet,389,270,144,6);}
 void Draw(Graphics g){
 g.Clear(ink);float k=ScaleUI;if(k<=0)return;g.TranslateTransform((ClientSize.Width-1160*k)/2,(ClientSize.Height-710*k)/2);g.ScaleTransform(k,k);
 g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
 Build();LayoutItems();int active=page>=10?0:page==9?6:page;
 Color accent=RedAlert.Active?red:colors[active];
 R(g,accent,20,18,185,78,37);R(g,accent,105,18,100,78);R(g,accent,85,82,120,20);R(g,accent,200,18,118,18);
 R(g,ink,205,36,124,66,25);
 Txt(g,"LCARS",heading,ink,43,31,92,42);Txt(g,"30",mono,ink,134,38,53,28,true);
 R(g,blue,325,18,36,18);R(g,violet,368,18,152,18);R(g,mint,527,18,240,18);
 Txt(g,"Starfleet Command Center",heading,white,226,45,392,41);
 Txt(g,DateTime.Now.ToString("ddd  dd MMM    HH:mm").ToUpperInvariant(),mono,dim,527,48,240,32,true);
 var activeColor=Mission.Current==1?pink:Mission.Current==2?blue:Tint(Mission.Current);
 R(g,activeColor,792,18,342,60,30);
 Txt(g,Mission.Title.ToUpperInvariant(),heading,ink,815,25,218,45);
 Txt(g,"MODE  M",mono,ink,1023,29,88,37,true);
 for(int i=0;i<9;i++){
 var b=Tab(i);var c=i==active?white:hover==i?white:colors[i];
 R(g,c,b.X,b.Y,b.Width,b.Height);if(i==active){R(g,ink,20,b.Y,10,b.Height);R(g,colors[i],30,b.Y,8,b.Height);}
 Txt(g,(i+1).ToString("00"),mono,ink,40,b.Y,29,b.Height);Txt(g,sections[i],nav,ink,65,b.Y,132,b.Height,true);}
 R(g,accent,20,613,185,76,34);R(g,accent,20,613,185,33);R(g,accent,108,651,97,38);R(g,accent,199,672,110,17);
 Txt(g,"MISSIONS   /   M",nav,ink,38,619,155,47,true);
 if(page==14)AwayPaint(g);else if(page==13)ChartPaint(g);else if(page==0)Hero(g);
 else{Txt(g,captions[page],display,white,224,93,890,57);Txt(g,desc,small,dim,227,148,page==12?602:904,34);R(g,accent,226,183,908,3);}
 for(int i=0;i<items.Count;i++){
 if(page>=13)break;var item=items[i];var b=item.area;int x=b.X,y=b.Y;bool hot=i+9==hover;
 R(g,hot?hovered:panel,x,y,b.Width,b.Height,13);R(g,item.c,x,y,8,b.Height,4);
 bool progress=item.percent>=0;bool toggle=item.toggle>=0;
 Txt(g,item.name,body,white,x+18,y+11,toggle?219:246,32);
 if(toggle){
 R(g,item.toggle==1?mint:H(0x445677),x+241,y+17,40,21,10);R(g,item.toggle==1?ink:white,x+(item.toggle==1?263:244),y+20,15,15,8);
 }else if(item.run!=null)Txt(g,"↗",body,item.c,x+260,y+11,23,32);
 Txt(g,item.value,page==0&&i<3?nav:small,progress?item.c:dim,x+18,y+43,264,35);
 if(progress){R(g,H(0x32455e),x+21,y+85,253,6);R(g,item.c,x+21,y+85,(int)(253*Math.Min(100,item.percent)/100),6);}
 if(!progress&&item.value!=null&&item.value.Length>33&&hot)Txt(g,item.value,small,white,322,654,810,38);
 }
 if(focus>=0&&(focus<9||focus-9<items.Count)){var b=focus<9?Tab(focus):items[focus-9].area;b.Inflate(-3,-3);using(var p=new Pen(focus<9?ink:white,2))g.DrawRectangle(p,b);}
 bool textLong=hover>=9&&hover-9<items.Count&&items[hover-9].value!=null&&items[hover-9].value.Length>33&&items[hover-9].percent<0;
 if(!textLong){string foot=DateTime.Now<clearAt?notice:sampleAt!=DateTime.MinValue&&DateTime.Now-sampleAt>TimeSpan.FromSeconds(12)?"Telemetry paused or delayed":"A  AWAY   N  CHART   H  HOLODECK   M  MODES   1–9  SECTIONS   ESC  BACK";
 Txt(g,foot,mono,DateTime.Now<clearAt?gold:dim,322,657,665,35);
 R(g,violet,995,672,43,17);R(g,accent,1044,672,90,17,8);}
 }
 protected override void OnPaint(PaintEventArgs e){Draw(e.Graphics);}
 public static int Check(){
 using(var f=new Center(true))using(var reader=new Telemetry()){
 reader.Read();T.Thread.Sleep(1050);f.d=reader.Read();f.network=StationMonitor.Network;f.sampleAt=DateTime.Now;f.Files();f.protection=Probe();f.security="Checked "+DateTime.Now.ToString("HH:mm:ss");
 for(int j=0;j<15;j++){f.Go(j);using(var bmp=new Bitmap(1160,710)){using(var g=Graphics.FromImage(bmp))f.Draw(g);
 if(f.items.Count==0||f.items.Count>15)return 211;
 if(f.items.Any(x=>x.area.Bottom>660))return 212;
 if(j==14||j==13)bmp.Save("Center"+j+".png");}}
 File.WriteAllLines("CenterCheck.txt",f.protection);f.Release();return 0;}}
}













