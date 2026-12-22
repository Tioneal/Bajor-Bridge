using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Windows.Forms;
using System.Media;
partial class Voice {
 static string[] actions=new string[]{"open stellar navigation","open galaxy map","explore a new system","take us somewhere we have never been before","cancel course","navigation status","set course for badlands","open holodeck","automatic environments","return to bajor","establish standard orbit","take us to warp","activate red alert environment","activate stellar cartography","activate night sky","activate cinema environment","deactivate environmental effects","activate environmental effects","open mission control","initiate cinema mode","enter science mode","yellow alert","enter night watch","engage silent running","resume normal operations","mission status","open command center","open the command center","ship sounds on","ship sounds off","start ambience","stop ambience","open engineering","show ship systems","question","follow up","clear conversation","i have a question","ask the computer","status report","daily briefing","open my dashboard","open dashboard","red alert","stand down","automatic mode","open communications","open the library","open steam","day theme","night theme","automatic themes","engage sleep mode","what time is it","silence announcements","resume announcements","cancel","confirm sleep"}.Concat(Nav.Courses).Concat(Away.Words).ToArray();
 static string flag=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Voice.disabled");
 static string apps=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
 static string flux=Path.Combine(apps,@"Fluxer Platform AB\Fluxer.lnk"),steam=Path.Combine(apps,@"Steam\Steam.lnk");
 static volatile bool enabled=!File.Exists(flag),locked,closing,speaking;
 static long quiet,awake,confirm,ignore;
 static SpeechRecognitionEngine engine;static Control owner;static RedAlert alert;
 static volatile string status="Starting offline speech";
 static long Now{get{return DateTime.UtcNow.Ticks/10000;}}
 public static bool Talking{get{return speaking;}} public static bool BlockBrief{get{return locked||suspended||closing;}} public static void BriefEnded(){ignore=Now+600;} public static bool Silent{get{return Interlocked.Read(ref quiet)>Now;}}
 static EventWaitHandle live=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\BajorVoiceReady_"+Process.GetCurrentProcess().Id);static int working;static System.Threading.Timer timer;
 static SpeechRecognitionEngine Create(){
 var ri=SpeechRecognitionEngine.InstalledRecognizers().First(x=>x.Culture.Name=="en-US");
 var e=new SpeechRecognitionEngine(ri);
 var gb=new GrammarBuilder{Culture=ri.Culture};gb.Append("computer");gb.Append(new Choices(actions),0,1);
 e.LoadGrammar(new Grammar(gb));
 var cmd=new GrammarBuilder{Culture=ri.Culture};cmd.Append(new Choices(actions));e.LoadGrammar(new Grammar(cmd));
 return e;}
 public static void MissionCue(int mode){if(!enabled)return;ThreadPool.QueueUserWorkItem(_=>{lock(AlertSounds.gate){if(!enabled||BlockBrief||Silent||Mission.Current!=mode||speaking)return;try{speaking=true;Speak(Mission.Title+", Captain.");}catch{}finally{ignore=Now+900;speaking=false;}}});}
 static void Speak(string msg){if(string.IsNullOrWhiteSpace(msg))return;
 using(var s=new SpeechSynthesizer()){s.SelectVoice("Microsoft Zira Desktop");s.Speak(msg);}}
 static void Chirp(){using(var p=new SoundPlayer(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Acknowledge.wav")))p.PlaySync();}
 static string Parse(string text,float score,long now){
 if(score<.80f||now<ignore)return null;
 if(text=="computer"){awake=now+6500;return "";}
 if(text.StartsWith("computer "))text=text.Substring(9);
 else if(now>awake&&!(text=="confirm sleep"&&confirm>now))return null;
 if(!actions.Contains(text))return null;
 if(text=="confirm sleep"&&(confirm<=now||score<.91f))return null;
 if(text=="engage sleep mode"&&score<.89f)return null;
 awake=0;confirm=0;return text;}
 static void Heard(object sender,SpeechRecognizedEventArgs args){
 if(sender!=engine||suspended||locked||!enabled||closing||speaking||AlertSounds.Playing||Captain.Reading)return;
 string cmd=Parse(args.Result.Text.ToLowerInvariant(),args.Result.Confidence,Now);
 if(cmd==null)return;speaking=true;
 ThreadPool.QueueUserWorkItem(delegate{
 try{if(cmd=="question"||cmd=="follow up"||cmd=="i have a question"||cmd=="ask the computer"){Ask(cmd=="follow up");return;}lock(AlertSounds.gate){
 if(!enabled||locked||suspended||closing)return;Chirp();
 int op=Array.IndexOf(Away.Words,cmd);if(op>=0){owner.BeginInvoke(new Action(()=>Away.Call(op)));return;}int course=Array.IndexOf(Nav.Courses,cmd);if(course>=0){owner.BeginInvoke(new Action(()=>Nav.Start(course)));return;} int scene28=Array.IndexOf(Holo.Words,cmd);if(scene28>=0){owner.BeginInvoke(new Action(()=>Holo.Change(scene28)));return;}
 switch(cmd){
 case "open stellar navigation":case "open galaxy map":owner.BeginInvoke(new Action(Center.Chart));break;
 case "cancel course":owner.BeginInvoke(new Action(Nav.Cancel));break;
 case "set course for badlands":owner.BeginInvoke(new Action(()=>Nav.Start(8)));break;
 case "explore a new system":case "take us somewhere we have never been before":owner.BeginInvoke(new Action(Nav.Explore));break;
 case "navigation status":int dest=Nav.Target;Speak(dest>=0?"En route to "+Nav.Names[dest]:"Last location. "+Nav.Names[Nav.Location]);break;
 case "open holodeck":owner.BeginInvoke(new Action(Center.Holodeck));break;
 case "deactivate environmental effects":case "activate environmental effects":owner.BeginInvoke(new Action(()=>{if(Holo.Enabled==(cmd=="deactivate environmental effects"))Holo.Change(11);}));break;
 case "":break;
 case "ship sounds on":case "start ambience":Ambience.Enable(true);break;case "ship sounds off":case "stop ambience":Ambience.Enable(false);break;case "open command center":case "open the command center":owner.BeginInvoke(new Action(Center.Open));break;case "open engineering":case "show ship systems":owner.BeginInvoke(new Action(Schematic.Open));break;case "open dashboard":case "open my dashboard":owner.BeginInvoke(new Action(Captain.Open));break;case "daily briefing":Captain.RequestBrief();break;case "status report":Speak(StationMonitor.Report());break;
 case "mission status":Speak(StationMonitor.Report()+" "+Mission.Reason);break;
 case "open mission control":owner.BeginInvoke(new Action(Center.Missions));break;
 case "automatic mode":owner.BeginInvoke(new Action(Mission.Auto));break;
 case "initiate cinema mode":case "enter science mode":case "yellow alert":case "enter night watch":case "engage silent running":case "resume normal operations":case "red alert":
 owner.BeginInvoke(new Action(()=>Mission.Pick(Array.IndexOf(Mission.Commands,cmd))));break;
 case "stand down":
 owner.BeginInvoke(new Action(()=>alert.Command(cmd)));break;
 case "day theme":case "night theme":case "automatic themes":Watch.Select(cmd=="day theme"?1:cmd=="night theme"?2:0);break;case "open the library":owner.BeginInvoke(new Action(GameDeck.Open));break;case "open communications":case "open steam":
 Process.Start(new ProcessStartInfo(cmd=="open communications"?flux:steam){UseShellExecute=true});break;
 case "what time is it":Speak("The time is "+DateTime.Now.ToString("h:mm tt")+", Captain.");break;
 case "silence announcements":Interlocked.Exchange(ref quiet,Now+1800000);Speak("Routine announcements paused for thirty minutes.");break;
 case "resume announcements":Interlocked.Exchange(ref quiet,0);Speak("Announcements restored.");break;
 case "engage sleep mode":if(RedAlert.Active)Speak("Sleep is unavailable during Red Alert.");else{Speak("Say confirm sleep, or cancel.");confirm=Now+8500;awake=confirm;}break;
 case "confirm sleep":if(!locked&&!suspended&&enabled&&!RedAlert.Active)Application.SetSuspendState(PowerState.Suspend,false,false);break;
 case "clear conversation":history="";Speak("Conversation cleared.");break;case "cancel":Speak("Cancelled.");break;
 }
 }}catch{status="Command failed. Check audio or shortcuts.";}finally{ignore=Now+200;speaking=false;}
 });}
 public static string Listening{get{return enabled?status:"Microphone off";}} public static bool ListeningOn{get{return enabled;}} public static void ToggleQuiet(){Interlocked.Exchange(ref quiet,Silent?0:Now+1800000);} public static void ClearMemory(){history="";} static void Refresh(object arg){
 if(Interlocked.Exchange(ref working,1)!=0)return;
 try{
 if(!enabled||locked||suspended||closing){
 live.Reset();var old=engine;engine=null;if(old!=null){old.RecognizeAsyncCancel();old.Dispose();}status="Microphone paused";return;}
 if(engine!=null)return;
 var e=Create();try{e.SetInputToDefaultAudioDevice();e.SpeechRecognized+=Heard;
 e.RecognizeCompleted+=(s,a)=>{if(engine==s){live.Reset();engine=null;status="Reconnecting microphone";ThreadPool.QueueUserWorkItem(_=>{try{e.Dispose();}catch{}});}};
 engine=e;e.RecognizeAsync(RecognizeMode.Multiple);live.Set();status="Listening locally   /   Computer";
 }catch{engine=null;e.Dispose();throw;}
 }catch(Exception ex){status="Speech unavailable: "+ex.Message;}finally{Interlocked.Exchange(ref working,0);}}
 static volatile bool suspended;public static void Power(bool value){suspended=value;Pause(locked);} public static void Pause(bool value){locked=value;history="";awake=confirm=0;ThreadPool.QueueUserWorkItem(Refresh);}
 public static void Setup(Control c,RedAlert a,ContextMenuStrip menu){
 owner=c;alert=a;
 var sub=new ToolStripMenuItem("Starfleet voice");menu.Items.Insert(0,sub);
 var state=sub.DropDownItems.Add(status);
 var item=new ToolStripMenuItem("Listen on default microphone"){Checked=enabled,CheckOnClick=true};
 item.Click+=(s,e)=>{enabled=item.Checked;try{if(enabled)File.Delete(flag);else File.WriteAllText(flag,"off");}catch{}Pause(locked);};
 sub.DropDownItems.Add(item);
 var mute=new ToolStripMenuItem("Pause routine alerts for 30 minutes");
 mute.Click+=(s,e)=>Interlocked.Exchange(ref quiet,Silent?0:Now+1800000);sub.DropDownItems.Add(mute);
 sub.DropDownOpening+=(s,e)=>{state.Text=status;mute.Text=Silent?"Resume routine alerts":"Pause routine alerts for 30 minutes";};
 var list=new ToolStripMenuItem("Computer, ...");sub.DropDownItems.Add(list);foreach(var x in actions)list.DropDownItems.Add(x);
 Lights.Setup(sub);timer=new System.Threading.Timer(Refresh,null,100,5000);}
 public static void Close(){closing=true;timer.Dispose();Lights.Close();Pause(true);}
 public static int Check(){
 string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"VoiceCheck.txt");
 try{
 using(var e=Create()){
 if(Parse("red alert",1,Now)!=null||Parse("computer confirm sleep",1,Now)!=null||Parse("computer red alert",.3f,Now)!=null||Parse("computer",1,Now)!=""||Parse("status report",1,Now)!="status report")return 81;
 foreach(string x in actions)if(e.EmulateRecognize("computer "+x)==null)return 82;
 using(var m=new MemoryStream())using(var v=new SpeechSynthesizer()){
 v.SelectVoice("Microsoft Zira Desktop");v.SetOutputToWaveStream(m);v.Speak("Computer, status report");v.SetOutputToNull();m.Position=0;e.SetInputToWaveStream(m);
 var result=e.Recognize();File.WriteAllText(file,"Offline test: "+(result==null?"miss":result.Text+" "+result.Confidence)+"\r\n");e.SetInputToNull();}
 e.SetInputToDefaultAudioDevice();e.RecognizeAsync(RecognizeMode.Multiple);Thread.Sleep(850);
 File.AppendAllText(file,e.RecognizerInfo.Description+" "+e.AudioState+" "+e.AudioFormat.SamplesPerSecond+" Fluxer "+File.Exists(flux)+" Steam "+File.Exists(steam)+"\r\n"+StationMonitor.Report());
 e.RecognizeAsyncCancel();return 0;}
 }catch(Exception ex){File.WriteAllText(file,ex.ToString());return 83;}}
}


















