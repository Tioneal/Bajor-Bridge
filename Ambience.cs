using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
static class Ambience{
 const int Rate=24000, Frames=1200;
 static string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Ambience19.ini");
 static volatile bool on=true,air=true,tones=true,traffic=true,stopping;
 static volatile int level=2;
 static volatile string status="Starting";
 static Thread worker;static EventWaitHandle live;
 static long playhead;
 static AutoResetEvent wake=new AutoResetEvent(false);
 static float[] sine=Table();
 static float[] Table(){var v=new float[16384];for(int i=0;i<v.Length;i++)v[i]=(float)Math.Sin(i*Math.PI/8192);return v;}
 static double S(double x){return sine[(int)((long)(x*16384)&16383)];}
 public static double Transit{get{if(!traffic||!on||RedAlert.Active||RedAlert.GamingNow||Voice.BlockBrief)return -1;double t=Interlocked.Read(ref playhead)/(double)Rate%97;return t>=12&&t<22?(t-12)/10:-1;}}
 [StructLayout(LayoutKind.Sequential)]struct Idle{public uint size,tick;}
 [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Idle i);
 static bool IdleNow(){var i=new Idle{size=8};return GetLastInputInfo(ref i)&&unchecked((uint)Environment.TickCount-i.tick)>600000;}
 static bool Allowed(){return on&&Holo.Scene!=7&&!Mission.Mute&&!Voice.BlockBrief&&!RedAlert.Active&&!RedAlert.GamingNow&&!IdleNow();}
 static bool Duck(){if(Voice.Talking||Captain.Reading||Voice.Silent)return true;if(!Monitor.TryEnter(AlertSounds.gate))return true;Monitor.Exit(AlertSounds.gate);return false;}
 sealed class Synth{
 double tone28,rain28;uint seed=12275;long frame=0;double l,r,low,high,gain,fan,bell,ship;
 double Noise(){seed=unchecked(1664525u*seed+1013904223u);return seed/2147483648.0-1;}
 static double Note(double t,double hz){if(t<0||t>1.1)return 0;double fall=1-t/1.1;return Math.Min(1,t*35)*fall*fall*fall*(S(t*hz)+.2*S(t*hz*2.003));}
 static short Pcm(double v){return (short)Math.Max(-32760,Math.Min(32760,v*32767));}
 public void Render(short[] b,double target,bool day){
 int env=Holo.Enabled?Holo.Scene:1;double target28=env==3?1:env==5?.55:env==2?.34:0,rainTarget=Holo.Conditions==1?1:0;
 double f=air?1:0,c=tones&&day?1:0,h=traffic?1:0;
 for(int i=0;i<b.Length;i+=2,frame++){
 double t=frame/(double)Rate;
 gain+=(target-gain)*(target<gain?.0022:.000055);
 fan+=(f-fan)*.00015;bell+=(c-bell)*.00015;ship+=(h-ship)*.00015;
 double x=Noise(),y=Noise();l+=.105*(x-l);r+=.105*(y-r);low+=.012*(l-low);high+=.012*(r-high);
 double a=.88+.08*S(.057*t)+.04*S(.133*t);
 double motor=.32*S(54.98*t+.032*S(.17*t))+.19*S(110*t+.024*S(.1*t))+.078*S(164.86*t)+.035*S(220.2*t);
 double wash=.38+.10*S(.042*t)+.04*S(.23*t);
 double left=motor*a+.073*S(82.39*t)+fan*wash*(l-low*.7);
 double right=motor*a+.073*S(82.52*t+.12)+fan*wash*(r-high*.7);
 double z=t%97-12;
 if(z>=0&&z<10){double u=z*.1,p=S(.5*u);double fly=ship*p*p*(.18*S(237*z-4.3*z*z)+.08*S(361*z-6.5*z*z)+.36*(l+r));left+=fly*(1-u);right+=fly*u;}
 double q=t%113;
 if(bell>.001){
 double fx=.066*bell*(Note(q-31,659.25)+.75*Note(q-31.21,987.77)+Note(q-76,587.33)+.84*Note(q-76.18,440)+.55*Note(q-76.57,880));
 left+=fx*(q<60?.48:1);right+=fx*(q<60?1:.48);}
 tone28+=.0001*(target28-tone28);rain28+=.0001*(rainTarget-rain28);
 if(tone28>.001){left+=tone28*(.11*S(73*t)+.21*low);right+=tone28*(.11*S(73.35*t)+.21*high);}
 left+=rain28*.12*x;right+=rain28*.12*y;b[i]=Pcm(left*gain);b[i+1]=Pcm(right*gain);
 }
 Interlocked.Exchange(ref playhead,frame);}
 }
 [StructLayout(LayoutKind.Sequential,Pack=2)]struct Format{public ushort type,channels;public uint rate,bytes;public ushort align,bits,extra;}
 [StructLayout(LayoutKind.Sequential)]struct Header{public IntPtr data;public uint length,recorded;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;}
 [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr dev,uint id,ref Format fmt,IntPtr callback,IntPtr inst,uint flags);
 [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr dev,IntPtr head,int size);
 [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr dev,IntPtr head,int size);
 [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr dev,IntPtr head,int size);
 [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr dev);
 [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr dev);
 static void Check(uint rc){if(rc!=0)throw new IOException("Audio device "+rc);}
 static double Level(bool day){return (level==1?.023:level==2?.048:.084)*(day?1:.68);}
 static void Stream(Synth synth,bool test){
 var fmt=new Format{type=1,channels=2,rate=Rate,bytes=Rate*4,align=4,bits=16};
 int size=Marshal.SizeOf(typeof(Header));IntPtr dev;
 var ptr=new IntPtr[3];var samples=new short[Frames*2];int ready=0;
 Check(waveOutOpen(out dev,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
 try{
 for(int i=0;i<3;i++){
 ptr[i]=Marshal.AllocHGlobal(size+Frames*4);
 Marshal.StructureToPtr(new Header{data=IntPtr.Add(ptr[i],size),length=Frames*4},ptr[i],false);
 Check(waveOutPrepareHeader(dev,ptr[i],size));ready++;}
 int count=0,fade=0;var time=Stopwatch.StartNew();
 while(true){
 IntPtr p=ptr[count%3];
 if(count>=3&&(Marshal.ReadInt32(p,24)&1)==0){if(time.ElapsedMilliseconds>2000)throw new IOException("Audio output stalled");Thread.Sleep(9);continue;}
 bool day=Watch.Daylight;
 if(!test&&(stopping||!Allowed()))fade++;else fade=0;
 if(fade>5||test&&count>=12)break;
 bool duck=Duck();
 if(!test)synth.Render(samples,fade>0?0:Level(day)*(duck?.07:1)*(Mission.Current==5?.35:1),day);
 Marshal.Copy(samples,0,IntPtr.Add(p,size),samples.Length);
 Check(waveOutWrite(dev,p,size));count++;time.Restart();if(count==8&&live!=null)live.Set();
 status=duck?"Quiet during speech or silence":day?"Day watch":"Night watch";
 }
 }finally{
 if(live!=null)live.Reset();waveOutReset(dev);
 for(int i=0;i<3;i++)if(ptr[i]!=IntPtr.Zero&&(i>=ready||waveOutUnprepareHeader(dev,ptr[i],size)==0))Marshal.FreeHGlobal(ptr[i]);
 waveOutClose(dev);}
 }
 static void Run(){var synth=new Synth();while(!stopping){
 try{if(Allowed()){Stream(synth,false);continue;}
 status=!on?"Off":Holo.Scene==7?"Paused for cinema":Mission.Mute?"Paused by Mission Control":RedAlert.Active||RedAlert.GamingNow?"Paused for gaming":"Paused • locked or idle";wake.WaitOne(1200);}
 catch{status="Waiting for audio output";wake.WaitOne(6000);}}}
 static void Save(){try{File.WriteAllLines(file,new[]{on.ToString(),level.ToString(),air.ToString(),tones.ToString(),traffic.ToString()});}catch{status="Cannot save preferences";}wake.Set();}
 public static string State{get{return on?status:"Off";}}public static bool Choice(int i){return i==0?on:i<4?level==i:i==4?air:i==5?tones:traffic;} public static void Enable(bool value){on=value;Save();}
 public static void Setup(ContextMenuStrip menu){
 try{var a=File.ReadAllLines(file);if(a.Length==5){on=bool.Parse(a[0]);level=Math.Max(1,Math.Min(3,int.Parse(a[1])));air=bool.Parse(a[2]);tones=bool.Parse(a[3]);traffic=bool.Parse(a[4]);}}catch{}
 var group=new ToolStripMenuItem("Ship ambience");menu.Items.Insert(1,group);
 var info=group.DropDownItems.Add(status);info.Enabled=false;
 var opts=new ToolStripMenuItem[7];string[] titles={"Background ship sounds","Soft","Standard","Full","Ventilation","Day watch console tones","Shuttle flybys • sound and lights"};
 for(int i=0;i<opts.Length;i++){int j=i;if(i==1||i==4)group.DropDownItems.Add(new ToolStripSeparator());
 opts[i]=new ToolStripMenuItem(titles[i]);group.DropDownItems.Add(opts[i]);opts[i].Click+=(s,e)=>{if(j==0)on=!on;else if(j<=3)level=j;else if(j==4)air=!air;else if(j==5)tones=!tones;else traffic=!traffic;Save();};}
 group.DropDownOpening+=(s,e)=>{info.Text=status;opts[0].Checked=on;for(int j=1;j<=3;j++)opts[j].Checked=level==j;opts[4].Checked=air;opts[5].Checked=tones;opts[6].Checked=traffic;};
 live=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\BajorSoundscape_"+Process.GetCurrentProcess().Id);worker=new Thread(Run){Name="Bajor soundscape",IsBackground=true,Priority=ThreadPriority.BelowNormal};worker.Start();}
 public static void Stop(){stopping=true;wake.Set();if(worker!=null)worker.Join(650);}
 public static int Test(){
 try{var synth=new Synth();short[] b=new short[Frames*2];double sum=0,peak=0;long stereo=0;int fly=0;
 var sw=Stopwatch.StartNew();
 for(int j=0;j<2300;j++){synth.Render(b,Level(true),true);if(Transit>=0)fly++;
 for(int i=0;i<b.Length;i++){double v=b[i]/32768.0;sum+=v*v;peak=Math.Max(peak,Math.Abs(v));if(i%2==1&&b[i]!=b[i-1])stereo++;}}
 long elapsed=sw.ElapsedMilliseconds;
 for(int i=0;i<5;i++)synth.Render(b,0,false);
 File.WriteAllText("AmbienceTest.txt","Fly "+fly+" peak "+peak+" end "+b[0]);if(Array.Exists(b,x=>x!=0)||stereo==0||peak>.1||peak<.01||fly!=321)return 1;
 RedAlert.Active=true;if(Allowed())return 2;RedAlert.Active=false;RedAlert.GamingNow=true;if(Allowed())return 3;RedAlert.GamingNow=false;
 Stream(synth,true);
 File.WriteAllText("AmbienceTest.txt",String.Format("115 s in {0} ms. Peak {1:F1} dBFS, RMS {2:F1} dBFS. Stereo, flyby, fade, gaming and silent device stream passed.",elapsed,20*Math.Log10(peak),10*Math.Log10(sum/(2300*b.Length))));return 0;
 }catch(Exception ex){File.WriteAllText("AmbienceTest.txt",ex.ToString());return 4;}}
}







