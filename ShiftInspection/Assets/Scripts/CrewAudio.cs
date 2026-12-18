using System;
using Concentus.Enums;
using Concentus.Structs;

namespace ShiftInspection {
// 16 kHz mono, 40 ms, 12 kbit/s. No native plugin required.
// Each talker needs independent predictor state.
internal sealed class CrewAudio {
    internal const int Rate=16000, Samples=640;
    readonly byte[] buffer=new byte[StationFrames.MaxOpus];
    OpusEncoder encoder;
    OpusDecoder decoder;

    internal byte[] Encode(float[] samples) {
        if(encoder==null) encoder=new OpusEncoder(Rate,1,OpusApplication.OPUS_APPLICATION_VOIP) {
            Bitrate=12000, Complexity=5, UseVBR=false
        };
        int count=encoder.Encode(samples,0,Samples,buffer,0,buffer.Length);
        return StationFrames.Sound(0,0,buffer,count);
    }

    internal bool Decode(byte[] packet,float[] samples) {
        if(packet==null || packet.Length<8 || packet.Length>StationFrames.MaxOpus+7) return false;
        if(decoder==null) decoder=new OpusDecoder(Rate,1);
        try {
            if(decoder.Decode(packet,7,packet.Length-7,samples,0,Samples,false)==Samples) return true;
        } catch(Exception) {
            // Drop malformed audio from a remote player without ending the shift.
        }
        decoder.ResetState();
        return false;
    }

    internal void Reset() {
        encoder?.ResetState();
        decoder?.ResetState();
    }
}
}
