using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
class Bridge:Form{
 protected override void WndProc(ref Message m){if(m.Msg==0x11||m.Msg==0x16)Goodnight.Handle(m);base.WndProc(ref m);}
 PrivateFontCollection fonts=new PrivateFontCollection();
 Font title,label,small,large; Bitmap bg; int hover=-1,focus=-1;
 string[] labels={"Steam","Edge","Discord","Fluxer","Documents","Downloads","Pictures","Music","Videos","Files","Systems","HWiNFO","7-Zip","Task Manager"};
 string[] colors={"FFBF83","9EBDF5","C9AAF2","8CDACD","A7B9FF","7EDACB","FFAC90","CBAAFB","FBC775","FFD39E","A7B9FF","FFAC90","8CDACD","C9AAF2"};
 Rectangle[] rect=new Rectangle[19];
 string[] paths;
 static Color C(string h){return ColorTranslator.FromHtml("#"+h);}
 static string Folder(Environment.SpecialFolder f){return Environment.GetFolderPath(f);}
 public Bridge(){
 Text="Bajor Bridge";Icon=new Icon("Bridge.ico");FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ClientSize=new Size(752,534);DoubleBuffered=true;BackColor=C("090E20");KeyPreview=true;
 var area=Screen.FromPoint(Cursor.Position).WorkingArea;Location=new Point(area.Left+(area.Width-Width)/2,area.Bottom-Height-10);
 fonts.AddFontFile(Path.GetFullPath("bebasneue-BebasNeue-Regular.ttf"));fonts.AddFontFile(Path.GetFullPath("mplusrounded1c-MPLUSRounded1c-Medium.ttf"));
 title=new Font(fonts.Families[0],25,GraphicsUnit.Pixel);large=new Font(fonts.Families[0],43,GraphicsUnit.Pixel);label=new Font(fonts.Families[1],16,GraphicsUnit.Pixel);small=new Font(fonts.Families[1],13,GraphicsUnit.Pixel);
 bg=new Bitmap("Bajor.png");
 string desk=Folder(Environment.SpecialFolder.DesktopDirectory),pub=Folder(Environment.SpecialFolder.CommonDesktopDirectory);
 paths=new[]{Path.Combine(Folder(Environment.SpecialFolder.Programs),@"Steam\Steam.lnk"),pub+@"\Microsoft Edge.lnk",desk+@"\Discord.lnk",desk+@"\Fluxer.lnk",Folder(Environment.SpecialFolder.MyDocuments),Path.Combine(Folder(Environment.SpecialFolder.UserProfile),"Downloads"),Folder(Environment.SpecialFolder.MyPictures),Folder(Environment.SpecialFolder.MyMusic),Folder(Environment.SpecialFolder.MyVideos),"explorer.exe","ms-settings:",@"C:\Program Files\HWiNFO64\HWiNFO64.exe",@"C:\Program Files\7-Zip\7zFM.exe","taskmgr.exe"};
 for(int i=0;i<4;i++)rect[i]=new Rectangle(147+147*i,212,138,66);
 for(int i=0;i<10;i++)rect[4+i]=new Rectangle(147+117*(i%5),309+91*(i/5),110,58);
 rect[18]=new Rectangle(460,482,270,35);rect[17]=new Rectangle(134,124,178,51);rect[16]=new Rectangle(320,124,166,51);rect[15]=new Rectangle(494,124,180,51);rect[14]=new Rectangle(686,133,44,36);
 }
 void PaintText(Graphics g,string s,Font f,string col,Rectangle r){using(var b=new SolidBrush(C(col)))using(var fmt=new StringFormat(){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(s,f,b,r,fmt);}
 void Pill(Graphics g,Rectangle r,string col,int radius){
 using(var p=new GraphicsPath())using(var b=new SolidBrush(C(col))){int d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();g.FillPath(b,p);}}
  int sceneId;
 protected override void OnPaint(PaintEventArgs e){
 if(sceneId!=Watch.Scene){try{var next=new Bitmap(Watch.Art);var old=bg;bg=next;old.Dispose();sceneId=Watch.Scene;}catch{}}
 Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.Clear(BackColor);
 g.DrawImage(bg,new Rectangle(0,0,752,188),new Rectangle(0,0,bg.Width,bg.Width/4),GraphicsUnit.Pixel);
 using(var wash=new LinearGradientBrush(new Rectangle(0,0,752,188),Color.FromArgb(205,9,14,32),Color.Transparent,0f))g.FillRectangle(wash,0,0,752,188);
 PaintText(g,"BAJOR   /   DS9",large,"FFE3AD",new Rectangle(12,39,235,60));PaintText(g,Watch.Title+"     •     Bajoran sector",small,"E2E9FF",new Rectangle(11,92,230,24));
 Pill(g,rect[17],hover==17||focus==17?"FFFFFF":Watch.Band(5),24);PaintText(g,"ENGINEERING",title,"090E20",rect[17]);Pill(g,rect[16],hover==16||focus==16?"FFFFFF":Watch.Band(0),24);PaintText(g,"DASHBOARD",title,"090E20",rect[16]);Pill(g,rect[15],hover==15||focus==15?"FFFFFF":Watch.Band(3),24);PaintText(g,"GAME LIBRARY",title,"090E20",rect[15]);Pill(g,rect[14],hover==14?"FFFFFF":"FFBC8C",18);PaintText(g,"×",title,"090E20",rect[14]);
 string[] sect={"APPS","ARCHIVE","SYSTEMS"};
 for(int j=0;j<3;j++){
 int y=202+94*j;string c=Watch.Band(j*2);Pill(g,new Rectangle(19,y,118,80),c,28);
 using(var b=new SolidBrush(C(c))){g.FillRectangle(b,58,y,79,80);g.FillRectangle(b,115,y,614,5);}
 PaintText(g,sect[j],title,"101832",new Rectangle(20,y+4,116,73));}
 for(int i=0;i<14;i++){
 var r=rect[i];bool sel=i==hover||i==focus;
 Pill(g,r,sel?"FFF6DD":Watch.Band(i),i<4?32:15);
 PaintText(g,labels[i],i<4?title:(labels[i].Length>8?small:label),"0B1026",r);}
 Pill(g,new Rectangle(20,487,118,26),"FFBF83",13);
 PaintText(g,"LCARS   26",small,"101832",new Rectangle(20,486,118,27));
 PaintText(g,"TAB   Select     ENTER   Open     ESC   Close",small,"B9C5E5",new Rectangle(145,486,308,27));
 Pill(g,rect[18],hover==18||focus==18?"FFFFFF":"87CFC4",17);PaintText(g,"COMMAND CENTER     [C]",title,"090E20",rect[18]);
 }
 int Hit(Point p){return Array.FindIndex(rect,r=>r.Contains(p));}
 protected override void OnMouseMove(MouseEventArgs e){int i=Hit(e.Location);if(i!=hover){hover=i;focus=-1;Cursor=i<0?Cursors.Default:Cursors.Hand;Invalidate();}}
 void Launch(int i){if(i<0)return;if(i==18){Hide();Center.Open();return;}if(i==17){Hide();Schematic.Open();return;}if(i==16){Hide();Captain.Open();return;}if(i==15){Hide();GameDeck.Open();return;}if(i==14){Close();return;}try{if(i==9||i==10){FleetMenu.Launch(i==9?"":"--systems");Close();return;}Process.Start(new ProcessStartInfo(paths[i]){UseShellExecute=true});Close();}catch(Exception ex){MessageBox.Show(ex.Message,"Bajor");}}
 protected override void OnMouseClick(MouseEventArgs e){if(e.Button==MouseButtons.Left)Launch(Hit(e.Location));}
 protected override bool ProcessCmdKey(ref Message msg,Keys k){if(k==Keys.C){Launch(18);return true;}if(k==Keys.E){Launch(17);return true;}if(k==Keys.D){Launch(16);return true;}if(k==Keys.G){Launch(15);return true;}if(k==Keys.Escape){Close();return true;}if(k==Keys.Enter){Launch(focus);return true;}if(k==Keys.Tab||k==(Keys.Tab|Keys.Shift)){int pos=focus>=15?focus-1:focus;pos=(pos+(k==Keys.Tab?1:17))%18;focus=pos>=14?pos+1:pos;hover=-1;Invalidate();return true;}return base.ProcessCmdKey(ref msg,k);}
 [STAThread] static void Main(string[] args){Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);Application.EnableVisualStyles();using(var b=new Bridge()){if(args.Length>0&&args[0]=="preview"){using(var img=new Bitmap(752,534)){b.DrawToBitmap(img,b.ClientRectangle);img.Save("Bridge.png",System.Drawing.Imaging.ImageFormat.Png);}return;}Application.Run(b);}}
}








