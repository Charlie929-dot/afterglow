using System;
using System.IO;
using System.Media;
using System.Text;

static class Ocean {
    // Two low-pass filters follow independent swells in a seamless PCM loop.
    public static SoundPlayer Create(){
        const int rate=22050, count=rate*24;
        var stream=new MemoryStream(44+count*2);
        var writer=new BinaryWriter(stream);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*2);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);
        writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);
        writer.Write((short)2);writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(count*2);
        var random=new Random(82);
        double low=0,high=0;
        for(int i=0;i<count;i++){
            double t=2*Math.PI*i/count;
            double a=.5+.5*Math.Sin(3*t),b=.5+.5*Math.Cos(2*t);
            low+=(random.NextDouble()*2-1-low)*(.045+.11*a);
            high+=(random.NextDouble()*2-1-high)*(.04+.18*b);
            double fade=Math.Min(1.0,Math.Min(i,count-1-i)/2205.0);
            writer.Write((short)(fade*(low*(3400+3800*a)+high*(1600+2600*b))));
        }
        stream.Position=0;
        return new SoundPlayer(stream);
    }
}
