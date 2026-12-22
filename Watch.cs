using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
static class Watch {
 const int Night=0,Day=1,Alert=2;
 const string key=@"HKEY_CURRENT_USER\Control Panel\Desktop";
 static readonly string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DesktopPersonalization");
 static readonly string prefs=Path.Combine(home,"Bridge","DesktopWatch.txt");
 static readonly string[] files={"Bajor.png","Bajor-Day.png","Bajor-Alert.png","Orbit28.png","Transit28.png","Cinema28.png","System29-2.png","System29-3.png","System29-4.png","System29-5.png","System29-6.png","System29-7.png","System29-8.png","System29-9.png","Site30-0.png","Site30-1.png","Site30-2.png","Site30-3.png","Site30-4.png","Site30-5.png","Site30-6.png","Site30-7.png","Site30-8.png","Site30-9.png"};
 static readonly string[] titles=new string[]{"Night watch","Day watch","Red Alert","Deep space","Transit","Cinema","Earth","Vulcan","Andoria","Risa","Deep Space Nine","Romulus","The Badlands","Delta Quadrant"}.Concat(Away.Sites).ToArray();
 static readonly string[] options={"Automatic   •   7 AM – 7 PM daylight","Day","Night","Original wallpaper only"};
 static readonly string[][] palettes={
 new[]{"FFBF83","9EBDF5","C9AAF2","8CDACD","A7B9FF","7EDACB","FFAC90","CBAAFB","FBC775","FFD39E","A7B9FF","FFAC90","8CDACD","C9AAF2"},
 new[]{"FFCF78","8FE5CF","8BCFFF","B4E692","80D8CE","FFE39A","83C9F2","AFE5BB","FFD17B","B6DEFC","8FE1CB","FFCF85","95CFEC","FFE4A8"},
 new[]{"FF736B","FFACA0","FF8B62","FFD19E","FFADA5","F9887D","FFBF82","FF947C","FF8C8C","FFD3AE","FC857A","FFAC96","FFC18E","FF8377"}};
 static volatile int mode,scene;
 static volatile bool ended;
 static volatile string info="Checking desktop";
 static readonly object gate=new object();
 static System.Threading.Timer clock;
 static Control owner;
 static EventWaitHandle ready;
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool SystemParametersInfo(int action,int arg,string path,int flags);
 public static int Choice{get{return mode;}} public static int Scene{get{return scene;}}
 public static bool Daylight{get{return scene==Day;}}
 public static string Band(int i){return palettes[scene>2?0:scene][i];}
 public static Color ColorAt(int i){return ColorTranslator.FromHtml("#"+Band(i));}
 public static string Title{get{return titles[scene];}}
 public static string Art{get{return Path.Combine(home,files[scene]);}}
 static int Resolve(int hr,int choice,bool red){
 if(choice==3)return Night;
 if(red)return Alert;
 return choice==1||(choice==0&&hr>=7&&hr<19)?Day:Night;}
 static string Current(){return Registry.GetValue(key,"Wallpaper","") as string;}
 static bool Same(string x,string y){return string.Equals(x,y,StringComparison.OrdinalIgnoreCase);}
 public static bool Managed(){try{return Owned(Current());}catch{return false;}} static bool Owned(string path){foreach(string f in files)if(Same(path,Path.Combine(home,f)))return true;return false;}
 public static bool Motion(string f){return Owned(f);}
 static void Set(string path){if(!File.Exists(path))throw new FileNotFoundException(Path.GetFileName(path));
 if(!SystemParametersInfo(20,0,path,3))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());}
 static void Refresh(bool explicitChoice){
 lock(gate){if(ended)return;
 try{
 var previous=Current();if(!Owned(previous)&&!explicitChoice){info="Paused • another wallpaper selected";return;}
 int target=Resolve(DateTime.Now.Hour,Mission.Current==5&&mode!=3?2:mode,RedAlert.Active);
 target=Holo.Back(target);string file=Path.Combine(home,files[target]);
 if(!Same(previous,file))Set(file);
 if(!Same(Current(),file)){info="Wallpaper change pending";return;}
 if(scene!=target){scene=target;if(owner!=null&&owner.IsHandleCreated)owner.BeginInvoke(new Action(()=>owner.Invalidate()));}
 info=Title+(RedAlert.Active&&mode!=3?"   •   temporary":"");
 if(ready!=null)ready.Set();
 }catch(Exception ex){info="Theme unavailable • "+ex.Message;}
 }}
 public static void Sync(){if(clock!=null&&!ended)ThreadPool.QueueUserWorkItem(_=>Refresh(false));}
 public static void Select(int choice){
 mode=choice;try{File.WriteAllText(prefs,choice.ToString());}catch{}
 ThreadPool.QueueUserWorkItem(_=>Refresh(true));}
 public static void Setup(ContextMenuStrip menu,Control c){
 owner=c;int val;
 try{if(File.Exists(prefs)&&int.TryParse(File.ReadAllText(prefs),out val)&&val>=0&&val<4)mode=val;}catch{}
 ready=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\BajorWatch_"+System.Diagnostics.Process.GetCurrentProcess().Id);
 var sub=new ToolStripMenuItem("Desktop themes");menu.Items.Insert(1,sub);
 var state=sub.DropDownItems.Add(info);sub.DropDownItems.Add(new ToolStripSeparator());
 var items=new ToolStripMenuItem[4];
 for(int i=0;i<items.Length;i++){int n=i;var item=new ToolStripMenuItem(options[i]);items[i]=item;item.Click+=(s,e)=>Select(n);sub.DropDownItems.Add(item);}
 sub.DropDownOpening+=(s,e)=>{state.Text=info;for(int i=0;i<4;i++)items[i].Checked=i==mode;};
 clock=new System.Threading.Timer(_=>Refresh(false),null,0,15000);
 }
 public static void Close(){ended=true;if(clock!=null)clock.Dispose();}
 public static int Check(bool live){
 try{
 for(int h=0;h<24;h++)for(int m=0;m<4;m++){
 int target=m==3?0:m==2?0:m==1?1:h<7||h>18?0:1;
 if(Resolve(h,m,false)!=target||Resolve(h,m,true)!=(m==3?0:2)||Resolve(h,m,false)!=target)return 111;}
 foreach(string f in files)using(var b=new Bitmap(Path.Combine(home,f)))if(b.Width!=1672||b.Height!=941)return 112;
 foreach(int test in new[]{Day,Night}){scene=test;if(!Dusk.CheckMotion())return 116;}
 if(live){
 var old=Current();if(!Owned(old))return 113;
 try{foreach(int target in new[]{Day,Alert,Night}){var path=Path.Combine(home,files[target]);Set(path);Thread.Sleep(1700);Console.WriteLine(Current());if(!Same(Current(),path))return 114;}}
 finally{if(!Same(Current(),old))Set(old);}}
 return 0;}catch(Exception ex){Console.WriteLine(ex.ToString());return 115;}}
}










