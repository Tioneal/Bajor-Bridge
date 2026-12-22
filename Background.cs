using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using Microsoft.Win32;
using System.Runtime.InteropServices;
static class GameFocus {
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 static readonly string home=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BajorMaintenance");
 static readonly string signalHome=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VortxEngine")+@"\";
 static readonly Dictionary<int,Process> parked=new Dictionary<int,Process>();
 static volatile bool reduce=!File.Exists(Path.Combine(home,"Focus.disabled")),tray=!File.Exists(Path.Combine(home,"TrayRGB.disabled")),gaming,stop;
 static volatile string status="Standing by";
 static Thread worker;
 static AutoResetEvent change=new AutoResetEvent(false);
 static bool sent;
 static readonly object fileGate=new object();
 public static void Note(string text){
 try{lock(fileGate){string f=Path.Combine(dir,"Focus.log");if(File.Exists(f)&&new FileInfo(f).Length>65536)File.WriteAllText(f,"");File.AppendAllText(f,DateTime.Now.ToString("s")+"  "+text+Environment.NewLine);}}catch{}}
 static void Preference(string n,bool value){try{string f=Path.Combine(home,n+".disabled");if(value){if(File.Exists(f))File.Delete(f);}else File.WriteAllText(f,"off");}catch{Note("Could not save "+n);}change.Set();}
 public static void Setup(ContextMenuStrip menu){
 var group=new ToolStripMenuItem("Gaming background controls");
 var log=group.DropDownItems.Add(status);log.Enabled=false;
 var rgb=new ToolStripMenuItem("Send SignalRGB to tray on game start"){Checked=tray,CheckOnClick=true};
 var apps=new ToolStripMenuItem("Lower hidden launcher helper priority"){Checked=reduce,CheckOnClick=true};
 group.DropDownItems.Add(rgb);group.DropDownItems.Add(apps);
 rgb.Click+=(s,e)=>{tray=rgb.Checked;Preference("TrayRGB",tray);};
 apps.Click+=(s,e)=>{reduce=apps.Checked;Preference("Focus",reduce);};
 group.DropDownOpening+=(s,e)=>log.Text=status;
 menu.Items.Insert(0,group);
 worker=new Thread(Loop){IsBackground=true,Name="Bajor gaming controls",Priority=ThreadPriority.BelowNormal};worker.Start();}
 public static string State{get{return status;}} public static void Set(bool value){if(gaming!=value){gaming=value;change.Set();}}
 public static void End(){stop=true;change.Set();if(worker!=null)worker.Join(2500);}
 static bool Helper(string exe){
 string path=exe.ToLowerInvariant();
 return (path.EndsWith(@"\steamwebhelper.exe")&&path.Contains(@"\steam\bin\cef\"))||
 (path.EndsWith(@"\epicwebhelper.exe")&&path.Contains(@"\epic games\launcher\"));}
 static bool Lower(Process p){
 if(p.PriorityClass!=ProcessPriorityClass.Normal)return false;
 p.PriorityClass=ProcessPriorityClass.BelowNormal;parked.Add(p.Id,p);return true;}
 static void Restore(bool all,int foreground){
 foreach(int id in new List<int>(parked.Keys)){
 Process p=parked[id];try{
 if(!p.HasExited){
 p.Refresh();if(!all&&id!=foreground&&p.MainWindowHandle==IntPtr.Zero)continue;
 if(p.PriorityClass==ProcessPriorityClass.BelowNormal)p.PriorityClass=ProcessPriorityClass.Normal;}
 }catch{Note("Helper priority restoration unavailable");}
 p.Dispose();parked.Remove(id);}}
 static void Scan(int fg){
 foreach(var name in new[]{"steamwebhelper","EpicWebHelper"})foreach(var p in Process.GetProcessesByName(name)){
 bool keep=false;
 try{if(!parked.ContainsKey(p.Id)&&p.Id!=fg&&p.MainWindowHandle==IntPtr.Zero&&Helper(p.MainModule.FileName))keep=Lower(p);}catch{}finally{if(!keep)p.Dispose();}}}
 static void Minimize(int fg){
 if(!String.Equals(Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\WhirlwindFX\SignalRgb\window","ExitOnClose",null)),"false",StringComparison.OrdinalIgnoreCase))return;
 foreach(var p in Process.GetProcessesByName("SignalRgb"))using(p){
 if(p.Id!=fg&&p.MainWindowHandle!=IntPtr.Zero&&p.MainWindowTitle=="SignalRgb"&&p.MainModule.FileName.StartsWith(signalHome,StringComparison.OrdinalIgnoreCase)){
 if(p.CloseMainWindow()){sent=true;Note("Requested SignalRGB tray mode");}}}}
 static void Loop(){
 int ticks=0;
 try{while(!stop){
 try{int fg;GetWindowThreadProcessId(GetForegroundWindow(),out fg);
 Restore(!gaming||!reduce,fg);
 if(!gaming){ticks=0;sent=false;status="Standing by";}
 else{
 if(reduce)Scan(fg);
 if(RedAlert.GamingNow&&tray&&!sent&&ticks<3)Minimize(fg);ticks++;
 status="Gaming   /   "+parked.Count+" helpers lowered";}}
 catch{Note("Background check skipped");}
 change.WaitOne(gaming?(ticks<3?2500:10000):30000);
 }}finally{Restore(true,-1);}}
 public static int Test(){
 if(Helper(@"C:\Windows\explorer.exe")||!Helper(@"C:\Program Files (x86)\Steam\bin\cef\win64\steamwebhelper.exe")||!Helper(@"C:\Epic Games\Launcher\Engine\Binaries\Win64\EpicWebHelper.exe"))return 82;
 var p=Process.GetCurrentProcess();if(p.PriorityClass!=ProcessPriorityClass.Normal)return 83;
 if(!Lower(p))return 84;
 bool ok=Process.GetCurrentProcess().PriorityClass==ProcessPriorityClass.BelowNormal;
 Restore(true,-1);return ok&&Process.GetCurrentProcess().PriorityClass==ProcessPriorityClass.Normal?0:85;}
}


