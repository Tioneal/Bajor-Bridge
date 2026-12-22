using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
class Sky{
 static double[,] seed=new double[512,512];
 static double N(double x,double y){
 x+=4096;y+=4096;int a=(int)x&511,b=(int)y&511,c=(a+1)&511,d=(b+1)&511;
 x-=(int)x;y-=(int)y;x=x*x*(3-2*x);y=y*y*(3-2*y);
 return (seed[a,b]*(1-x)+seed[c,b]*x)*(1-y)+(seed[a,d]*(1-x)+seed[c,d]*x)*y;}
 static double F(double x,double y){double f=0,m=.5;for(int j=0;j<8;j++){f+=N(x,y)*m;m*=.53;double v=x;x=x*1.68-y*1.18;y=v*1.18+y*1.68;}return f;}
 static int C(double x){return Math.Min(255,Math.Max(0,(int)x));}
 static int R(double r,double g,double b){return (-1<<24)|(C(r)<<16)|(C(g)<<8)|C(b);}
 static double Sat(double x){return Math.Min(1,Math.Max(0,x));}
 static double Mix(double x,double y,double v){return x+(y-x)*Sat(v);}
 static int[] sky={0,0,0x3889ff,0xff582a,0x56d6fd,0xfab169,0xb072ff,0x3fe090,0xff4a22,0xf88aca};
 static double[] coast={-17,15,-16,27,-5,36,10,37,24,32,33,31,44,12,51,11,42,-2,39,-14,33,-26,20,-35,13,-29,9,-5,9,4,-4,5};
 static bool Africa(double x,double y){bool inside=false;for(int i=0,j=coast.Length-2;i<coast.Length;j=i,i+=2)
 if((coast[i+1]>y)!=(coast[j+1]>y)&&x<(coast[j]-coast[i])*(y-coast[i+1])/(coast[j+1]-coast[i+1])+coast[i])inside=!inside;return inside;}
 static void Main(){
 var rand=new Random(293);for(int i=0;i<512;i++)for(int j=0;j<512;j++)seed[i,j]=rand.NextDouble();
 const int w=1672,h=941;
 for(int m=2;m<10;m++){
 int k=m;var data=new int[w*h];int c=sky[k];double cr=c>>16,cg=c>>8&255,cb=c&255;
 Parallel.For(0,h,y=>{for(int x=0;x<w;x++){
 double u=x/370.0+k*11,v=y/370.0,f=F(u,v),n=F(u+f*1.8,v-f),band=Math.Exp(-Math.Pow((y-522+(x-850)*.33)/330+(f-.5)*2,2));
 double mist=band*Math.Pow(n,3)*1.5+.08*f;
 double a=(x-1210)/273.0,b=(y-421)/273.0,d=Math.Sqrt(a*a+b*b),ang=Math.Atan2(b,a);
 if(k==8)mist+=.73*Math.Pow(Math.Abs(Math.Sin(10*f+2*n+v)),14)*n+Math.Pow(n,4);
 double r=4+cr*mist,g=9+cg*mist,l=23+cb*mist+14*f;
 if(k==6){double q=d+.075*Math.Sin(ang*3+d*6)+.13*(n-.5);
 double flare=Math.Exp(-Math.Pow((q-.72)*4,2))*(.6+.4*Math.Sin(ang*6+q*31+f*11))+.35*Math.Exp(-q*1.3);
 double rim=Math.Exp(-Math.Pow((q-.57)*23,2));r+=flare*164+rim*133;g+=flare*101+rim*223;l+=flare*287+rim*212;}
 if(k==4){double t=Math.Exp(-Math.Pow((b+1.13+.12*Math.Sin(u*3)+f*.21)*6,2))*(.22+.4*N(110*u,v));g+=t*178;l+=t*133;}
 if(k!=6&&k!=8){
 double sun=Math.Max(0,-a*.8-b*.6),glow=Math.Exp(-Math.Abs(d-1)*25)*(.065+sun);
 if(d<=1){double z=Math.Sqrt(1-d*d),light=Sat(-a*.74-b*.52+z*.39+.05),lon=Math.Atan2(a,z),lat=Math.Asin(-b);
 double h1=F(k*8+lon*4,lat*4),h2=F(lon*9+f,lat*16+h1),t=.2+.78*h1;
 double red=cr*t,green=cg*t,blue=cb*t;
 if(k==2){
 double xx=lon*57.3+13+7*(h2-.5),yy=lat*57.3+6+8*(f-.5);
 bool land=Africa(xx,yy)||yy>39+Math.Sin(xx*.19)*5&&xx>-10||xx>34&&yy>15&&xx<55&&yy>xx-30||xx<-40&&yy<10&&xx< -39+yy*.5;
 double sand=land?Sat((yy-6)*.1)*Sat((36-yy)*.14):0;
 red=land?64+120*sand:10;green=land?88+66*sand:64;blue=land?48+38*sand:153;
 double cloud=Sat((h2+.42*h1-.895)*6);red=Mix(red,255,cloud);green=Mix(green,254,cloud);blue=Mix(blue,255,cloud);
 if(land&&h2>.56&&N(300*u,220*v)>.91){r+=143;g+=78;l+=9;}else{r=4;g=11;l=27;}
 }else{r=9;g=9;l=23;
 if(k==5){red=9+186*Sat((h1-.54)*15);green=178-50*h1;blue=193-127*Sat((h1-.55)*16);}
 if(k==3||k==9){double stripe=.5+.5*Math.Cos(56*lat+14*h1+2*lon);red+=stripe*54;green+=stripe*59;blue+=stripe*38;}
 double ice=Sat((h2-.63)*5+Math.Abs(b*b*b)*.75);red=Mix(red,255,ice);green=Mix(green,246,ice);blue=Mix(blue,218,ice);}
 double shade=light*(.68+.75*h2);r+=red*shade;g+=green*shade;l+=blue*shade;}
 r+=glow*(.7*cr+65);g+=glow*(.7*cg+66);l+=glow*(.7*cb+73);
 if(k==9){double line=Math.Sqrt(a*a+Math.Pow((b+a*.29)*4.6,2));if(line>1.2&&line<1.85&&(d>1||b+a*.29>0)){
 double v1=.41+.27*Math.Cos(line*145)+.24*Math.Sin(line*38);r+=v1*220;g+=v1*164;l+=v1*138;}}
 }
 data[x+w*y]=R(r,g,l);}});
 for(int i=0;i<6400;i++){int x=rand.Next(w),y=rand.Next(h);if(k!=6&&k!=8&&(x-1210)*(x-1210)+(y-421)*(y-421)<76400)continue;
 int p=x+w*y,q=data[p],z=(int)(Math.Pow(rand.NextDouble(),5)*185+22);data[p]=R((q>>16&255)+z,(q>>8&255)+z,(q&255)+z);}
 Save(data,"System29-"+k+".png");}
 for(int i=0;i<=10;i++)Sound(i);
 }
 static void Sound(int i){int rate=24000,count=i==10?45600:31200;double phase=0;var random=new Random(29);double noise=0;
 using(var w=new System.IO.BinaryWriter(System.IO.File.Create("Nav29-"+i+".wav"))){
 w.Write(0x46464952);w.Write(36+count*2);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(count*2);
 for(int j=0;j<count;j++){double t=(double)j/rate,x=(double)j/count,s=0;
 if(i==10){phase+=Math.PI*2*(64+360*x*x*x)/rate;noise=.89*noise+.11*(random.NextDouble()*2-1);
 s=Math.Sin(Math.PI*x)*(.7*Math.Sin(phase)+.28*Math.Sin(phase*2.01)+1.5*noise);}
 else{double root=new[]{294,330,392,247,440,349,262,370,220,415}[i];for(int n=0;n<3;n++){
 double a=t-n*.155;if(a>=0)s+=Math.Sin(6.283185*root*(n==0?1:n==1?1.5:2)*a)*Math.Min(1,a*50)*Math.Exp(-4.4*a);}}
 w.Write((short)(4900*s*Math.Min(1,(1-x)*12)));}}}
 static void Save(int[] a,string file){using(var b=new Bitmap(1672,941)){var d=b.LockBits(new Rectangle(0,0,1672,941),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);Marshal.Copy(a,0,d.Scan0,a.Length);b.UnlockBits(d);b.Save(file,ImageFormat.Png);}}
}


