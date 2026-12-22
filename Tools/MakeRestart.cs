using System;
using System.IO;
using System.Speech.Synthesis;
using System.Speech.AudioFormat;
class MakeRestart {
 const int R=24000;
 static double tau=2*Math.PI;
 static void Tone(double[] mix,double start,double hz,double gain){
 for(int i=0;i<R*.42;i++){
 double t=(double)i/R,a=tau*hz*t;
 double env=(1-Math.Exp(-190*t))*Math.Exp(-9*t)*Math.Min(1,(.42-t)*30);
 mix[(int)(start*R)+i]+=gain*env*(Math.Sin(a)+.20*Math.Sin(2.006*a)+.07*Math.Sin(3.02*a));
 }}
 static void Main(){
 byte[] raw;
 using(var ms=new MemoryStream())using(var voice=new SpeechSynthesizer()){
 voice.SelectVoice("Microsoft Zira Desktop");
 voice.SetOutputToAudioStream(ms,new SpeechAudioFormatInfo(R,AudioBitsPerSample.Sixteen,AudioChannel.Mono));
 voice.SpeakSsml("<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-US'><prosody rate='+3%' pitch='-2%'>Reinitializing systems,<break time='75ms'/> Captain.</prosody></speak>");
 voice.SetOutputToNull();raw=ms.ToArray();}
 int n=raw.Length/2,begin=0,end=n;
 while(begin<end&&Math.Abs((int)BitConverter.ToInt16(raw,begin*2))<90)begin++;
 while(end>begin&&Math.Abs((int)BitConverter.ToInt16(raw,end*2-2))<90)end--;
 begin=Math.Max(0,begin-720);end=Math.Min(n,end+1440);
 if(end-begin<R)throw new Exception("Speech missing");
 double[] mix=new double[end-begin+(int)(R*.80)];int offset=(int)(R*.09);
 double low=0,bass=0,max=0;
 for(int i=0;i<end-begin;i++){
 double x=BitConverter.ToInt16(raw,(begin+i)*2)/32768.0;
 low+=.76*(x-low);bass+=.044*(x-bass);
 double s=Math.Tanh(1.38*(.42*x+.58*low-.73*bass));
 int k=offset+i;mix[k]+=s;mix[k+367]+=.073*s;mix[k+1031]+=.045*s;mix[k+1877]+=.023*s;
 }
 foreach(double s in mix)max=Math.Max(max,Math.Abs(s));
 if(max<.01)throw new Exception("Silence");
 for(int i=0;i<mix.Length;i++)mix[i]*=.65/max;
  double at=(offset+end-begin)/(double)R-.045;
 Tone(mix,at,493.883,.095);Tone(mix,at+.083,659.255,.105);Tone(mix,at+.16,987.767,.090);Tone(mix,at+.268,1318.51,.065);
 for(int i=0;i<R*.7;i++){
 double t=(double)i/R;
 double env=(1-Math.Exp(-28*t))*Math.Pow(1-t/.7,1.55);
 double phase=tau*(103*t+193*t*t);
 mix[(int)(at*R)+i]+=env*(.081*Math.Sin(phase)+.039*Math.Sin(phase*1.012)+.031*Math.Sin(phase*2.002)+.015*Math.Sin(phase*3));
 }
 using(var w=new BinaryWriter(File.Create("Reinitializing systems, Captain.wav"))){
 w.Write("RIFF".ToCharArray());w.Write(36+2*mix.Length);w.Write("WAVEfmt ".ToCharArray());w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(R);w.Write(2*R);w.Write((short)2);w.Write((short)16);w.Write("data".ToCharArray());w.Write(2*mix.Length);
 foreach(double s in mix)w.Write((short)(32767*s));}
 Console.WriteLine("Duration: {0:F2}s",mix.Length/(double)R);
 }}


