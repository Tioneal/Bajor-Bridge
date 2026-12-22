using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Linq;
static class Mission{
 public static readonly string[] Names={"Normal operations","Red Alert","Science mode","Cinema mode","Yellow Alert","Night Watch","Silent running"};
 public static readonly string[] Hint={"Bajor desktop","Game focus","Blue telemetry","Dim lights, quiet audio","Hardware diagnostics","Night sky, soft audio","Lights and motion off"};
 public static readonly string[] Commands={"resume normal operations","red alert","enter science mode","initiate cinema mode","yellow alert","enter night watch","engage silent running"};
 public static readonly string[] Palette={"Teal","Crimson","Blue","Dim violet","Amber","Moonlight","Off"};
 static int[] rgb={0x00B5A6,0xDC1022,0x2386FF,0x170529,0xFFAD19,0x102338,0};
 // Low three bits select the palette. Other bits pause cues, ambience, motion, or lower helper priority.
 static readonly int[] defaults={0,1+8+16+32+64,2,3+8+16+32,4,5+8,6+8+16+32+64};
 static int[] settings=(int[])defaults.Clone();
 static string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Mission27.ini");
 static Timer timer;static RedAlert alert;
 public static volatile int Current;
 public static volatile bool Warning;
 public static int Manual=-1;
 public static bool Apps=true,Nights=true,Speech=true;
 static int candidate,stable,count;
 static int mask{get{return settings[Current];}}
 public static bool Quiet{get{return (mask&8)!=0;}}
 public static bool Mute{get{return (mask&16)!=0;}}
 public static bool Still{get{return (mask&32)!=0;}}
 public static bool Focus{get{return (mask&64)!=0;}}
 public static int ColorOf(int i){return rgb[settings[i]&7];}
 public static int RGB{get{return ColorOf(Current);}}
 public static int BGR{get{int v=RGB;return (v>>16)|(v&65280)|((v&255)<<16);}}
 public static string Title{get{return Names[Current];}}
 public static string Reason{get{return Warning?"Hardware warning":RedAlert.Active?"Red Alert controls":Manual>=0?"Manual override":stable!=0&&Apps?"Foreground application":Current==5?"Night schedule":"Automatic";}}
 public static string Shade(int i){return Palette[settings[i]&7];}
 public static bool Flag(int i,int bit){return (settings[i]&bit)!=0;}
 public static void Edit(int i,int bit){settings[i]=bit<0?defaults[i]:bit==0?(settings[i]&~7)|((settings[i]+1&7)%7):settings[i]^bit;Save();}
 public static void Save(){try{File.WriteAllLines(file,new[]{Apps.ToString(),Nights.ToString(),Speech.ToString()}.Concat(settings.Select(x=>x.ToString())).ToArray());}catch{MessageBox.Show("Could not save Mission preferences.","Bajor");}Refresh();}
 static void Load(){try{var s=File.ReadAllLines(file);if(s.Length!=10)return;
 var values=s.Skip(3).Select(int.Parse).ToArray();if(values.Any(x=>x<0||x>127||(x&7)==7))return;
 Apps=bool.Parse(s[0]);Nights=bool.Parse(s[1]);Speech=bool.Parse(s[2]);settings=values;}catch{}}
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 static int Classify(string name){
 switch(name.ToLowerInvariant()){
 case "vlc":case "mpv":case "mpc-hc64":case "mpc-be64":case "microsoft.media.player":case "videoui":case "plex":case "kodi":return 3;
 case "stellarium":case "spaceengine":case "matlab":case "octave-gui":case "lmultra":case "lm studio":case "blender":case "librehardwaremonitor":case "hwinfo64":return 2;
 default:return 0;}}
 static int Foreground(){try{int id;GetWindowThreadProcessId(GetForegroundWindow(),out id);using(var p=Process.GetProcessById(id))return Classify(p.ProcessName);}catch{return 0;}}
 static int Resolve(bool alarm,bool red,int choice,int app,int hour,bool night){
 return alarm?4:red?1:choice>=0?choice:app!=0?app:night&&(hour>=22||hour<7)?5:0;}
 static void Tick(){int next=Apps&&!RedAlert.GamingNow&&!Voice.BlockBrief?Foreground():0;
 if(next!=candidate){candidate=next;count=0;}if(++count>=3)stable=candidate;Refresh();}
 static string last="";static void Refresh(){
 int next=Resolve(Warning,RedAlert.Active,Manual,Apps?stable:0,DateTime.Now.Hour,Nights);
 int old=Current;Current=next;GameFocus.Set(Focus||(RedAlert.Active&&Flag(1,64)));
 string state=Title+" / "+Reason+" / "+Shade(Current);
 if(state!=last){last=state;try{File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"MissionStatus.txt"),state);}catch{}}
 if(old!=next)StationMonitor.Detail(next==2||next==4);
 if(old!=next){Watch.Sync();if(timer!=null&&Speech&&old!=1&&next!=1&&!Quiet&&!Voice.Silent&&!Voice.BlockBrief&&!RedAlert.GamingNow)Voice.MissionCue(next);}
 }
 public static void Pick(int i){
 Manual=i==1?-1:i;
 if(i==1)alert.Command("red alert");else if(alert.Choice==1||RedAlert.Active)alert.Command("stand down");
 Refresh();}
 public static void Auto(){Manual=-1;alert.Command("automatic mode");Refresh();}
 public static void Setup(RedAlert a){alert=a;Load();if(!File.Exists(file))Save();else Refresh();timer=new Timer{Interval=1000};timer.Tick+=(s,e)=>Tick();timer.Start();}
 public static int Check(){
 for(int i=0;i<7;i++)if(Resolve(false,false,i,3,23,true)!=i)return 201;
 if(Resolve(true,true,6,3,2,true)!=4||Resolve(false,true,6,3,2,true)!=1||Resolve(false,false,-1,3,2,true)!=3||Resolve(false,false,-1,0,22,true)!=5||Resolve(false,false,-1,0,7,true)!=0||Classify("VLC")!=3||Classify("Blender")!=2||Classify("msedge")!=0)return 202;
 for(int i=0;i<7;i++){Current=i;if((i==6&&(!Mute||!Still||!Quiet||RGB!=0))||(i==1&&BGR!=0x2210DC))return 203;}return 0;}
}

