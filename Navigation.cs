using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Windows.Forms;
using System.Media;
using T=System.Threading;
static class Nav{
 public static readonly string[] Names={"Deep Space","Bajor","Earth","Vulcan","Andoria","Risa","Deep Space Nine","Romulus","The Badlands","Delta Quadrant"};
 public static readonly int[] Rgb={0x5148BC,0x00B5A6,0x287BFF,0xFF4613,0x6DE1FF,0xFFAF47,0xAD50FF,0x00DA78,0xFF2605,0xFF69B9};
 public static readonly string[] Detail={"Outer orbit","Countryside","Blue ocean world","Desert orbit","Polar aurora","Island seas","Wormhole approach","Emerald orbit","Plasma storms","Ringed world"};
 public static readonly string[] Courses=Names.Select(x=>"set course for "+x.ToLowerInvariant()).ToArray();
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory,file=Path.Combine(root,"Navigation29.ini"),log=Path.Combine(root,"Travel29.txt");
 static Random random=new Random();
 public static volatile int Location,Target=-1;
 public static volatile bool Sound=true;
 public static string Message="Select a system, then engage   /   Explore picks an unvisited destination first";
 static int visited=1,serial;
 static Timer timer;
 static Stopwatch clock=new Stopwatch();
 public static bool Flying{get{return Target>=0;}}
 public static double Progress{get{return Math.Min(1,clock.Elapsed.TotalSeconds/6);}}
 public static bool Block{get{return Voice.BlockBrief||RedAlert.GamingNow||RedAlert.Active||Mission.Warning||Mission.Still||Mission.Current==4;}}
 public static bool Active{get{return Holo.Enabled&&Holo.Pick==2&&Mission.Current!=6&&!RedAlert.Active;}}
 public static int Screen(int id){return id==0?3:id==1?0:id+4;}
 public static bool Seen(int id){return (visited&(1<<id))!=0;}
 public static void Load(){
 try{var a=File.ReadAllLines(file);int id=int.Parse(a[0]);if(id>=0&&id<10)Location=id;visited=int.Parse(a[1])|1;Sound=a[2]=="1";}catch{}
 if(!File.Exists(file))Save();
 timer=new Timer{Interval=50};timer.Tick+=(s,e)=>Pulse();}
 public static void Save(){try{File.WriteAllLines(file,new[]{Location.ToString(),visited.ToString(),Sound?"1":"0"});}catch{Message="Unable to save navigation preferences";}}
 public static void Reset(int env){if(env<8||env==11)Cancel();if(env==1||env==2){Location=env==1?1:0;Save();}}
 public static void Log(){if(File.Exists(log))Process.Start("notepad.exe","\""+log+"\"");else Message="Travel log opens after the first arrival";}
 public static void Explore(){int[] all=Enumerable.Range(0,10).Where(i=>i!=Location).ToArray(),fresh=all.Where(i=>!Seen(i)).ToArray();var pool=fresh.Length>0?fresh:all;Start(pool[random.Next(pool.Length)]);}
 public static void Cancel(){if(!Flying)return;timer.Stop();Target=-1;serial++;Message="Course cancelled";Watch.Sync();Center.RefreshNav();}
 public static void Start(int id){
 if(id<0||id>=10||Flying)return;
 if(Block||Watch.Choice==3||!Watch.Managed()){Message="Travel paused by mode, alerts or wallpaper settings";Center.RefreshNav();return;}
 Away.Reset();Target=id;serial++;Message="Course plotted   /   "+Names[id];clock.Restart();timer.Start();Watch.Sync();Center.RefreshNav();Cue(10,"Course plotted, Captain.");}
 static void Pulse(){
 if(Block||Watch.Choice==3){Cancel();return;}
 if(Progress<1){Center.RefreshNav();return;}
 timer.Stop();int id=Target;Location=id;visited|=1<<id;Holo.Pick=id==1?1:2;Holo.Enabled=true;Target=-1;
 Away.Reset();Message="Arrived   /   "+Names[id];Save();Holo.Save();
 try{File.AppendAllText(log,DateTime.Now.ToString("yyyy-MM-dd  HH:mm:ss")+"    "+Names[id]+Environment.NewLine);}catch{Message="Arrival saved, travel log unavailable";}
 Cue(id,"Arriving at "+Names[id]+", Captain.");Center.RefreshNav();}
 static void Cue(int i,string words){
 int job=serial;
 T.ThreadPool.QueueUserWorkItem(_=>{try{lock(AlertSounds.gate){
 if(job!=serial||!Sound||Block||Voice.Silent||Mission.Quiet||Captain.Reading)return;
 if(i==10)Voice.NavLine(words);
 if(job!=serial||Block||!Sound)return;
 using(var p=new SoundPlayer(Path.Combine(root,"Nav29-"+i+".wav")))p.PlaySync();
 if(i!=10&&job==serial&&!Block&&Sound)Voice.NavLine(words);
 }}catch{}});}
 public static void Overlay(Graphics g,double t){
 if(!Active||Flying)return;
 int id=Location;if(id!=6&&id!=8&&id!=4&&id!=9)return;
 using(var pen=new Pen(Color.White,1.8f)){
 if(id==6){for(int j=0;j<24;j++){pen.Color=Color.FromArgb(118-4*j,175,230,255);int radius=151+j;g.DrawArc(pen,1210-radius,421-radius,2*radius,2*radius,(float)(t*39+j*7),37);}}
 if(id==4||id==8){for(int j=0;j<15;j++){
 pen.Color=Color.FromArgb(27-j,id==4?Color.Aquamarine:Color.Orange);
 var pts=new PointF[127];for(int x=0;x<127;x++){double phase=x*.071+t*.44;
 pts[x]=new PointF(x*14,(float)((id==4?49:480)+j*2+Math.Sin(phase)*24+Math.Cos(phase*2.1)*12+(id==8?Math.Sin(x*.13+t)*66-x*1.9:0)));}
 g.DrawLines(pen,pts);}}
 if(id==9){double a=t*.27;float x=(float)(1210+436*Math.Cos(a)),y=(float)(421+94*Math.Sin(a)-.29*(x-1210));if(Math.Sin(a)>0||Math.Abs(x-1210)>267)g.FillEllipse(Brushes.Lavender,x-5,y-5,10,10);}
 }}
 public static int Check(){
 if(Courses.Distinct().Count()!=10)return 231;
 for(int i=0;i<=10;i++)using(var p=new SoundPlayer(Path.Combine(root,"Nav29-"+i+".wav")))p.Load();
 for(int i=0;i<10;i++){if(i>=2&&Screen(i)!=i+4)return 232;Location=i;Holo.Pick=i==1?1:2;if(Holo.Back(0)!=Screen(i)||Holo.Palette!=Rgb[i])return 233;}
 Target=2;if(Holo.Scene!=3||Holo.Back(0)!=4)return 234;
 RedAlert.GamingNow=true;if(!Block)return 235;return 0;}
}
partial class Voice{
 public static void NavLine(string text){if(!enabled||!Mission.Speech||Silent||BlockBrief||speaking||Mission.Quiet)return;
 try{speaking=true;Speak(text);}finally{ignore=Now+300;speaking=false;}}
}


