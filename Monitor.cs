using System;
using System.IO;
using System.Threading;
using System.Media;
using System.Windows.Forms;
using Windows.Networking.Connectivity;
static class StationMonitor {
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string PathFor(int i,string ext){return Path.Combine(root,"Station"+i+ext);}
 static string[] labels={"Link lost","Link restored","CPU temperature","GPU temperature","Storage","Memory","Download complete"};
 static volatile string status="Sampling...",disks="",network="";
 static System.Threading.Timer timer;
 static FileSystemWatcher watcher;
 static EventWaitHandle ready;
 static volatile bool sleeping,closed;
 static long resume,download;
 static int busy;
 static Telemetry telemetry;
 static long Now(){return System.Diagnostics.Stopwatch.GetTimestamp()/System.Diagnostics.Stopwatch.Frequency;}
 static bool Quiet(){return closed||sleeping||Now()<Interlocked.Read(ref resume);}
 public static void Power(int r){
 if(r==4)sleeping=true;
 if(r==7||r==18||r==6){Interlocked.Exchange(ref resume,Now()+20);sleeping=false;Interlocked.Exchange(ref download,0);}
 }
 static bool Allowed(int i){return !Quiet()&&((!RedAlert.Active&&!Voice.Silent&&!Mission.Quiet)||i==2||i==3||i==5)&&!File.Exists(PathFor(i,".disabled"));}
 static void Say(int i,bool preview){
 if(!preview&&!Allowed(i))return;
 ThreadPool.QueueUserWorkItem(delegate{
 lock(AlertSounds.gate){
 if(!preview&&!Allowed(i))return;
 try{using(var p=new SoundPlayer(PathFor(i,".wav"))){p.Load();p.PlaySync();}}catch{}
 }});
 }
 class Rule {
 long since=-1,next;bool fired;public bool Warning;
 public bool Test(bool bad,bool clear,long t,int hold,int cooldown,bool allowed){
 if(clear){fired=false;Warning=false;}
 if(!bad){since=-1;return false;}
 if(since<0)since=t;
 if(t-since>=hold)Warning=true;if(fired||t-since<hold||t<next||!allowed)return false;
 fired=true;next=t+cooldown;return true;}
 }
 class Link {
 public bool online=true;long changed=-1,next;bool announced;
 public int Update(bool up,long t,bool enabled){
 if(up==online){changed=-1;return -1;}
 if(changed<0)changed=t;
 if(t-changed<10)return -1;
 online=up;changed=-1;
 if(!up){announced=enabled&&t>=next;if(announced){next=t+120;return 0;}}
 else if(announced&&enabled)return 1;
 return -1;}
 }
 static Link link=new Link();
 static Rule cpu=new Rule(),gpu=new Rule(),ram=new Rule();static Rule[] space={new Rule(),new Rule(),new Rule()};
 static bool Final(string old,string name){
 string a=Path.GetExtension(old).ToLowerInvariant(),b=Path.GetExtension(name).ToLowerInvariant();
 return (a==".crdownload"||a==".part")&&b!=".crdownload"&&b!=".part"&&b!=".tmp"&&File.Exists(name);}
 static void Watch(string dir){
 var w=new FileSystemWatcher(dir){NotifyFilter=NotifyFilters.FileName};
 w.Renamed+=(s,e)=>{if(Final(e.OldFullPath,e.FullPath)&&Allowed(6))Interlocked.Exchange(ref download,Now());};
 w.Error+=(s,e)=>{if(watcher==w)watcher=null;w.Dispose();};
 watcher=w;try{w.EnableRaisingEvents=true;}catch{watcher=null;w.Dispose();throw;}}
 static string Dir(){return (string)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders","{374DE290-123F-4565-9164-39C4925E467B}",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"));}
 static long nextFile,nextDisk;
 public static string Network{get{
 if(network.Length!=0)return network;
 try{var p=NetworkInformation.GetInternetConnectionProfile();
 network=p!=null&&p.GetNetworkConnectivityLevel()==NetworkConnectivityLevel.InternetAccess?"Internet online":"Internet offline";}
 catch{return "Internet status unavailable";}return network;}} public static string Report(){
 using(var t=new Telemetry()){var d=t.Health();
 return "Captain. "+(Mission.Title+". ")+
 (d.chip>0?"Processor "+d.chip.ToString("F0")+" degrees Celsius. ":"Processor temperature unavailable. ")+
 (d.temp>0?"Graphics "+d.temp.ToString("F0")+" degrees. ":"Graphics temperature unavailable. ")+
 (d.mem>=0?d.mem.ToString("F1")+" gigabytes of memory available. ":"")+network+".";}}
 static string Temp(double c){return c>0?c.ToString("F0")+" C":"unavailable";}
 static void Sample(bool test){
 long t=Now();
 if(watcher==null)try{Watch(Dir());}catch{}
 if(telemetry==null)telemetry=new Telemetry();
 var d=telemetry.Health();
 status="CPU "+Temp(d.chip)+(d.libre?" (Libre)":d.chip>0?" (HWiNFO)":"")+"    GPU "+Temp(d.temp)+"    RAM "+(d.mem<0?"n/a":d.mem.ToString("F1")+" GiB free");
 if(!test){
 if(cpu.Test(d.chip>=85,d.chip>=0&&d.chip<80,t,15,300,Allowed(2)))Say(2,false);
 if(gpu.Test(d.temp>=87,d.temp>=0&&d.temp<82,t,15,300,Allowed(3)))Say(3,false);
 if(ram.Test(d.mem>=0&&d.mem<1.5,d.mem>=2.5,t,15,300,Allowed(5)))Say(5,false);
 Mission.Warning=cpu.Warning||gpu.Warning||ram.Warning;
 long done=Interlocked.Read(ref download);
 if(done>0&&t-done>=2&&Interlocked.CompareExchange(ref download,0,done)==done&&t>=nextFile&&Allowed(6)){nextFile=t+15;Say(6,false);}
 }
 try{
 var profile=NetworkInformation.GetInternetConnectionProfile();
 bool up=profile!=null&&profile.GetNetworkConnectivityLevel()==NetworkConnectivityLevel.InternetAccess;
 network=up?"Internet online":"Internet offline";
 if(!test){int n=link.Update(up,t,!RedAlert.Active);if(n>=0)Say(n,false);}
 }catch{network="Internet status unavailable";}
 if(t>=nextDisk){
 nextDisk=t+60;string info="";bool notify=false;
 foreach(string drive in new[]{"C","D","E"})try{
 var disk=new DriveInfo(drive);double free=disk.AvailableFreeSpace/1073741824.0,limit=Math.Min(50,disk.TotalSize/1073741824.0*.05);
 info+=drive+"  "+free.ToString("F1")+" GiB"+(free<limit?" LOW":"")+"    ";
 if(!test)notify|=space[drive[0]-'C'].Test(free<limit,free>limit*1.2,t,60,3600,Allowed(4));
 }catch{info+=drive+" unavailable    ";}
 disks=info;
 if(notify)Say(4,false);
 }
 }
 public static void Detail(bool fast){if(timer!=null&&!closed)timer.Change(1000,fast?2000:5000);} static void Tick(object unused){
 if(Quiet()||Interlocked.Exchange(ref busy,1)!=0)return;
 try{Sample(false);if(ready==null)ready=new EventWaitHandle(true,EventResetMode.ManualReset,@"Local\BajorMonitorReady_"+System.Diagnostics.Process.GetCurrentProcess().Id);}
 catch{status="Sampling interrupted, retrying";}finally{Volatile.Write(ref busy,0);}
 }
 public static void Setup(ContextMenuStrip menu){
 var sub=new ToolStripMenuItem("Computer monitoring");
 menu.Items.Insert(0,sub);
 var a=sub.DropDownItems.Add(status);var b=sub.DropDownItems.Add(" ");var c=sub.DropDownItems.Add(" ");
 sub.DropDownOpening+=(s,e)=>{a.Text=status;b.Text=disks;c.Text=network+"    Downloads "+(watcher==null?"unavailable":"watching");};
 sub.DropDownItems.Add(new ToolStripSeparator());
 for(int j=0;j<labels.Length;j++){
 int i=j;string file=PathFor(i,".disabled");var item=new ToolStripMenuItem(labels[i]){Checked=!File.Exists(file)};
 item.Click+=(s,e)=>{try{if(item.Checked)File.WriteAllText(file,"off");else File.Delete(file);}catch{}item.Checked=!File.Exists(file);};
 sub.DropDownItems.Add(item);}
 var previews=new ToolStripMenuItem("Preview voice");
 sub.DropDownItems.Add(previews);
 for(int j=0;j<labels.Length;j++){int i=j;previews.DropDownItems.Add(labels[i],null,(s,e)=>Say(i,true));}
 timer=new System.Threading.Timer(Tick,null,12000,5000);
 }
 public static void Close(){closed=true;if(timer!=null)timer.Dispose();if(watcher!=null)watcher.Dispose();}
 public static int Check(){
 try{
 for(int i=0;i<7;i++)using(var p=new SoundPlayer(PathFor(i,".wav")))p.Load();
 var r=new Rule();if(r.Test(true,false,0,15,300,true)||!r.Test(true,false,15,15,300,true)||r.Test(true,false,320,15,300,true))return 71;
 r.Test(false,true,321,15,300,true);r.Test(true,false,322,15,300,true);if(r.Test(true,false,340,15,300,false)||!r.Test(true,false,341,15,300,true))return 72;
 var cool=new Rule();cool.Test(true,false,0,0,300,true);cool.Test(false,true,1,0,300,true);
 if(cool.Test(true,false,299,0,300,true)||!cool.Test(true,false,300,0,300,true))return 78;
 var l=new Link();if(l.Update(false,0,true)!=-1||l.Update(false,10,true)!=0||l.Update(true,11,true)!=-1||l.Update(true,21,true)!=1)return 73;
 RedAlert.Active=true;for(int i=0;i<7;i++)if(Allowed(i)!=(i==2||i==3||i==5))return 74;RedAlert.Active=false;
 string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
 Watch(dir);string f=Path.Combine(dir,"trial");File.WriteAllText(f+".crdownload","test");File.Move(f+".crdownload",f);
 Thread.Sleep(600);watcher.Dispose();watcher=null;File.Delete(f);Directory.Delete(dir);
 if(download==0)return 75;
 if(Telemetry.Fresh(160000000,60)||Telemetry.Fresh(1,0)||!Telemetry.Fresh(1000,60))return 79;Sample(true);File.WriteAllLines(Path.Combine(root,"MonitorCheck.txt"),new[]{status,disks,network,"Downloads "+(watcher!=null)});
 return watcher==null||network.Contains("unavailable")?76:0;
 }catch(Exception ex){File.WriteAllText(Path.Combine(root,"MonitorCheck.txt"),ex.ToString());return 77;}
 }
}







