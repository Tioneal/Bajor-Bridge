using System;
using System.IO;
using System.Speech.Synthesis;
using System.Speech.AudioFormat;
class MakeSleepWake {
 const int R=24000;
 static double tau=2*Math.PI;
 static void Tone(double[] mix,double start,double hz,double gain){
 for(int i=0;i<R*.42;i++){
 double t=(double)i/R,a=tau*hz*t;
 double env=(1-Math.Exp(-190*t))*Math.Exp(-9*t)*Math.Min(1,(.42-t)*30);
 mix[(int)(start*R)+i]+=gain*env*(Math.Sin(a)+.20*Math.Sin(2.006*a)+.07*Math.Sin(3.02*a));
 }}
 static void Main(){Render(true);Render(false);} static void Render(bool sleep){
 byte[] raw;
 using(var ms=new MemoryStream())using(var voice=new SpeechSynthesizer()){
 voice.SelectVoice("Microsoft Zira Desktop");
 voice.SetOutputToAudioStream(ms,new SpeechAudioFormatInfo(R,AudioBitsPerSample.Sixteen,AudioChannel.Mono));
 voice.SpeakSsml("<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-US'><prosody rate='"+(sleep?"+42%":"+1%")+"' pitch='-2%'>"+(sleep?"Entering standby mode,":"Systems online,")+"<break time='45ms'/> Captain.</prosody></speak>");
 voice.SetOutputToNull();raw=ms.ToArray();}
 int n=raw.Length/2,begin=0,end=n;
 while(begin<end&&Math.Abs((int)BitConverter.ToInt16(raw,begin*2))<90)begin++;
 while(end>begin&&Math.Abs((int)BitConverter.ToInt16(raw,end*2-2))<90)end--;
 begin=Math.Max(0,begin-720);end=Math.Min(n,end+1440);
 if(end-begin<R)throw new Exception("Speech missing");
 double[] mix=new double[end-begin+(int)(R*(sleep?.09:.78))];int offset=(int)(R*(sleep?.02:.33));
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
 double at=sleep?Math.Max(.12,mix.Length/(double)R-.72):.035;
 Tone(mix,at,sleep?880:440,.077);
 Tone(mix,at+.105,659.255,.083);
 Tone(mix,at+.215,sleep?440:1108.73,.072);
 for(int i=0;i<R*.64;i++){
 double t=(double)i/R;
 double env=(1-Math.Exp(-22*t))*Math.Pow(1-t/.64,1.35);
 double phase=tau*(sleep?(300*t-155*t*t):(115*t+188*t*t));
 mix[(int)(at*R)+i]+=env*(.068*Math.Sin(phase)+.029*Math.Sin(phase*1.013)+.013*Math.Sin(phase*2));
 }
 string path=sleep?"Entering standby mode, Captain.wav":"Systems online, Captain.wav";
 Console.WriteLine(path);
 using(var w=new BinaryWriter(File.Create(path))){ w.Write("RIFF".ToCharArray());w.Write(36+2*mix.Length);w.Write("WAVEfmt ".ToCharArray());w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(R);w.Write(2*R);w.Write((short)2);w.Write((short)16);w.Write("data".ToCharArray());w.Write(2*mix.Length);
 foreach(double s in mix)w.Write((short)(32767*s));}
 Console.WriteLine("Duration: {0:F2}s",mix.Length/(double)R);
 }}



