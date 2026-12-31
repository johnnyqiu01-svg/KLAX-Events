using System;
using System.IO;
using System.Text;

namespace KLAX {
 internal struct Notice {
    public int Kind,Stage,Seconds,Delay,Count,Strip,Variant;
    public bool Warn;
    public int Target,Points,Departures;
 }
 internal struct Track {
    public float X,Y,Angle,Radius;
    public int Id,State;
    public string Call;
 }
 // All simulation decisions stay on the host. Frames are self-contained and
 // carry numbers, never translated UI strings, game objects or remote code.
 internal sealed class Frame {
    public long Shift;
    public int Seq,Closed,Wind;
    public bool Paused;
    public float X,Y,HalfWidth,HalfHeight;
    public Notice Alert;
    public Track[] Marks=new Track[0],Planes=new Track[0];
 }
 internal sealed class Request {
    public long Shift;
    public int Seq,Id,Order,Value;
 }
 internal static class Wire {
    const int Magic=0x07414C4B;
    internal const int Max=4096;
    internal static byte[] Hello=BitConverter.GetBytes(Magic);
    internal static bool Greeting(byte[] b){return b.Length==4 && BitConverter.ToInt32(b,0)==Magic;}
    static int Check(int a,int min,int max){if(a<min||a>max)throw new InvalidDataException();return a;}
    static float Number(BinaryReader r,float low=-128,float high=128){
        var f=r.ReadSingle();if(!(f>=low&&f<=high))throw new InvalidDataException();return f;
    }
    static void Header(BinaryWriter w,byte type,long shift,int seq){w.Write(Magic);w.Write(type);w.Write(shift);w.Write(seq);}
    static BinaryReader Open(byte[] b,int type){
        if(b.Length<17||b.Length>Max||BitConverter.ToInt32(b,0)!=Magic||b[4]!=type)return null;
        var r=new BinaryReader(new MemoryStream(b,false));r.BaseStream.Position=5;return r;
    }
    internal static byte[] Encode(Request q){
        using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
            Header(w,2,q.Shift,q.Seq);w.Write(q.Id);w.Write(q.Order);w.Write(q.Value);return s.ToArray();
        }
    }
    internal static Request Command(byte[] b){
        if(b.Length!=29)return null;
        using(var r=Open(b,2)){
            if(r==null)return null;
            var q=new Request{Shift=r.ReadInt64(),Seq=r.ReadInt32(),Id=r.ReadInt32(),Order=r.ReadInt32(),Value=r.ReadInt32()};
            return (q.Order==0||q.Order==1)&&q.Value>=0&&q.Value<(q.Order==0?360:4)?q:null;
        }
    }
    internal static bool Fresh(Request q,long shift,int seq,int last){
        return q!=null && q.Shift==shift && q.Seq>last && q.Seq<=seq && q.Seq>seq-20;
    }
    internal static byte[] Encode(Frame f){
        using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
            Header(w,1,f.Shift,f.Seq);
            w.Write(f.Paused);w.Write((byte)f.Closed);w.Write((ushort)f.Wind);
            w.Write(f.X);w.Write(f.Y);w.Write(f.HalfWidth);w.Write(f.HalfHeight);
            var n=f.Alert;
            w.Write((sbyte)n.Kind);w.Write((byte)n.Stage);w.Write((byte)n.Seconds);w.Write((byte)n.Delay);
            w.Write((byte)n.Count);w.Write((byte)n.Strip);w.Write(n.Warn);w.Write(n.Target);w.Write(n.Points);w.Write((byte)n.Departures);
            w.Write((byte)n.Variant);
            w.Write((byte)f.Marks.Length);
            foreach(var p in f.Marks){w.Write(p.X);w.Write(p.Y);w.Write(p.Angle);w.Write(p.Radius);}
            w.Write((byte)f.Planes.Length);
            foreach(var p in f.Planes){
                w.Write(p.Id);w.Write(p.X);w.Write(p.Y);w.Write(p.Angle);w.Write((byte)p.State);
                byte[] bytes=Encoding.ASCII.GetBytes(p.Call??"");
                int len=Math.Min(12,bytes.Length);w.Write((byte)len);w.Write(bytes,0,len);
            }
            return s.ToArray();
        }
    }
    internal static Frame Decode(byte[] b){
        try{using(var r=Open(b,1)){
            if(r==null)return null;
            var f=new Frame{Shift=r.ReadInt64(),Seq=r.ReadInt32(),Paused=r.ReadBoolean(),Closed=r.ReadByte(),Wind=Check(r.ReadUInt16(),0,360),
                X=Number(r),Y=Number(r),HalfWidth=Number(r,1,60),HalfHeight=Number(r,1,20)};
            if(f.Shift<=0||f.Seq<=0)return null;
            var n=new Notice{Kind=Check(r.ReadSByte(),-2,Dispatch.Names.Length-1),Stage=Check(r.ReadByte(),0,4),Seconds=r.ReadByte(),
               Delay=r.ReadByte(),Count=Check(r.ReadByte(),0,64),Strip=Check(r.ReadByte(),0,3),Warn=r.ReadBoolean(),Target=r.ReadInt32(),Points=Check(r.ReadInt32(),0,1000000),Departures=r.ReadByte()};
            n.Variant=Check(r.ReadByte(),0,7);
            f.Alert=n;
            int expected=n.Kind==2&&n.Stage>0?3:n.Kind==3 || n.Kind==10 || n.Kind==12 || n.Kind==14 ? 1:0;
            if(r.ReadByte()!=expected)return null;
            f.Marks=new Track[expected];
            for(int i=0;i<expected;i++)f.Marks[i]=new Track{X=Number(r),Y=Number(r),Angle=Number(r,-720,720),Radius=Number(r,0,4)};
            f.Planes=new Track[Check(r.ReadByte(),0,64)];
            for(int i=0;i<f.Planes.Length;i++){
                Track p=new Track{Id=r.ReadInt32(),X=Number(r),Y=Number(r),Angle=Number(r,-720,720),State=Check(r.ReadByte(),0,3)};
                int len=Check(r.ReadByte(),0,12);
                var chars=r.ReadBytes(len);if(chars.Length!=len)return null;
                for(int j=0;j<len;j++)if(chars[j]<32||chars[j]>126)chars[j]=63;
                p.Call=Encoding.ASCII.GetString(chars);f.Planes[i]=p;
            }
            return r.BaseStream.Position==b.Length?f:null;
        }}catch(IOException){return null;}catch(InvalidDataException){return null;}
    }
 }
}
