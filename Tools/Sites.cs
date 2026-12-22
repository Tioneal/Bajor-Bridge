using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
class Sites{
 static Graphics g;static Random rand;
 static float R(double n){return (float)(rand.NextDouble()*n);}
 static Color C(int v){return Color.FromArgb(255,Color.FromArgb(v));}
 static Color M(Color a,Color b,double t){t=Math.Max(0,Math.Min(1,t));return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
 static void Box(Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 static void Oval(Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillEllipse(b,x-w/2,y-h/2,w,h);}
 static void Poly(Color c,params float[] a){var p=new PointF[a.Length/2];for(int i=0;i<p.Length;i++)p[i]=new PointF(a[2*i],a[2*i+1]);using(var b=new SolidBrush(c))g.FillPolygon(b,p);}
 static void Fade(Color a,Color b,int y,int h){using(var br=new LinearGradientBrush(new Rectangle(0,y,1672,h),a,b,90f))g.FillRectangle(br,0,y,1672,h);}
 static int[,] palette={{0x111a49,0xf4aa9e,0x534277,0x15172c},{0x438eb8,0xffe4ac,0x579586,0x133134},{0x265daa,0xffcf97,0x397b9c,0x122738},{0x762643,0xffcc79,0xba5736,0x351631},{0x101d53,0x8de7ee,0x4289b4,0x101936},{0x484296,0xffb874,0x2a8796,0x19223d},{0x130e37,0x8b87ea,0x474595,0x110f28},{0x063143,0xeddf9b,0x397754,0x0b2531},{0x2e1126,0xff8b36,0xa32a31,0x210e25},{0x301551,0xf69bc5,0x59439c,0x1b1537}};
 static Color sky,sun,land,ink,lit=C(0xffefa9);
 static void Ridge(float[] v,int x,int end,float h){if(end-x<=1)return;int mid=(x+end)/2;v[mid]=(v[x]+v[end])*.5f+R(h)-h*.52f;Ridge(v,x,mid,h*.59f);Ridge(v,mid,end,h*.59f);}
 static void Tree(float x,float y,float s,Color c){Box(c,x-s*.025f,y-s,s*.05f,s);
 for(int j=0;j<7;j++){float w=s*(.06f+j*.026f),b=y-s*(.7f-.1f*j);Poly(c,x-w,b,x,b-s*.32f,x+w,b,x,b-.02f*s);}}
 static void Hall(float x,float y,float s,int id){
 Color wall=M(ink,land,.32),roof=M(ink,sky,.18);float w=s*.24f;
 Box(wall,x-w,y-s,w*2,s);Box(land,x-w,y-s,w*.33f,s);
 if(id==1||id==7||id==3){for(int j=0;j<3;j++){float top=y-s+j*s*.18f;Poly(roof,x-w*1.7f,top,x,top-.24f*s,x+w*1.7f,top,x+w,top+.04f*s,x-w,top+.04f*s);}}
 else{Oval(wall,x,y-s,w*2,w*1.7f);Box(roof,x-w*1.5f,y-s*.91f,3*w,s*.075f);Box(lit,x-w*1.4f,y-s*.92f,2.8f*w,2);}
 Box(ink,x-1,y-s*1.48f,2,s*.49f);Oval(lit,x,y-s*1.48f,4,4);
 for(int j=0;j<5;j++)for(int i=0;i<4;i++)if(R(1)>.3)Box(lit,x-w*.69f+i*w*.39f,y-s*.51f+j*s*.095f,w*.17f,.037f*s);}
 static void Main(){
 for(int k=0;k<10;k++){
 rand=new Random(345+k*111);sky=C(palette[k,0]);sun=C(palette[k,1]);land=C(palette[k,2]);ink=C(palette[k,3]);
 using(var b=new Bitmap(1672,941,PixelFormat.Format32bppArgb)){
 using(g=Graphics.FromImage(b)){g.SmoothingMode=SmoothingMode.AntiAlias;Fade(sky,sun,0,600);Box(sun,0,599,1672,342);
 for(int i=0;i<1000;i++){float y=R(420);Oval(Color.FromArgb((int)R(180*(1-y/420)),Color.White),R(1672),y,1.7f,1.7f);}
 float x0=k==3?1180:k==5?622:k==7?430:k==9?646:1000+R(310),y0=208+R(60),size=k==0||k==9?310:k==5?125:192;
 for(int j=35;j>=1;j--)Oval(Color.FromArgb(4,lit),x0,y0,size+j*9,size+j*9);
 using(var path=new GraphicsPath()){path.AddEllipse(x0-size/2,y0-size/2,size,size);
 using(var brush=new LinearGradientBrush(path.GetBounds(),k==6?C(0x4eddfc):C(0xfff7db),M(sky,sun,.68),47f))g.FillPath(brush,path);
 var st=g.Save();g.SetClip(path);for(int i=0;i<80;i++){float y=y0-size/2+R(size);Box(Color.FromArgb(12,sun),x0-size,y,size*2,1+R(5));}g.Restore(st);}
 if(k==6)Oval(sky,x0,y0,147,147);
 if(k==9||k==0){var st=g.Save();g.TranslateTransform(x0,y0);g.RotateTransform(-19);for(int j=0;j<17;j++)using(var p=new Pen(Color.FromArgb(110,lit),1.7f))g.DrawArc(p,-410-j*3,-45-j,820+j*6,90+j*2,-48,276);g.Restore(st);}
 if(k==3||k==7||k==9)Oval(M(sun,lit,.55),x0-224,134,58,58);
 for(int j=0;j<26;j++){float x=R(1800),y=167+R(310),w=50+R(250);for(int i=0;i<28;i++){float u=R(1);Oval(Color.FromArgb(24,M(sun,Color.White,.3)),x-w*u,y-R(32)*u,w*.63f,4+R(21));}}
 bool sea=k==2||k==5||k==1||k==7;
 for(int j=0;j<5;j++){float[] h=new float[1673];h[0]=460+j*49;h[1672]=478+j*45;Ridge(h,0,1672,k==4?385:260);
 Color c=M(sun,land,.28+j*.17);if(j==4)c=M(land,ink,.33);
 for(int x=0;x<1672;x++){float y=h[x]-(float)Math.Cos(x*.006+j)*46;Box(c,x,y,1.1f,940-y);
 if(j==2&&k==4)Box(M(lit,c,.64),x,y,1.1f,Math.Max(0,(570-y)*.26f+R(13)));
 if(j==4&&sea&&k!=5&&R(1)<.1)Tree(x,y+8,10+R(30),c);}
 }
 if(sea){Fade(M(sun,land,.46),M(ink,land,.3),674,267);
 for(int i=0;i<3050;i++){float x=R(1672),y=674+R(266);Box(Color.FromArgb((int)(30+R(100)),Math.Abs(x-x0)<R(165)?lit:land),x,y,4+R(70),.4f+R(2));}}
 else{Fade(M(land,sun,.22),ink,681,260);for(int i=0;i<600;i++)Oval(Color.FromArgb(44,ink),R(1672),684+R(251),R(111),R(5));}
 if(k==2){for(int z=0;z<2;z++){float x=199+z*344;Box(ink,x,448,12,285);Box(lit,x,453,12,4);
 for(int j=0;j<344;j+=8){float h=110*(float)Math.Sin(j*Math.PI/344);Box(ink,x+j,466+h,9,4);Box(ink,x+j,466+h,1,134-h);}}Box(ink,0,596,905,11);}
 if(k!=9)for(int j=0;j<(k==2?35:7);j++){float x=720+R(352);Hall(x,682,32+R(k==2?178:74),k);}
 if(k!=9)Hall(896,686,k==5?106:187,k);Poly(ink,605,698,744,659,966,665,1132,698);
 if(k==3||k==4||k==8)for(int j=0;j<19;j++){float x=(j%2==0?0:1190)+R(450),h=90+R(320);Poly(M(land,ink,.39),x-55,748,x,749-h,x+33,764);Poly(land,x-55,748,x,749-h,x-23,748);}
 for(int j=0;j<2;j++){float x=j==0?0:1672,sgn=j==0?1:-1;
 Poly(ink,x,650,x+sgn*280,782,x+sgn*670,907,x+sgn*840,941,x,941);
 for(int i=0;i<560;i++){float u=R(625),y=692+u*.38f+R(135);Oval(ink,x+sgn*u,y,60+R(91),20+R(39));if(k==1||k==7||k==9)Oval(M(land,lit,R(.63)),x+sgn*u,y,4+R(7),5);}
 if(k==5){float x1=x+sgn*249;Poly(ink,x+sgn*72,887,x1,371,x+sgn*124,887);
 for(int i=0;i<16;i++){float dx=R(600)-300,dy=R(250)-105;Poly(ink,x1,371,x1+dx*.61f,298+dy*.41f,x1+dx,371+dy,x1+dx*.54f,343+dy*.36f);}}
 else if(k!=3&&k!=8)for(int i=0;i<27;i++){float u=R(400);Tree(x+sgn*u,770+u*.31f,38+R(410)*(1-u/440),ink);}}
 if(k==9){for(int j=0;j<40;j++){float x=R(1540),h=60+R(195);Poly(ink,x,774,x+24,774,x+12,769-h);Oval(ink,x+12,769-h,h*.56f,h*.19f);Oval(land,x+12,762-h,h*.5f,h*.134f);Oval(lit,x,762-h,6,5);}}
 if(k==0||k==6||k==8){for(int j=0;j<2;j++){float x=j*1672,dx=j==0?1:-1;Poly(ink,x,0,x+dx*459,0,x+dx*71,590,x+dx*391,940,x,940);Poly(land,x+dx*433,0,x+dx*446,0,x+dx*60,563);}
 Box(ink,0,805,1672,136);Box(land,0,805,1672,4);for(int i=0;i<28;i++)Box(i%4==0?lit:land,40+57*i,826,45,4);}
 }
 b.Save("Site30-"+k+".png");}}}
}

