using System.Buffers;
using ShiftInspection;

namespace LastShift.Server;

// One encoded update shared by all compact peers. The room lock serializes
// calls. Force a keyframe on every membership/round transition.
internal sealed class SnapshotWriter {
    byte[]? previous;
    int serial;
    double keyTime;

    internal void Reset() => previous=null;
    internal byte[] Encode(byte[] json,double now) {
        serial=(serial+1)&65535;
        var old=previous;
        previous=json;
        if(old!=null && now-keyTime<5) {
            byte[]? patch=Patch(old,json);
            if(patch!=null) return patch;
        }
        keyTime=now;
        byte[] full=StationFrames.Packet(StationFrames.Full,json.Length+2);
        StationFrames.Put(full,4,serial);
        json.CopyTo(full,6);
        return full;
    }

    // Greedily resync after a changing number/boolean. Bound work for
    // unrelated messages, changed player order and very long strings.
    byte[]? Patch(byte[] old,byte[] next) {
        byte[] scratch=ArrayPool<byte>.Shared.Rent(next.Length+260);
        try {
            int x=0,y=0,p=0;
            while(x<old.Length || y<next.Length) {
                int start=x;
                while(x<old.Length && y<next.Length && old[x]==next[y]) { x++; y++; }
                int skip=0,add=0;
                if(x!=old.Length || y!=next.Length) {
                    bool found=false;
                    for(int cost=1;cost<=18 && !found;cost++) {
                        for(int i=0;i<=cost;i++) {
                            int j=cost-i;
                            if(x+i+5>old.Length || y+j+5>next.Length ||
                                !old.AsSpan(x+i,5).SequenceEqual(next.AsSpan(y+j,5))) continue;
                            skip=i; add=j; found=true;
                            break;
                        }
                    }
                    if(!found) {
                        skip=old.Length-x; add=next.Length-y;
                        if(skip>255 || add>255) return null;
                    }
                }
                if(p+4+add>=next.Length) return null;
                StationFrames.Put(scratch,p,x-start);
                scratch[p+2]=(byte)skip; scratch[p+3]=(byte)add;
                next.AsSpan(y,add).CopyTo(scratch.AsSpan(p+4));
                p+=4+add; x+=skip; y+=add;
            }
            byte[] result=StationFrames.Packet(StationFrames.Patch,p+2);
            StationFrames.Put(result,4,serial);
            scratch.AsSpan(0,p).CopyTo(result.AsSpan(6));
            return result;
        } finally { ArrayPool<byte>.Shared.Return(scratch); }
    }
}
