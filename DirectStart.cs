using System.Diagnostics;using System;
using System.IO;
using System.Threading;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Runtime.InteropServices;
class DirectStart:ApplicationContext {
 delegate IntPtr Hook(int n,IntPtr w,IntPtr l);
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookEx(int kind,Hook fn,IntPtr mod,uint thread);
 [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr hook);
 [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int n,IntPtr w,IntPtr l);
 [DllImport("kernel32.dll")]static extern IntPtr GetModuleHandle(string name);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint flag);
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32.dll")]static extern IntPtr FindWindow(string cls,string name);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
 class Target {public IntPtr bar;public Rectangle bounds;}
 volatile Target target;
 volatile bool ending;
 readonly Bridge form=new Bridge(); readonly Engineering panelWindow=new Engineering(); readonly StartBadge badge=new StartBadge(); bool showBadge=true;volatile bool showApps=true,showStatus=true,showPanel=true;
 readonly Hook keys,mouse;
 readonly NotifyIcon tray;readonly RedAlert alert;
 IntPtr keyboard,pointer;
 int held;
 bool solo,click,paused;
 static bool Down(int v){return GetAsyncKeyState(v)<0;}
 static bool Modifier(){return Down(16)||Down(17)||Down(18);}
 void Locate(){
 AutomationElement button=null;IntPtr last=IntPtr.Zero;
 while(!ending){
 if(RedAlert.Full){if(badge.Visible)form.BeginInvoke(new Action(()=>badge.Hide()));Thread.Sleep(800);continue;}
 try{
 var bar=FindWindow("Shell_TrayWnd",null);
 if(bar!=last||button==null){
 last=bar;button=null;target=null;
 if(bar!=IntPtr.Zero)button=AutomationElement.FromHandle(bar).FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"StartButton"));
 }
 if(button!=null){
 var b=button.Current.BoundingRectangle;
 if(b.IsEmpty||b.Width<10||b.Width>180||b.Height<10||b.Height>180)target=null;
 else target=new Target{bar=bar,bounds=new Rectangle((int)b.X,(int)b.Y,(int)b.Width,(int)b.Height)};
 }
 }catch{button=null;target=null;}
  System.Collections.Generic.List<StartBadge.Tile> apps=null;try{if((showApps||showPanel) && target!=null)apps=StartBadge.Read(target.bar,showApps,showPanel);}catch{} if(showStatus&&target!=null)try{if(apps==null)apps=new System.Collections.Generic.List<StartBadge.Tile>();Live.Read(target.bar,apps);}catch{} if(!ending && form.IsHandleCreated)try{
 form.BeginInvoke(new Action(()=>{
 if(ending)return;
 var t=target;
 if(RedAlert.Full||t==null||(!showBadge&&!showApps&&!showStatus&&!showPanel)||paused){if(badge.Visible)badge.Hide();}
 else badge.Place(t.bar,t.bounds,apps,showBadge,showPanel);
 }));
 }catch(InvalidOperationException){return;}
 Thread.Sleep(RedAlert.Active?900:450);
 }
 }
 void Toggle(){
 if(ending||paused)return;
 if(form.Visible){form.Hide();return;}
 var area=Screen.FromPoint(Cursor.Position).WorkingArea;
 form.Location=new Point(area.Left+Math.Max(0,(area.Width-form.Width)/2),area.Bottom-form.Height-10);
 form.Show();form.BringToFront();form.Activate();SetForegroundWindow(form.Handle);
 }
 IntPtr Key(int n,IntPtr w,IntPtr l){
 if(n>=0&&!paused&&!ending){
 int vk=Marshal.ReadInt32(l);
 if(vk==91||vk==92){
 bool up=(Marshal.ReadInt32(l,8)&128)!=0;
 if(!up&&held!=vk){
 solo=!Modifier()&&!Down(vk==91?92:91);
 held=vk;
 if(solo){
 // The unused menu-mask virtual key prevents a bare Win release from opening Start.
 // Pass both real Win events through so Windows still handles its shortcuts.
 keybd_event(0xE8,0,0,UIntPtr.Zero);keybd_event(0xE8,0,2,UIntPtr.Zero);
 }
 }else if(up&&held==vk){
 bool show=solo&&!Modifier();held=0;solo=false;
 if(show)form.BeginInvoke(new Action(Toggle));
 }
 }else if(held!=0&&vk!=0xE8)solo=false;
 }
 return CallNextHookEx(IntPtr.Zero,n,w,l);
 }
 IntPtr Mouse(int n,IntPtr w,IntPtr l){
 if(n>=0&&!ending){
 int m=w.ToInt32();
 if(m==0x201||m==0x204||m==0x207||m==0x20A||m==0x20B)solo=false;
 if(m==0x202&&click){click=false;return (IntPtr)1;}
 if(m==0x201&&!paused&&!Modifier()&&!Down(91)&&!Down(92)){
 var t=target;
 var p=new Point(Marshal.ReadInt32(l),Marshal.ReadInt32(l,4));
 if(t!=null&&t.bounds.Contains(p)&&GetAncestor(WindowFromPoint(p),2)==t.bar){
 click=true;form.BeginInvoke(new Action(Toggle));return (IntPtr)1;
 }
 }
 }
 return CallNextHookEx(IntPtr.Zero,n,w,l);
 }
 DirectStart(){
 form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.Manual;
 form.FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;form.Hide();}};
 form.Deactivate+=(s,e)=>{if(!ending&&form.Visible)form.Hide();};
 var handle=form.Handle;
 var menu=new ContextMenuStrip();
 var open=menu.Items.Add("Open Bajor Bridge");
 var pause=new ToolStripMenuItem("Use Windows Start");pause.CheckOnClick=true;pause.CheckedChanged+=(s,e)=>{paused=pause.Checked;held=0;solo=false;};menu.Items.Add(pause);open.Click+=(s,e)=>{pause.Checked=false;Toggle();};
 var emblem=new ToolStripMenuItem("Show Starfleet emblem");emblem.CheckOnClick=true;emblem.Checked=true;
 emblem.CheckedChanged+=(s,e)=>showBadge=emblem.Checked;menu.Items.Add(emblem);
 var fleet=new ToolStripMenuItem("Theme taskbar apps");fleet.Checked=true;fleet.CheckOnClick=true;fleet.CheckedChanged+=(s,e)=>showApps=fleet.Checked;menu.Items.Add(fleet);var live=new ToolStripMenuItem("Theme live status");live.Checked=true;live.CheckOnClick=true;live.CheckedChanged+=(s,e)=>showStatus=live.Checked;menu.Items.Add(live);var panel=new ToolStripMenuItem("Show LCARS panel");panel.Checked=true;panel.CheckOnClick=true;panel.CheckedChanged+=(s,e)=>showPanel=panel.Checked;menu.Items.Add(panel);Goodnight.Menu(menu);SleepWake.Setup(menu);SessionCues.Setup(menu);UsbCues.Menu(menu);BluetoothCues.Menu(menu);panelWindow.Setup(menu);menu.Items.Add("Exit until next sign-in",null,(s,e)=>ExitThread());
 tray=new NotifyIcon{Icon=form.Icon,Text="Bajor Bridge  |  Shift + Start for Windows",ContextMenuStrip=menu,Visible=true};
 Holo.Load();Nav.Load();Away.Load();GameFocus.Setup(menu);alert=new RedAlert(form,panelWindow,tray,menu);StationMonitor.Setup(menu);Voice.Setup(form,alert,menu);Watch.Setup(menu,form);Dusk.Setup(menu);GameDeck.Alert=alert;GameDeck.Listen(form);menu.Items.Insert(0,new ToolStripMenuItem("Game library",null,(s,e)=>GameDeck.Open()));Captain.Setup(form,menu);menu.Items.Insert(0,new ToolStripMenuItem("Main engineering",null,(s,e)=>Schematic.Open()));Schematic.Listen(form);Ambience.Setup(menu); var service=new ToolStripMenuItem("Maintenance and backups");
 string loc=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BajorMaintenance");
 var summary=service.DropDownItems.Add("Awaiting first check");summary.Enabled=false;
 service.DropDownOpening+=(s,e)=>{try{var file=Path.Combine(loc,"Status.txt");summary.Text=File.GetLastWriteTime(file)<DateTime.Now.AddHours(-26)?"Check overdue":File.ReadAllLines(file)[0];}catch{summary.Text="Awaiting first check";}};
 service.DropDownItems.Add("Diagnostic report",null,(s,e)=>{try{Process.Start(new ProcessStartInfo(Path.Combine(loc,"Status.txt")){UseShellExecute=true});}catch{MessageBox.Show("Report unavailable.");}});
 service.DropDownItems.Add("Run scheduled check now",null,(s,e)=>{try{Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"schtasks.exe"),"/Run /TN \"Bajor Daily Operations\""){UseShellExecute=false,CreateNoWindow=true});}catch{MessageBox.Show("Task unavailable.");}});
 service.DropDownItems.Add("Open Bajor backups",null,(s,e)=>{try{Process.Start("explorer.exe","\"D:\\Starfleet Recovery\\Phase20\\Snapshots\"");}catch{}});
 menu.Items.Insert(2,service);FleetMenu.Setup(menu);Center.Setup(form,menu,alert);Mission.Setup(alert);tray.DoubleClick+=(s,e)=>Toggle();
 keys=Key;mouse=Mouse;
 var h=GetModuleHandle(null);
 keyboard=SetWindowsHookEx(13,keys,h,0);pointer=SetWindowsHookEx(14,mouse,h,0);
 if(keyboard==IntPtr.Zero||pointer==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();
 var thread=new Thread(Locate){IsBackground=true};thread.SetApartmentState(ApartmentState.MTA);thread.Start();
 }
 protected override void ExitThreadCore(){
 ending=true;Center.Shutdown();Captain.Shutdown();Watch.Close();Ambience.Stop();Schematic.Shutdown();GameDeck.Shutdown();Dusk.Close();Voice.Close();StationMonitor.Close();alert.Dispose();GameFocus.End();UnhookWindowsHookEx(keyboard);UnhookWindowsHookEx(pointer);tray.Visible=false;tray.Dispose();panelWindow.Dispose();badge.Dispose();form.Dispose();base.ExitThreadCore();}
 [STAThread] static void Main(string[] args){if(args.Length==1&&args[0]=="--check-hail"){Environment.ExitCode=Away.CheckHail();return;}if(args.Length==1&&args[0]=="--check-away"){Environment.ExitCode=Away.Check();return;}if(args.Length==1&&args[0]=="--check-nav"){Environment.ExitCode=Nav.Check();return;}if(args.Length==1&&args[0]=="--check-holo"){Environment.ExitCode=Holo.Check();return;}if(args.Length==1&&args[0]=="--check-mission"){Environment.ExitCode=Mission.Check();return;}
 Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);SetProcessDPIAware();Application.EnableVisualStyles();
 if(args.Length==1&&args[0]=="--check-captain"){Environment.ExitCode=Captain.Check();return;}if(args.Length==1&&(args[0]=="--check-themes"||args[0]=="--cycle-themes")){Environment.ExitCode=Watch.Check(args[0]=="--cycle-themes");return;}if(args.Length==1&&args[0]=="--check-library"){Environment.ExitCode=GameDeck.Check();return;}if(args.Length==1&&args[0]=="--check-dusk"){Environment.ExitCode=Dusk.Check();return;}if(args.Length==1&&args[0]=="--check-ambience"){Environment.ExitCode=Ambience.Test();return;}if(args.Length==1&&args[0]=="--check-center"){Environment.ExitCode=Center.Check();return;}if(args.Length==1&&args[0]=="--check-focus"){Environment.ExitCode=GameFocus.Test();return;}if(args.Length==1&&args[0]=="--check-ship"){Environment.ExitCode=Schematic.Check();return;}if(args.Length==1&&args[0]=="--check-ai"){Environment.ExitCode=Voice.TestAI();return;}if(args.Length==1&&args[0]=="--check-voice"){Environment.ExitCode=Voice.Check();return;}if(args.Length==1&&args[0]=="--check-monitor"){Environment.ExitCode=StationMonitor.Check();return;}if(args.Length==1&&args[0]=="--check-red"){Environment.ExitCode=RedAlert.Check();return;}if(args.Length==1&&args[0]=="--engineering"){using(var ui=new Engineering())ui.Preview();return;}if(args.Length==1&&args[0]=="--check-bt"){Environment.ExitCode=BluetoothCues.Check();return;}if(args.Length==1&&(args[0]=="--bt-on"||args[0]=="--bt-off")){Environment.ExitCode=BluetoothCues.Play(args[0]=="--bt-on"?0:1);return;}if(args.Length==1&&args[0]=="--check-usb"){Environment.ExitCode=UsbCues.Check();return;}if(args.Length==1&&(args[0]=="--connect-preview"||args[0]=="--disconnect-preview")){Environment.ExitCode=UsbCues.Play(args[0]=="--connect-preview"?0:1);return;}if(args.Length==1&&args[0]=="--preview-signout"){Environment.ExitCode=Goodnight.PreviewSignOut();return;}if(args.Length==1&&args[0]=="--check-session"){Environment.ExitCode=SessionCues.Check();return;}if(args.Length==1&&(args[0]=="--lock-preview"||args[0]=="--unlock-preview")){Environment.ExitCode=SessionCues.Play(args[0]=="--lock-preview"?0:1);return;}if(args.Length==1&&args[0]=="--check-power"){Environment.ExitCode=SleepWake.Check();return;}if(args.Length==1&&(args[0]=="--standby"||args[0]=="--wake")){Environment.ExitCode=SleepWake.Play(args[0]=="--standby"?0:1);return;}if(args.Length==1&&args[0]=="--preview-restart"){Environment.ExitCode=Goodnight.PreviewRestart();return;}if(args.Length==1&&args[0]=="--check-sound"){Environment.ExitCode=Goodnight.Check();return;}if(args.Length==1&&args[0]=="--preview-sound"){Environment.ExitCode=Goodnight.Preview();return;}if(args.Length==1&&args[0]=="preview"){Live.Preview();return;}bool first;using(var mutex=new Mutex(true,@"Local\BajorBridgeStart_41DF9D",out first)){
 bool center=args.Length==1&&args[0]=="--center";bool ship=args.Length==1&&args[0]=="--engineering";bool library=args.Length==1&&args[0]=="--library";bool dashboard=args.Length==1&&args[0]=="--dashboard";if(first){var app=new DirectStart();if(center)Center.Request();if(ship)Schematic.Request();if(library)GameDeck.Request();if(dashboard)Captain.Request();Application.Run(app);}else if(center)Center.Request();else if(ship)Schematic.Request();else if(library)GameDeck.Request();else if(dashboard)Captain.Request();
 }}
}






































