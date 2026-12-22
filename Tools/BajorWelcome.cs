using System;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;
class BajorWelcome {
 [DllImport("winmm.dll")]static extern uint waveOutGetNumDevs();
 [STAThread] static int Main(string[] args){
 string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Welcome aboard, Captain.wav");
 try{
 using(var p=new SoundPlayer(file)){
 p.Load();
 if(args.Length==1&&args[0]=="--check")return waveOutGetNumDevs()>0?0:2;
 Thread.Sleep(1800);
 for(int i=0;i<20&&waveOutGetNumDevs()==0;i++)Thread.Sleep(500);
 if(waveOutGetNumDevs()==0)return 2;
 p.PlaySync();return 0;}
 }catch{return 1;}
 }}
