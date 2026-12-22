using System;
using System.IO;
using System.Speech.Synthesis;
using System.Speech.AudioFormat;
class MakeAlerts {
 const int R=24000;
 static double tau=2*Math.PI;
 static void Tone(double[] mix,double start,double hz,double gain){
 for(int i=0;i<R*.42;i++){
 double t=(double)i/R,a=tau*hz*t;
 double env=(1-Math.Exp(-190*t))*Math.Exp(-9*t)*Math.Min(1,(.42-t)*30);
 mix[(int)(start*R)+i]+=gain*env*(Math.Sin(a)+.20*Math.Sin(2.006*a)+.07*Math.Sin(3.02*a));
 }}
 static void Main(){Render(true);Render(false);} static void Render(bool alert){
 byte[] raw;
 using(var ms=new MemoryStream())using(var voice=new SpeechSynthesizer()){
 voice.SelectVoice("Microsoft Zira Desktop");
 voice.SetOutputToAudioStream(ms,new SpeechAudioFormatInfo(R,AudioBitsPerSample.Sixteen,AudioChannel.Mono));
 voice.SpeakSsml("<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-US'><prosody rate='"+(alert?"-1%":"+1%")+"' pitch='-2%'>"+(alert?"Red Alert,<break time='175ms'/> all hands to battle stations.":"Standing down from Red Alert.")+"</prosody></speak>");
 voice.SetOutputToNull();raw=ms.ToArray();}
 int n=raw.Length/2,begin=0,end=n;
 while(begin<end&&Math.Abs((int)BitConverter.ToInt16(raw,begin*2))<90)begin++;
 while(end>begin&&Math.Abs((int)BitConverter.ToInt16(raw,end*2-2))<90)end--;
 begin=Math.Max(0,begin-720);end=Math.Min(n,end+1440);
 if(end-begin<R*.55)throw new Exception("Speech missing");
 double[] mix=new double[end-begin+(int)(R*(alert?1.68:.97))];int offset=(int)(R*(alert?1.34:.36));
 double low=0,bass=0,max=0;
 for(int i=0;i<end-begin;i++){
 double x=BitConverter.ToInt16(raw,(begin+i)*2)/32768.0;
 low+=.76*(x-low);bass+=.044*(x-bass);
 double s=Math.Tanh(1.38*(.42*x+.58*low-.73*bass));
 int k=offset+i;mix[k]+=s;mix[k+367]+=.073*s;mix[k+1031]+=.045*s;if(k+1877<mix.Length)mix[k+1877]+=.023*s;
 }
 foreach(double s in mix)max=Math.Max(max,Math.Abs(s));
 if(max<.01)throw new Exception("Silence");
 for(int i=0;i<mix.Length;i++)mix[i]*=.65/max;
 if(alert){
 for(int pulse=0;pulse<2;pulse++){
  double phase=0;
  for(int i=0;i<R*.60;i++){
   double t=(double)i/R,u=t/.60;
   double rise=.5-.5*Math.Cos(Math.PI*Math.Min(1,u/.44));
   double fall=.5-.5*Math.Cos(Math.PI*Math.Max(0,(u-.55)/.45));
   phase+=tau*(315+345*rise-285*fall+4*Math.Sin(tau*7*t))/R;
   double env=(1-Math.Exp(-54*t))*Math.Min(1,(.6-t)*8);
   double s=Math.Sin(phase)+.36*Math.Sin(phase*1.008)+.25*Math.Sin(2*phase)+.09*Math.Sin(3*phase);
   int j=(int)((.035+pulse*.64)*R)+i;
   mix[j]+=.121*env*s;mix[j+1910]+=.018*env*s;
  }
 }
 }else{
 Tone(mix,.025,987.77,.088);Tone(mix,.145,739.99,.09);Tone(mix,.265,493.88,.10);
 double endTime=(offset+end-begin)/(double)R;
 Tone(mix,endTime,369.99,.072);Tone(mix,endTime+.092,493.88,.06);
 }
 string path=alert?"Red Alert.wav":"Standing down from Red Alert.wav"; Console.WriteLine(path);
 using(var w=new BinaryWriter(File.Create(path))){ w.Write("RIFF".ToCharArray());w.Write(36+2*mix.Length);w.Write("WAVEfmt ".ToCharArray());w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(R);w.Write(2*R);w.Write((short)2);w.Write((short)16);w.Write("data".ToCharArray());w.Write(2*mix.Length);
 foreach(double s in mix)w.Write((short)(32767*s));}
 Console.WriteLine("Duration: {0:F2}s",mix.Length/(double)R);
 }}






