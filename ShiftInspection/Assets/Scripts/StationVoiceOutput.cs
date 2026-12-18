using System;
using UnityEngine;

namespace ShiftInspection {
// Isolated source. Only this source's samples are written in the mixer callback.
internal sealed class StationVoiceOutput : MonoBehaviour {
    const int Block=CrewAudio.Samples;
    sealed class Line {
        readonly float[] queue=new float[6*Block];
        int read,count;
        float phase,gain;
        bool playing;

        internal void Clear() {
            read=count=0;
            gain=phase=0;
            playing=false;
            Array.Clear(queue,0,queue.Length);
        }
        internal void Push(float[] data) {
            if(count+Block>queue.Length) {
                // An old direction is worse than a gap. Keep the most recent block.
                read=(read+count-Block)%queue.Length;
                count=Block;
                phase=gain=0;
            }
            int write=(read+count)%queue.Length;
            int first=Math.Min(Block,queue.Length-write);
            Array.Copy(data,0,queue,write,first);
            if(first<Block) Array.Copy(data,first,queue,0,Block-first);
            count+=Block;
            if(count>=2*Block) playing=true;
        }
        internal void Mix(float[] data,int channels,float advance) {
            if(!playing) return;
            for(int j=0;j<data.Length;j+=channels) {
                float x=queue[read],y=queue[(read+1)%queue.Length];
                gain=Math.Min(1,gain+advance/80);
                float value=(x+phase*(y-x))*Math.Min(gain,count/80f);
                for(int c=0;c<channels;c++) data[j+c]+=value;
                phase+=advance;
                int take=(int)phase;
                phase-=take;
                read=(read+take)%queue.Length;
                count-=take;
                if(count<=0) { playing=false; count=0; phase=gain=0; break; }
            }
        }
    }
    readonly Line[] lines=new Line[StationSession.MaxPlayers+1];
    readonly CrewAudio[] codecs=new CrewAudio[StationSession.MaxPlayers+1];
    readonly float[] block=new float[Block];
    float advance;
    AudioClip silence;
    AudioSource source;
    internal static StationVoiceOutput Open() {
        var go=new GameObject("Crew receiver");
        var speaker=go.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        speaker.loop=true;
        speaker.spatialBlend=0;
        speaker.priority=96;
        var output=go.AddComponent<StationVoiceOutput>();
        output.source=speaker;
        for(int i=1;i<output.lines.Length;i++) output.lines[i]=new Line();
        output.Configure(false);
        AudioSettings.OnAudioConfigurationChanged+=output.Configure;
        return output;
    }
    void Configure(bool changed) {
        int rate=AudioSettings.outputSampleRate;
        if(rate<=0) return;
        source.Stop();
        if(silence) Destroy(silence);
        lock(lines) advance=(float)CrewAudio.Rate/rate;
        silence=AudioClip.Create("Voice clock",rate,1,rate,false);
        source.clip=silence;
        source.Play();
    }
    internal bool Receive(int badge,byte[] audio) {
        if(badge<=0 || badge>=lines.Length) return false;
        if(codecs[badge]==null) codecs[badge]=new CrewAudio();
        if(!codecs[badge].Decode(audio,block)) return false;
        lock(lines) lines[badge].Push(block);
        return true;
    }
    internal void Keep(int mask) {
        lock(lines) for(int i=1;i<lines.Length;i++) if((mask&(1<<i))==0) { lines[i].Clear(); codecs[i]?.Reset(); }
    }
    void OnAudioFilterRead(float[] data,int channels) {
        Array.Clear(data,0,data.Length);
        lock(lines) {
            if(advance<=0) return;
            for(int i=1;i<lines.Length;i++) lines[i].Mix(data,channels,advance);
        }
        // Bound the combined voice bus while leaving room for encounter cues.
        for(int i=0;i<data.Length;i++) {
            float x=data[i]*.82f;
            data[i]=x/(1+Math.Abs(x)*1.65f);
        }
    }
    internal void Close() {
        AudioSettings.OnAudioConfigurationChanged-=Configure;
        source.Stop();
        Keep(0);
        Destroy(gameObject);
    }
    void OnDestroy() {
        AudioSettings.OnAudioConfigurationChanged-=Configure;
        if(silence) Destroy(silence);
    }
}
}
