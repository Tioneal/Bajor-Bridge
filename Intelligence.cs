using System;
using System.IO;
using System.Diagnostics;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text;
using System.Threading;
using System.Linq;
partial class Voice {
 static volatile string history="";
 static long expires;static System.Threading.Timer forget=new System.Threading.Timer(_=>history="",null,Timeout.Infinite,Timeout.Infinite);
 static bool Blocked {get{return RedAlert.Active||RedAlert.GamingNow||locked||closing||!enabled||suspended;}}
 static string ai=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BajorAI");
 static string Turn(string role,string s){return "<|im_start|>"+role+"\n"+s.Replace("<|","").Replace("|>","")+"<|im_end|>\n";}
 public static string TranslateSignal(string place,string signal){return Generate("Write only a fictional twelve-word alien radio request in English from "+place+". Situation: "+signal,false,false,true);}
 static string Generate(string question,bool follow,bool simulate,bool fiction=false){
 if(Blocked)return "";
 string prompt=Turn("system","You are the offline Starfleet computer on Bajor Bridge. Address the user as Captain. Answer in one or two short spoken sentences, under 40 words. Plain text. You cannot execute commands, access files or browse. Never claim actions. Hardware Ryzen 7800X3D, RTX 4070 SUPER, 32 GB RAM. Current telemetry: "+StationMonitor.Report())+(follow&&Now<expires?history:"")+Turn("user",question)+"<|im_start|>assistant\n";
 if(fiction)prompt=Turn("system","Write one short friendly in-universe radio transmission. No narration or instructions.")+Turn("user",question)+"<|im_start|>assistant\n";string file=Path.Combine(ai,Guid.NewGuid().ToString("N")+".txt");
 var exe=Path.Combine(ai,@"..\Microsoft\WinGet\Packages\ggml.llamacpp_Microsoft.Winget.Source_8wekyb3d8bbwe\llama-completion.exe");
 try{
 File.WriteAllText(file,prompt,new UTF8Encoding(false));
 var psi=new ProcessStartInfo(exe,"-m qwen.gguf --device Vulkan0 -ngl 99 -t 4 -c 2048 -n 110 --no-warmup --no-display-prompt -no-cnv --temp 0.35 -f "+Path.GetFileName(file)){WorkingDirectory=ai,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8};
 if(Blocked)return "";
 using(var p=Process.Start(psi)){
 var output=p.StandardOutput.ReadToEndAsync();var errors=p.StandardError.ReadToEndAsync();
 long deadline=Now+30000;
 if(simulate)RedAlert.GamingNow=true;
 while(!p.WaitForExit(100)){
 if(Blocked||(fiction&&Nav.Block)||Now>deadline){p.Kill();p.WaitForExit();return "";}
 }
 if(p.ExitCode!=0||Blocked)return "";
 string ans=output.Result.Replace("[end of text]","").Replace("*","").Trim();
 if(ans.Length>500)ans=ans.Substring(0,500);
 if(fiction)return ans;history=Turn("user",question)+Turn("assistant",ans);expires=Now+180000;forget.Change(180000,Timeout.Infinite);
 return ans;}
 }finally{File.Delete(file);}
 }
 static SpeechRecognitionEngine Dictate(){
 var e=new SpeechRecognitionEngine(new System.Globalization.CultureInfo("en-US"));
 e.LoadGrammar(new DictationGrammar());e.EndSilenceTimeout=TimeSpan.FromMilliseconds(950);e.EndSilenceTimeoutAmbiguous=TimeSpan.FromMilliseconds(1400);e.BabbleTimeout=TimeSpan.FromSeconds(14);return e;}
 static string Transcribe(RecognitionResult result){
 if(result==null||Blocked)return "";
 var psi=new ProcessStartInfo(Path.Combine(ai,@"transcribe\Release\whisper-cli.exe"),"-m base.en.bin -t 4 -nt -otxt -of - -f -"){WorkingDirectory=ai,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8};
 using(var m=new MemoryStream()){
 var w=new BinaryWriter(m);w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(0);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(16000);w.Write(32000);w.Write((short)2);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(0);w.Write(new byte[9600]);result.Audio.WriteToAudioStream(m);w.Write(new byte[24000]);m.Position=4;w.Write((int)m.Length-8);m.Position=40;w.Write((int)m.Length-44);
 using(var p=Process.Start(psi)){
 var output=p.StandardOutput.ReadToEndAsync();var errors=p.StandardError.ReadToEndAsync();
 using(var input=p.StandardInput.BaseStream)m.WriteTo(input);
 long end=Now+12000;
 while(!p.WaitForExit(80))if(Blocked||Now>end){p.Kill();return "";}
 string text=output.Result.Trim();
 if(p.ExitCode!=0||text=="")return result.Text;return text;}}
 }
 static void Ask(bool follow){
 if(Blocked)return;
 try{
 string q;
 using(var d=Dictate()){
 d.SetInputToDefaultAudioDevice();
 lock(AlertSounds.gate){if(Blocked)return;Chirp();}
 var r=d.Recognize(TimeSpan.FromSeconds(7));if(Blocked)return;
 q=Transcribe(r);}
 if(q.ToLowerInvariant().TrimEnd('.','?')=="cancel")return;
 string answer=q==""?"I missed the question, Captain.":Generate(q,follow,false);
 if(Blocked)return;
 using(var s=new SpeechSynthesizer()){
 s.SelectVoice("Microsoft Zira Desktop");
 var a=s.SpeakAsync(answer==""?"Local intelligence is unavailable, Captain.":answer);
 while(!a.IsCompleted){if(Blocked){s.SpeakAsyncCancelAll();break;}Thread.Sleep(80);}}
 }catch(Exception ex){status="Question failed: "+ex.GetType().Name;if(!Blocked)Speak("Unable to answer, Captain.");}
 }
 public static int TestAI(){
 string log=Path.Combine(ai,"check.txt");
 try{
 using(var d=Dictate())using(var m=new MemoryStream())using(var s=new SpeechSynthesizer()){
 s.SelectVoice("Microsoft Zira Desktop");s.SetOutputToAudioStream(m,new System.Speech.AudioFormat.SpeechAudioFormatInfo(16000,System.Speech.AudioFormat.AudioBitsPerSample.Sixteen,System.Speech.AudioFormat.AudioChannel.Mono));s.Speak("What is the capital of France");s.SetOutputToNull();m.Position=0;d.SetInputToAudioStream(m,new System.Speech.AudioFormat.SpeechAudioFormatInfo(16000,System.Speech.AudioFormat.AudioBitsPerSample.Sixteen,System.Speech.AudioFormat.AudioChannel.Mono));
 var r=d.Recognize();string query=Transcribe(r);File.WriteAllText(log,query);
 if(r==null)return 1;
 File.AppendAllText(log,"\n"+Generate(query,false,false)+"\n"+Generate("What river flows through that city?",true,false));}
 if(Generate("Write a poem",false,true)!=""||!Blocked)return 2;
 File.AppendAllText(log,"\nGame interruption passed");return 0;
 }catch(Exception ex){File.AppendAllText(log,ex.ToString());return 3;}}
}









