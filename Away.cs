using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Media;
using T=System.Threading;
static class Away{
 public static readonly string[] Sites={"Relay Observatory","Sunspire Valley","Pacific Command","Ember Monastery","Blueglass Glacier","Opal Lagoon","Wormhole Lookout","Jade Citadel","Storm Observatory","Lantern Ridge"};
 public static readonly string[] Air={"Regulated • 21 °C","Nitrogen, oxygen • 22 °C","Nitrogen, oxygen • 18 °C","Thin, dry air • 43 °C","Icy winds • −31 °C","Humid air • 28 °C","Regulated • 20 °C","Oxygen rich • 16 °C","Shielded deck • 19 °C","Argon traces • 9 °C"};
 public static readonly string[] Life={"Relay crew","Mountain pollinators","Harbor dolphins","Nocturnal reptiles","Ice algae","Reef colonies","Transit crews","Forest gliders","Survey crew","Bioluminescent fungi"};
 public static readonly string[] Find={"A repeating pulsar echo","A bell buried under roots","A whale song archive","A crystal star compass","A luminous ice cavern","A reef that sings at dusk","A subspace eddy","A hidden aqueduct","A quiet eye in the plasma","A network of living lanterns"};
 public static readonly string[] Goals={"Trace the relay echo","Search the old grove","Decode the ocean signal","Inspect the temple dial","Map the glacier fissure","Record the reef chorus","Measure the wormhole","Trace the water channel","Chart a plasma corridor","Sample the spores"};
 public static readonly string[] Events={"A courier requests a heading","A probe is drifting off course","A freighter sends a distress call","A science vessel offers data","An unknown beacon is pulsing","A ship requests a weather scan"};
 static readonly string[] Results={"Course sent to the courier","Probe recovered","Rescue shuttle dispatched","Star charts exchanged","Beacon signal decoded","Forecast transmitted"};
 public static readonly string[] Words={"open exploration","open away missions","scan the planet","prepare an away team","energize","beam me back aboard","open a hailing frequency","begin long range scan","survey the site","open exploration log","resolve encounter","dismiss encounter","mission report","beam down","scan the surface"};
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory,file=Path.Combine(root,"Exploration30.ini"),log=Path.Combine(root,"Exploration30.txt");
 static int scanned,done,serial,solved;
 public static int Site{get{return Nav.Location;}}
 public static int Total{get{return Enumerable.Range(0,10).Count(i=>(done&(1<<i))!=0);}}
 public static bool Scanned{get{return (scanned&(1<<Site))!=0;}}
 public static bool Complete{get{return (done&(1<<Site))!=0;}}
 public static string Rank{get{return Total==10?"Master explorer":Total>=5?"Pathfinder":Total>0?"Surveyor":"Cadet";}}
 public static volatile bool Surface,Prepared,Auto=true;
 public static volatile int Action,Contact=-1;
 public static volatile string Status="Scan the landing site to begin.",Reply="";
 static volatile bool translating;
 static Timer timer;
 static Random rand=new Random();
 static Stopwatch sw=new Stopwatch();
 static long due;
 static bool test;
 static volatile int stamp;
 public static double Progress{get{return Action==0?0:Math.Min(1,sw.Elapsed.TotalSeconds/(Action==1?3.2:Action==4?2.5:4));}}
 public static bool Beam{get{return Action==2||Action==3;}}
 static void Schedule(){due=DateTime.UtcNow.AddSeconds(rand.Next(100,241)).Ticks;}
 public static void Load(){
 try{var a=File.ReadAllLines(file);scanned=int.Parse(a[0])&1023;done=int.Parse(a[1])&1023;Auto=a[2]=="1";solved=int.Parse(a[3]);}catch{}
 Schedule();timer=new Timer{Interval=900};timer.Tick+=(s,e)=>Tick();timer.Start();if(!File.Exists(file))Save();Idle();}
 static void Idle(){Status=Scanned?"Site mapped. Prepare an away team.":"Scan the landing site to begin.";}
 static void Save(){if(test)return;try{File.WriteAllLines(file,new[]{scanned.ToString(),done.ToString(),Auto?"1":"0",solved.ToString()});}catch{Status="Unable to save mission progress.";}}
 static void Log(string text){if(test)return;try{File.AppendAllText(log,DateTime.Now.ToString("yyyy-MM-dd HH:mm")+"   "+Nav.Names[Site]+"   "+text+Environment.NewLine);}catch{Status="Could not write the log.";}}
 static void Say(string text,int sound=-1){if(test||!Nav.Sound||Nav.Block||Mission.Quiet||Voice.Silent)return;int id=++serial;
 T.ThreadPool.QueueUserWorkItem(_=>{try{lock(AlertSounds.gate){if(id!=serial||Nav.Block||!Nav.Sound||Mission.Quiet||Voice.Silent||Captain.Reading)return;
 if(sound>=0)using(var p=new SoundPlayer(Path.Combine(root,"Away30-"+sound+".wav")))p.PlaySync();
 if(id==serial&&!Nav.Block)Voice.NavLine(text);}}catch{}});}
 public static void Reset(){bool back=Surface||Beam;Surface=Prepared=false;Action=0;Contact=-1;Reply="";stamp++;serial++;Idle();Schedule();if(back&&!test)Watch.Sync();}
 static void Tick(){
 bool visible=Center.AwayVisible;
 if(Nav.Block||Nav.Flying){if(Action!=0){Action=0;Status="Operation paused. Request it again when ready.";Watch.Sync();}timer.Interval=900;Schedule();return;}
 timer.Interval=Action!=0?65:visible?110:950;
 if(Action!=0&&Progress>=1)Finish();
 if(Auto&&Contact<0&&Action==0&&(Surface||visible)&&DateTime.UtcNow.Ticks>=due&&!Mission.Quiet&&!Voice.Silent)Encounter();
 if(!Surface&&!visible)Schedule();
 if(visible)Center.RefreshAway();}
 static void Begin(int a){Action=a;sw.Restart();if(!test)timer.Interval=60;
 Status=new[]{"","Scanning atmosphere and life signs…","Transporting to "+Sites[Site],"Returning to the ship…","Surveying the site…"}[a];
 if(a==2||a==3)Say("",1);else Say("",0);}
 static void Finish(){int a=Action;Action=0;
 if(a==1){scanned|=1<<Site;Status="Scan complete. Prepare an away team.";Log("Scan   "+Air[Site]+"   "+Life[Site]);Save();Say("Scan complete. "+Life[Site]+" detected.");}
 if(a==2||a==3){Surface=a==2;Prepared=false;Status=Surface?Goals[Site]+". Select Survey.":"Back aboard, Captain.";if(!test)Watch.Sync();Log(Surface?"Away team at "+Sites[Site]:"Returned aboard");Say(Surface?"Transport complete. "+Goals[Site]+".":Status);Schedule();}
 if(a==4){bool first=!Complete;done|=1<<Site;Status=Find[Site]+". Mission complete.";Log((first?"Discovery   ":"Revisited   ")+Find[Site]+"   "+Rank);Save();Say(Status,2);if(Auto&&Contact<0)Encounter();}}
 static int lastContact=-1;static void Encounter(){do{Contact=rand.Next(Events.Length);}while(lastContact==Contact);lastContact=Contact;Reply="";stamp++;Schedule();if(!test&&Action==0&&!Complete)Say("Incoming signal. "+Events[Contact]+".");}
 public static void Call(int n){
 if(n<2){Center.Exploration();return;}
 if(n==9){if(File.Exists(log))Process.Start("notepad.exe","\""+log+"\"");else Status="Complete a scan to create your log.";return;}
 if(n==15){Auto=!Auto;Schedule();Save();Status=Auto?"Random encounters enabled.":"Random encounters off. Long range is still available.";return;}
 if(n==12){Say(Nav.Names[Site]+". "+Status+" "+Total+" sites surveyed.");return;}
 if(Action!=0||Nav.Flying||Nav.Block){if(Action==0)Status="Wait for travel, gaming or the active alert to end.";return;}
 switch(n){
 case 2:if(Surface){Call(8);return;}Begin(1);break;
 case 3:if(Surface){Status="Team already on site.";break;}if(!Scanned){Status="Scan the planet first.";break;}Prepared=true;Status="Team ready. Say Computer, energize.";break;
 case 4:case 13:if(Surface){Status="Team already on site.";break;}if(!Prepared){Status=Scanned?"Prepare an away team first.":"Scan the planet first.";break;}
 if(!test&&(!Watch.Managed()||Watch.Choice==3||!Holo.Enabled)){Status="Enable the managed Holodeck wallpaper first.";break;}Begin(2);return;
 case 5:if(!Surface){Status="Already aboard.";break;}Begin(3);return;
 case 8:case 14:if(!Surface){Status="Beam down to survey the site.";break;}Begin(4);return;
 case 7:if(Contact<0)Encounter();Status=Events[Contact]+".";break;
 case 6:if(Contact<0)Encounter();Translate();return;
 case 10:case 11:if(Contact<0){Status="No signal. Begin a long range scan.";break;}
 Status=n==10?Results[Contact]+".":"Signal dismissed.";if(n==10)solved++;Log(Events[Contact]+"   "+Status);Contact=-1;Reply="";stamp++;Save();Schedule();break;}
 Say(Status);}
 static void Translate(){if(translating)return;translating=true;int id=stamp,index=Contact;string place=Sites[Site];Reply="Translating locally…";
 T.ThreadPool.QueueUserWorkItem(_=>{string message="";try{message=Voice.TranslateSignal(place,Events[index]);}catch{}finally{translating=false;}
 if(id!=stamp||Nav.Block){if(id==stamp)Reply="Channel paused.";return;}
 Reply=string.IsNullOrWhiteSpace(message)?"Signal weak. Requesting assistance near "+place+".":message.Replace("\r"," ").Replace("\n"," ").Trim();
 if(Reply.Length>160)Reply=Reply.Substring(0,157)+"…";Log("Fictional transmission   "+Reply);Say(Reply);});}
 public static int CheckHail(){string s=Voice.TranslateSignal(Sites[0],Events[0]);Console.WriteLine(s);return string.IsNullOrWhiteSpace(s)?248:0;}
 public static int Check(){for(int j=0;j<3;j++)using(var p=new SoundPlayer(Path.Combine(root,"Away30-"+j+".wav")))p.Load();
 test=true;for(int i=0;i<10;i++){Nav.Location=i;Reset();Call(4);if(Action!=0)return 240;Call(2);Finish();Call(3);Call(4);Finish();if(!Surface||!Scanned||Holo.Back(0)!=14+i)return 241;Call(8);Finish();if(!Complete||Contact<0)return 242;Call(10);Call(5);Finish();if(Surface||Contact!=-1)return 243;}
 RedAlert.GamingNow=true;Call(2);if(Action!=0)return 244;
 return Total==10&&solved==10?0:245;}
}


