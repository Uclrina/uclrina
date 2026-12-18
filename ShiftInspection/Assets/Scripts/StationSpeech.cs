using UnityEngine;

namespace ShiftInspection {
// Local detection and push-to-talk share one device. Detection alone never sends audio.
internal sealed class StationSpeech {
    internal bool Enabled { get; private set; }
    internal bool Failed { get; private set; }
    AudioClip stream;
    float[] samples;
    readonly float[] mono=new float[CrewAudio.Samples];
    StationSession sending;
    bool held;
    internal bool Transmitting => sending!=null;
    internal bool NoAudience { get; private set; }
    int cursor,consecutive,lastLevel;
    double opened,nextSend;

    internal void Enable(bool value) {
        Stop();
        Enabled=value;
        Failed=false;
    }

    internal void Stop() {
        if(stream==null && sending==null && !held && !NoAudience && samples==null) return;
        EndTalk();
        held=NoAudience=false;
        if(stream) {
            Microphone.End(null);
            Object.Destroy(stream);
        }
        stream=null;
        samples=null;
        cursor=consecutive=lastLevel=0;
        nextSend=0;
    }

    void EndTalk() {
        sending?.EndUtterance();
        sending=null;
        System.Array.Clear(mono,0,mono.Length);
    }

    void Fail() {
        Enable(false);
        Failed=true;
    }

    internal int Poll(double now,bool active,bool field,StationSession session) {
        if(!active) { Stop(); return 0; }
        if(session.VoiceMode!=2 || !Input.GetKey(KeyCode.B)) held=false;
        if(session.VoiceMode==2 && Input.GetKeyDown(KeyCode.B)) {
            held=true;
            Failed=false;
        }
        NoAudience=held && !session.HasAudience;
        bool talk=held && !NoAudience;
        if(!talk && sending!=null) EndTalk();
        if(!talk && (!Enabled || !field)) {
            if(stream) { bool waiting=NoAudience; Stop(); NoAudience=held=waiting; }
            return 0;
        }
        try {
            if(!stream) {
                if(Microphone.devices.Length==0 || Microphone.IsRecording(null)) { Fail(); return 0; }
                stream=Microphone.Start(null,true,1,CrewAudio.Rate);
                if(!stream) { Fail(); return 0; }
                opened=now;
            }
            int pos=Microphone.GetPosition(null);
            if(pos<0 || (now-opened>2 && !Microphone.IsRecording(null))) { Fail(); return 0; }
            return Capture(stream,pos,now,field,talk?session:null);
        } catch(System.Exception) { Fail(); return 0; }
    }

    internal int Capture(AudioClip source,int pos,double now,bool field,StationSession talk) {
        int size=source.frequency/25;
        if(samples==null || samples.Length!=size*source.channels) samples=new float[size*source.channels];
        if(sending!=talk) {
            EndTalk();
            sending=talk;
            // Discard partial windows at both edges, including previously detected sound.
            cursor=pos;
            return 0;
        }
        int ready=(pos-cursor+source.samples)%source.samples;
        if(ready>3*size) { ready=size; cursor=(pos-size+source.samples)%source.samples; }
        int level=0;
        for(;ready>=size;ready-=size) {
            if(!source.GetData(samples,cursor)) { Fail(); return 0; }
            cursor=(cursor+size)%source.samples;
            level=Mathf.Max(level,Process(samples,source.channels,now,field,sending));
        }
        return level;
    }

    int Process(float[] data,int channels,double now,bool field,StationSession destination) {
        int frames=data.Length/channels;
        for(int i=0;i<mono.Length;i++) {
            int first=i*frames/mono.Length,end=Mathf.Max(first+1,(i+1)*frames/mono.Length);
            float sum=0;
            for(int j=first;j<end;j++) sum+=data[j*channels];
            mono[i]=sum/(end-first);
        }
        destination?.Talk(mono);
        return field?Detect(mono,CrewAudio.Rate,1,now):0;
    }

    // Reject isolated impacts and broadband hiss. This is not speech recognition.
    internal int Detect(float[] data,int rate,int channels,double now) {
        int n=data.Length/channels;
        float mean=0,energy=0;
        for(int i=0;i<n;i++) mean+=data[i*channels];
        mean/=n;
        int crossings=0;
        for(int i=0;i<n;i++) {
            float x=data[i*channels]-mean;
            energy+=x*x;
            if(i>0 && x*(data[(i-1)*channels]-mean)<0) crossings++;
        }
        float rms=Mathf.Sqrt(energy/n);
        bool voiced=false;
        if(rms>=.009f && crossings>=5 && crossings<=180) {
            for(int lag=rate/400;lag<=rate/75;lag+=2) {
                float a=0,b=0,dot=0;
                for(int j=lag;j<n;j+=2) {
                    float x=data[j*channels]-mean,y=data[(j-lag)*channels]-mean;
                    a+=x*x; b+=y*y; dot+=x*y;
                }
                if(dot>.48f*Mathf.Sqrt(a*b)) { voiced=true; break; }
            }
        }
        consecutive=voiced?consecutive+1:0;
        if(consecutive<3) return 0;
        int level=rms<.032f?1:rms<.095f?2:3;
        if(now<nextSend && level<=lastLevel) return 0;
        nextSend=now+.5;
        lastLevel=level;
        return level;
    }
}
}
