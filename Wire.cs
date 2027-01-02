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
    public int Id,State,Alt,Goal,Speed,SpeedGoal,MaxSpeed;
    public byte R,G,B,Shape;
    public byte Tcas,Native,Reward;public bool Crossing;
    public int Maneuver;
    public byte Warning,Blink,Flags,ProtectedStrip;
    public bool HasExit;
    public float ExitX,ExitY;
    public bool Selectable {get{return State>=1 && State<=5;}}
    public string Call;
    public short[] FinalPath;
 }
 // All simulation decisions stay on the host. Frames are self-contained and
 // carry numbers, never translated UI strings, game objects or remote code.
 internal sealed class Frame {
    public long Shift;
    public int Slots,WindMode,Occupied,Events,Landings,Departures,Misses,Alerts;
    public bool WindOn;
    public int Rejections,Refusals;public byte Phase;
    public byte[] Weather=new byte[0];
    public int Held,Final,Advice,PairFocus,EndCode,EndKind;
    public float Seconds,PairProgress;
    public bool Selecting,Reporting;
    public int Delivered,WX,Engine,Inbound=100,Outbound=100,GapMin,GapMax;
    public int Seq,Closed,Wind,Day,Pairs,Low;
    public float Hand;
    public bool Paused,BothEnds;
    public float X,Y,HalfWidth,HalfHeight;
    public Notice Alert;
    public Track[] Fixes=new Track[0];
    public Track[] Marks=new Track[0],Planes=new Track[0];
 }
 internal sealed class Request {
    public long Shift;
    public int Seq,Id,Order,Value,Maneuver;
 }
 internal static class Wire {
    const int Magic=0x13414C4B;
    internal const int Max=12288;
    internal static byte[] Hello=BitConverter.GetBytes(Magic);
    internal static bool Greeting(byte[] b){return b.Length==4 && BitConverter.ToInt32(b,0)==Magic;}
    static int Check(int a,int min,int max){if(a<min||a>max)throw new InvalidDataException();return a;}
    static float Number(BinaryReader r,float low=-128,float high=128){
        var f=r.ReadSingle();if(!(f>=low&&f<=high))throw new InvalidDataException();return f;
    }
    internal static void Header(BinaryWriter w,byte type,long shift,int seq){w.Write(Magic);w.Write(type);w.Write(shift);w.Write(seq);}
    internal static BinaryReader Open(byte[] b,int type){
        if(b.Length<17||b.Length>Max||BitConverter.ToInt32(b,0)!=Magic||b[4]!=type)return null;
        var r=new BinaryReader(new MemoryStream(b,false));r.BaseStream.Position=5;return r;
    }
    internal static byte[] Encode(Request q){
        using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
            Header(w,2,q.Shift,q.Seq);w.Write(q.Id);w.Write(q.Order);w.Write(q.Value);w.Write(q.Maneuver);return s.ToArray();
        }
    }
    internal static Request Command(byte[] b){
        if(b.Length!=33)return null;
        using(var r=Open(b,2)){
            if(r==null)return null;
            var q=new Request{Shift=r.ReadInt64(),Seq=r.ReadInt32(),Id=r.ReadInt32(),Order=r.ReadInt32(),Value=r.ReadInt32(),Maneuver=r.ReadInt32()};
            if((q.Order==10||q.Order==11)?q.Maneuver<=0:q.Maneuver!=0)return null;
            if(q.Id==0 || q.Seq<=0 || q.Shift<=0)return null;
            switch(q.Order){
                case 0:case 8:return q.Value>=0&&q.Value<360?q:null;
                case 1:return q.Value>=0&&q.Value<4?q:null;
                case 10:case 11:case 2:case 3:return q.Value>=1&&q.Value<=3?q:null;
                case 4:return q.Value==0?q:null;
                case 5:case 7:return q.Value>=0&&q.Value<8?q:null;
                case 6:case 9:return q.Value!=0?q:null;
                default:return null;
            }
        }
    }
    // Successful route orders carry the displayed host geometry in the
    // same reliable acknowledgement. A late hover response cannot replace it.
    internal static byte[] Receipt(Request q,int result,float[] route=null,float rate=1){
        using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
            Header(w,3,q.Shift,q.Seq);w.Write((byte)result);
            if(result==0&&route!=null){
                if(route.Length<4||route.Length>96||route.Length%2!=0)throw new InvalidDataException();
                w.Write((byte)(route.Length/2));w.Write(rate);
                foreach(var v in route)w.Write(v);
            }
            return s.ToArray();
        }
    }
    internal static int ReadReceipt(byte[] b,long shift,int seq,out float[] route,out float rate){
        route=null;rate=1;
        if(b.Length!=18&&(b.Length<39||b.Length>407||(b.Length-23)%8!=0))return -1;
        try{using(var r=Open(b,3)){
            if(r==null||r.ReadInt64()!=shift||r.ReadInt32()!=seq)return -1;
            int result=r.ReadByte();
            if(b.Length==18)return result<16?result:-1;
            if(result!=0||r.ReadByte()!=(b.Length-23)/8)return -1;
            rate=Number(r,.01f,32);
            var data=new float[(b.Length-23)/4];
            for(int i=0;i<data.Length;i++)data[i]=Number(r);
            route=data;return result;
        }}catch(InvalidDataException){return -1;}
    }
    // Preview traffic has its own sequence and never acknowledges or
    // consumes an instruction. A reply contains at most 48 world positions.
    internal static byte[] Preview(long shift,int seq,int id,float[] xy){
        using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
            Header(w,(byte)(xy==null?4:5),shift,seq);w.Write(id);
            if(xy!=null){
                if(xy.Length<4||xy.Length>96||xy.Length%2!=0)throw new InvalidDataException();
                foreach(var f in xy)w.Write(f);
            }
            return s.ToArray();
        }
    }
    internal static int PreviewID(byte[] b,long shift,int seq,int last,bool reply,out int stamp,out float[] xy){
        stamp=0;xy=null;
        if(reply?(b.Length<37||b.Length>405||(b.Length-21)%8!=0):b.Length!=21)return 0;
        try{using(var r=Open(b,reply?5:4)){
            if(r==null||r.ReadInt64()!=shift)return 0;
            int n=r.ReadInt32(),id=r.ReadInt32();
            if(id==0||n<=last||n<=0||n>seq||n<=seq-20)return 0;
            if(reply){
                var data=new float[(b.Length-21)/4];
                for(int i=0;i<data.Length;i++)data[i]=Number(r);
                xy=data;
            }
            stamp=n;return id;
        }}catch(InvalidDataException){return 0;}
    }
    internal static bool Fresh(Request q,long shift,int seq,int last){
        return q!=null && q.Shift==shift && q.Seq>last && q.Seq<=seq && q.Seq>seq-10;
    }
    [ThreadStatic] static byte[] frameBuffer,callBytes;
    internal static byte[] Encode(Frame f){
        if(frameBuffer==null){frameBuffer=new byte[Max];callBytes=new byte[20];}
        using(var s=new MemoryStream(frameBuffer))using(var w=new BinaryWriter(s)){
            s.SetLength(0);
            Header(w,1,f.Shift,f.Seq);
            w.Write((byte)f.Slots);w.Write((byte)f.WindMode);w.Write(f.WindOn);w.Write((byte)f.Occupied);
            w.Write(f.Events);w.Write(f.Landings);w.Write(f.Departures);w.Write(f.Misses);w.Write(f.Alerts);w.Write((byte)f.Held);w.Write((byte)f.Final);
            w.Write((byte)f.Advice);w.Write(f.Selecting);w.Write((byte)f.PairFocus);w.Write(f.PairProgress);
            if(f.Weather.Length>720||f.Weather.Length%5!=0)throw new InvalidDataException();
            w.Write(f.Delivered);w.Write(f.Engine);w.Write((sbyte)f.WX);
            w.Write((byte)f.Inbound);w.Write((byte)f.Outbound);w.Write(f.GapMin);w.Write(f.GapMax);
            w.Write((byte)(f.Weather.Length/5));w.Write(f.Weather);
            w.Write(f.Phase);w.Write((ushort)Math.Min(65535,f.Rejections));w.Write((ushort)Math.Min(65535,f.Refusals));
            w.Write(f.Reporting);w.Write(f.Seconds);w.Write((byte)f.EndCode);w.Write((byte)f.EndKind);
            w.Write(f.Paused);w.Write(f.BothEnds);w.Write((byte)f.Closed);w.Write((ushort)f.Wind);w.Write((ushort)f.Day);w.Write(f.Hand);w.Write((byte)f.Pairs);w.Write((byte)f.Low);
            w.Write(f.X);w.Write(f.Y);w.Write(f.HalfWidth);w.Write(f.HalfHeight);
            var n=f.Alert;
            w.Write((sbyte)n.Kind);w.Write((byte)n.Stage);w.Write((byte)n.Seconds);w.Write((byte)n.Delay);
            w.Write((byte)n.Count);w.Write((byte)n.Strip);w.Write(n.Warn);w.Write(n.Target);w.Write(n.Points);w.Write((byte)n.Departures);
            w.Write((byte)n.Variant);
            w.Write((byte)f.Marks.Length);
            foreach(var p in f.Marks){w.Write(p.X);w.Write(p.Y);w.Write(p.Angle);w.Write(p.Radius);}
            // Fixed upper bounds on track and symbol counts. Rich fix metadata travels separately.
            if(f.Fixes.Length>96||f.Planes.Length>64)throw new InvalidDataException();
            w.Write((byte)f.Fixes.Length);
            foreach(var p in f.Fixes){
                w.Write(p.Id);w.Write(p.X);w.Write(p.Y);w.Write(p.R);w.Write(p.G);w.Write(p.B);w.Write(p.Shape);
            }
            w.Write((byte)f.Planes.Length);
            foreach(var p in f.Planes){
                w.Write(p.Id);w.Write(p.X);w.Write(p.Y);w.Write(p.Angle);w.Write((byte)p.State);w.Write(p.Warning);w.Write(p.Blink);w.Write(p.Flags);w.Write(p.ProtectedStrip);w.Write(p.Native);w.Write(p.Reward);
                if(p.State==2||p.ProtectedStrip!=0&&p.State==0){
                    int count=p.FinalPath==null?0:p.FinalPath.Length;
                    if(count>24||count%2!=0)throw new InvalidDataException();
                    w.Write((byte)count);
                    for(int j=0;j<count;j++)w.Write(p.FinalPath[j]);
                }
                w.Write(p.R);w.Write(p.G);w.Write(p.B);w.Write(p.Shape);
                w.Write((byte)(p.Tcas|(p.Crossing?4:0)));if(p.Tcas==1||p.Tcas==2)w.Write(p.Maneuver);w.Write((byte)p.Alt);w.Write((byte)p.Goal);w.Write((byte)p.Speed);w.Write((byte)p.SpeedGoal);
                w.Write((byte)p.MaxSpeed);w.Write(p.HasExit);
                if(p.HasExit){w.Write(p.ExitX);w.Write(p.ExitY);}
                string call=p.Call??"";
                int len=Encoding.ASCII.GetBytes(call,0,Math.Min(20,call.Length),callBytes,0);
                w.Write((byte)len);w.Write(callBytes,0,len);
            }
            return s.ToArray();
        }
    }
    internal static Frame Decode(byte[] b){
        try{using(var r=Open(b,1)){
            if(r==null)return null;
            var f=new Frame{Shift=r.ReadInt64(),Seq=r.ReadInt32(),Slots=Check(r.ReadByte(),0,64),WindMode=Check(r.ReadByte(),0,2),WindOn=r.ReadBoolean(),Occupied=r.ReadByte(),
                Events=r.ReadInt32(),Landings=r.ReadInt32(),Departures=r.ReadInt32(),Misses=r.ReadInt32(),Alerts=r.ReadInt32(),Held=Check(r.ReadByte(),0,15),Final=Check(r.ReadByte(),0,15),
                Advice=Check(r.ReadByte(),0,15),Selecting=r.ReadBoolean(),PairFocus=Check(r.ReadByte(),0,4),PairProgress=Number(r,0,1),
                Delivered=Check(r.ReadInt32(),0,10000000),Engine=r.ReadInt32(),WX=Check(r.ReadSByte(),-2,24),
                Inbound=Check(r.ReadByte(),50,150),Outbound=Check(r.ReadByte(),50,150),GapMin=Check(r.ReadInt32(),0,86400),GapMax=Check(r.ReadInt32(),0,86400),
                Weather=r.ReadBytes(Check(r.ReadByte(),0,144)*5),Phase=r.ReadByte(),Rejections=r.ReadUInt16(),Refusals=r.ReadUInt16(),Reporting=r.ReadBoolean(),Seconds=Number(r,0,10000000),EndCode=Check(r.ReadByte(),0,4),EndKind=Check(r.ReadByte(),0,Dispatch.Names.Length-1),Paused=r.ReadBoolean(),BothEnds=r.ReadBoolean(),Closed=r.ReadByte(),Wind=Check(r.ReadUInt16(),0,360),Day=r.ReadUInt16(),Hand=Number(r,0,360),Pairs=Check(r.ReadByte(),0,3),Low=Check(r.ReadByte(),0,64),
                X=Number(r),Y=Number(r),HalfWidth=Number(r,1,60),HalfHeight=Number(r,1,20)};
            if(f.Shift<=0||f.Seq<=0||f.Weather.Length%5!=0)return null;
            for(int j=4;j<f.Weather.Length;j+=5)if(f.Weather[j]>29)return null;
            var n=new Notice{Kind=Check(r.ReadSByte(),-2,Dispatch.Names.Length-1),Stage=Check(r.ReadByte(),0,4),Seconds=r.ReadByte(),
               Delay=r.ReadByte(),Count=Check(r.ReadByte(),0,64),Strip=Check(r.ReadByte(),0,3),Warn=r.ReadBoolean(),Target=r.ReadInt32(),Points=Check(r.ReadInt32(),0,1000000),Departures=r.ReadByte()};
            n.Variant=Check(r.ReadByte(),0,7);
            f.Alert=n;
            int expected=(n.Kind==2||n.Kind==18&&n.Stage>0)?3:n.Kind==3 || n.Kind==10 || n.Kind==12 || n.Kind==14 || n.Kind==17 || n.Kind==20 || n.Kind==21 || n.Kind==26 ? 1:0;
            if(r.ReadByte()!=expected)return null;
            f.Marks=new Track[expected];
            for(int i=0;i<expected;i++)f.Marks[i]=new Track{X=Number(r),Y=Number(r),Angle=Number(r,-720,720),Radius=Number(r,0,4)};
            f.Fixes=new Track[Check(r.ReadByte(),0,96)];
            for(int i=0;i<f.Fixes.Length;i++){
                var w=new Track{Id=r.ReadInt32(),X=Number(r),Y=Number(r),R=r.ReadByte(),G=r.ReadByte(),B=r.ReadByte(),Shape=r.ReadByte()};
                if(w.Id==0||w.Shape>3)return null;
                f.Fixes[i]=w;
            }
            f.Planes=new Track[Check(r.ReadByte(),0,64)];
            for(int i=0;i<f.Planes.Length;i++){
                Track p=new Track{Id=r.ReadInt32(),X=Number(r),Y=Number(r),Angle=Number(r,-720,720),State=Check(r.ReadByte(),0,7),Warning=r.ReadByte(),Blink=r.ReadByte(),Flags=r.ReadByte(),ProtectedStrip=(byte)Check(r.ReadByte(),0,4),Native=(byte)Check(r.ReadByte(),0,6),Reward=r.ReadByte()};
                if(p.ProtectedStrip!=0&&((f.Pairs&(1<<((p.ProtectedStrip-1)/2)))==0||(p.State!=2&&p.State!=6&&p.State!=0)))return null;
                if(p.State==2||p.ProtectedStrip!=0&&p.State==0){
                    int count=Check(r.ReadByte(),0,24);
                    if(count%2!=0)return null;
                    if(count!=0){
                        p.FinalPath=new short[count];
                        for(int j=0;j<count;j++)p.FinalPath[j]=(short)Check(r.ReadInt16(),-12800,12800);
                    }
                }
                p.R=r.ReadByte();p.G=r.ReadByte();p.B=r.ReadByte();p.Shape=r.ReadByte();
                if(p.Id==0||p.Shape>3)return null;
                int status=Check(r.ReadByte(),0,7);p.Tcas=(byte)(status&3);p.Crossing=(status&4)!=0;if(p.Tcas==1||p.Tcas==2)p.Maneuver=Check(r.ReadInt32(),1,int.MaxValue);p.Alt=Check(r.ReadByte(),0,3);p.Goal=Check(r.ReadByte(),0,3);
                p.Speed=Check(r.ReadByte(),0,3);p.SpeedGoal=Check(r.ReadByte(),0,3);
                p.MaxSpeed=Check(r.ReadByte(),0,3);p.HasExit=Check(r.ReadByte(),0,1)==1;
                if(p.HasExit){if(p.State!=3)return null;p.ExitX=Number(r);p.ExitY=Number(r);}
                int len=Check(r.ReadByte(),0,20);
                var chars=r.ReadBytes(len);if(chars.Length!=len)return null;
                for(int j=0;j<len;j++)if(chars[j]<32||chars[j]>126)chars[j]=63;
                p.Call=Encoding.ASCII.GetString(chars);f.Planes[i]=p;
            }
            return f.Low<=f.Planes.Length&&r.BaseStream.Position==b.Length?f:null;
        }}catch(IOException){return null;}catch(InvalidDataException){return null;}
    }
 }
}
