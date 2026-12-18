using System;
using System.IO;

namespace ShiftInspection {
// Wire format shared verbatim by the dedicated server and the Unity player.
// JSON control frames end in LF. FE cannot start a UTF-8 character.
internal static class StationFrames {
    internal const int Version=4, Limit=32768, MaxOpus=96;
    internal const byte Prefix=254, Full=1, Patch=2, Voice=3;
    internal static int U16(byte[] b,int at)=>b[at]|b[at+1]<<8;
    internal static void Put(byte[] b,int at,int n) { b[at]=(byte)n; b[at+1]=(byte)(n>>8); }

    internal static byte[] Packet(byte kind,int size) {
        if(size<0 || size>Limit-4) throw new InvalidDataException();
        var b=new byte[size+4];
        b[0]=Prefix; Put(b,1,size+1); b[3]=kind;
        return b;
    }

    // Voice packets use identical framing on TCP and inside LAN datagrams.
    internal static byte[] Sound(int badge,int sequence,byte[] opus,int count) {
        var b=Packet(Voice,count+3);
        b[4]=(byte)badge; Put(b,5,sequence);
        Buffer.BlockCopy(opus,0,b,7,count);
        return b;
    }

    internal static bool Newer(int next,int last) {
        int step=(next-last)&65535;
        return last<0 || (step!=0 && step<32768);
    }
}

// Never edit the last valid snapshot in place. A bad offset or stale base
// must not expose a partially reconstructed message to the simulation.
internal sealed class SnapshotReader {
    byte[] previous=new byte[StationFrames.Limit], next=new byte[StationFrames.Limit];
    int length, serial=-1;

    internal ArraySegment<byte> Read(byte[] b,int size) {
        if(size<6 || size>b.Length) throw new InvalidDataException();
        int id=StationFrames.U16(b,4), written=0;
        if(b[3]==StationFrames.Full) {
            written=size-6;
            if(written>next.Length) throw new InvalidDataException();
            Buffer.BlockCopy(b,6,next,0,written);
        } else {
            if(b[3]!=StationFrames.Patch || serial<0 || id!=((serial+1)&65535))
                throw new InvalidDataException();
            int old=0, at=6;
            while(at<size) {
                if(size-at<4) throw new InvalidDataException();
                int copy=StationFrames.U16(b,at), skip=b[at+2], add=b[at+3];
                at+=4;
                if(old+copy+skip>length || written+copy+add>next.Length || at+add>size)
                    throw new InvalidDataException();
                Buffer.BlockCopy(previous,old,next,written,copy);
                Buffer.BlockCopy(b,at,next,written+copy,add);
                old+=copy+skip;
                written+=copy+add;
                at+=add;
            }
            if(old!=length) throw new InvalidDataException();
        }
        if(written==0) throw new InvalidDataException();
        var swap=previous; previous=next; next=swap;
        length=written; serial=id;
        return new ArraySegment<byte>(previous,0,length);
    }
}
}
