using System;
using System.IO;
class Cues30{
 static void Main(){for(int i=0;i<3;i++){int rate=24000,count=i==1?69000:19400;
 using(var w=new BinaryWriter(File.Create("Away30-"+i+".wav"))){
 w.Write(0x46464952);w.Write(36+count*2);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(count*2);
 for(int j=0;j<count;j++){double t=(double)j/rate,x=(double)j/count,s=0;
 if(i==1){for(int k=0;k<9;k++)s+=.19*Math.Sin(6.283*(t*(238+68*k)+t*t*(42+k*3)))*Math.Cos(6*t+k);s+=.32*Math.Sin(6.283*t*(80+25*t));}
 else if(i==0)s=Math.Sin(6.283*t*(455+600*t))*.68*Math.Cos(21*t);
 else for(int k=0;k<3;k++){double z=t-.12*k;if(z>=0)s+=Math.Sin(6.283*z*(k==0?392:k==1?494:659))*.6*Math.Exp(-5*z);}
 w.Write((short)(5100*s*Math.Sin(Math.PI*x)));}}}}
}
