using System;using System.Drawing;using System.Drawing.Drawing2D;
sealed partial class Center{
 int selected=Nav.Location==2?1:2;
 static readonly Point[] nodes={new Point(319,282),new Point(569,407),new Point(405,364),new Point(539,267),new Point(695,223),new Point(360,510),new Point(723,345),new Point(773,473),new Point(571,529),new Point(950,244)};
 static readonly string[] labels={"Deep Space","Bajor","Earth","Vulcan","Andoria","Risa","Deep Space Nine","Romulus","Badlands","Delta Quadrant"};
 public static void RefreshNav(){if(instance!=null&&!instance.IsDisposed&&instance.Visible&&instance.page==13)instance.Invalidate();}
 public static void Chart(){Open();if(instance!=null)instance.Go(13);}
 void ChartItems(){
 for(int j=0;j<10;j++){int id=j;TileAdd(labels[id],"",()=>{if(!Nav.Flying){selected=id;Nav.Message="Computer, "+Nav.Courses[id];}},H(Nav.Rgb[id]));}
 TileAdd(Nav.Flying?"Cancel route":"Engage","",()=>{if(Nav.Flying)Nav.Cancel();else Nav.Start(selected);},mint);
 TileAdd("Explore","",()=>Nav.Explore(),gold);
 TileAdd("Travel log","",()=>Nav.Log(),blue);
 TileAdd(Nav.Sound?"Sound on":"Sound off","",()=>{Nav.Sound=!Nav.Sound;Nav.Save();},violet);TileAdd("Away missions","",()=>Go(14),mint);}
 void ChartLayout(){items[14].area=new Rectangle(878,101,254,52);
 for(int i=0;i<10;i++)items[i].area=new Rectangle(nodes[i].X-76,nodes[i].Y-22,152,64);
 for(int i=10;i<14;i++)items[i].area=new Rectangle(227+229*(i-10),598,220,54);}
 void ChartPaint(Graphics g){
 int to=Nav.Flying?Nav.Target:selected;
 var a=nodes[Nav.Location];var b=nodes[to];
 Txt(g,"Stellar navigation",display,white,224,91,494,59);
 R(g,hover==23?white:mint,878,101,254,52,18);Txt(g,"Away missions    /    A",heading,ink,902,101,223,52);
 Txt(g,Nav.Message,body,dim,228,144,898,31);
 var rect=new Rectangle(226,185,908,402);var save=g.Save();g.SetClip(rect);
 using(var grad=new LinearGradientBrush(rect,H(0x0a1429),H(0x211937),34f))g.FillRectangle(grad,rect);
 using(var p=new Pen(Color.FromArgb(24,139,174,240)))using(var br=new SolidBrush(white)){
 for(int x=226;x<=1134;x+=57)g.DrawLine(p,x,185,x,587);
 for(int y=185;y<=587;y+=50)g.DrawLine(p,226,y,1134,y);
 if(Nav.Flying){var st=g.Save();g.TranslateTransform(226,185);g.ScaleTransform(908f/1672,402f/941);Holo.Paint(g,Nav.Progress*6,3,0,false);g.Restore(st);}
 var rnd=new Random(2929);
 for(int i=0;i<2200;i++){double r=365*rnd.NextDouble(),angle=r*.012+Math.PI*(i%2)+rnd.NextDouble()*.85;
 int x=(int)(618+Math.Cos(angle)*r),y=(int)(380+Math.Sin(angle)*r*.47-.26*(x-618));
 br.Color=Color.FromArgb(rnd.Next(18,115),i%4==0?gold:blue);g.FillEllipse(br,x,y,2,2);}
 for(int i=0;i<10;i++){p.Color=Color.FromArgb(45,blue);g.DrawLine(p,nodes[i],nodes[new[]{2,6,3,4,6,2,7,8,1,7}[i]]);}
 p.Color=mint;p.Width=2;p.DashStyle=DashStyle.Dash;g.DrawLine(p,a,b);p.DashStyle=DashStyle.Solid;
 for(int i=0;i<10;i++){int x=nodes[i].X,y=nodes[i].Y;var color=H(Nav.Rgb[i]);for(int j=22;j>6;j-=3){br.Color=Color.FromArgb(22,color);g.FillEllipse(br,x-j,y-j,j*2,j*2);}
 br.Color=color;g.FillEllipse(br,x-8,y-8,16,16);g.FillEllipse(Brushes.White,x-3,y-4,5,5);
 if(i==Nav.Location||i==to||hover==i+9){p.Color=hover==i+9?white:i==to?gold:mint;g.DrawEllipse(p,x-16,y-16,32,32);}
 var width=(int)g.MeasureString(labels[i],body).Width+10;R(g,ink,x-width/2,y+19,width,23,7);
 Txt(g,labels[i],body,i==to?gold:white,x-width/2+5,y+18,width,25);}
 if(Nav.Flying){float v=(float)Nav.Progress;float x=a.X+(b.X-a.X)*v,y=a.Y+(b.Y-a.Y)*v;
 p.Color=white;p.Width=3;g.DrawLine(p,a.X,a.Y,x,y);g.FillEllipse(Brushes.White,x-6,y-6,12,12);}
 }
 R(g,ink,889,326,231,243,15);
 Txt(g,Nav.Flying?"FROM":"LAST PORT",mono,mint,907,335,190,24);
 Txt(g,Nav.Names[Nav.Location],heading,white,907,357,208,39);
 Txt(g,Nav.Flying?"IN TRANSIT":"DESTINATION",mono,gold,907,405,209,26);
 Txt(g,Nav.Names[to],heading,white,907,429,210,42);
 Txt(g,Nav.Detail[to],small,dim,907,472,199,30);
 Txt(g,Nav.Flying?"WARP   "+(int)(100*Nav.Progress)+"%":Nav.Seen(to)?"VISITED":"UNEXPLORED",mono,mint,907,509,202,30);
 R(g,blue,907,545,Nav.Flying?(int)(191*Nav.Progress):191,4);
 g.Restore(save);
 for(int i=10;i<14;i++){var tile=items[i];var q=tile.area;R(g,hover==9+i?white:tile.c,q.X,q.Y,q.Width,q.Height,18);Txt(g,tile.name,heading,ink,q.X+18,q.Y,188,54);}
 }
}



