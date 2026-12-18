using UnityEngine;

namespace ShiftInspection {
public sealed partial class ArtWalkthrough {
    readonly StationTaskPanel repeater=new StationTaskPanel();
    int sentPanel,sentReading,priorLight=-1;
    double nextReading;
    bool heardLink;
    AudioSource keySpeaker;
    readonly AudioClip[] keys=new AudioClip[7];

    void ResetCalibration() {
        sentPanel=sentReading=0;
        nextReading=0;
        heardLink=false;
        priorLight=-1;
        repeater.Close();
    }
    bool Linked(int index) {
        if(index<0) return false;
        foreach(var member in session.Roster)
            if(member.link==index+1) return true;
        return false;
    }
    StationPlayer Technician(int index) {
        if(index<0 || index>=3)return null;
        foreach(var person in session.Roster) if(person.panel==index+1)return person;
        return null;
    }
    void CutLink() {
        if(viewSecurity && channel<3)
            session.Send(new StationMessage{type="link",tile=position,link=0});
    }
    void ToggleLink() {
        if(!viewSecurity || !AtConsole || Finished || Lost || Technician(channel)==null)return;
        session.Send(new StationMessage{type="link",tile=position,
            link=session.LocalPlayer.link==channel+1?0:channel+1});
    }
    void UpdateCalibration(double now) {
        int panel=task.Index+1;
        int reading=task.Reading;
        bool changed=panel!=sentPanel;
        if(changed || reading!=sentReading && now>=nextReading) {
            if(session.Send(new StationMessage{type="panel",panel=panel,reading=reading,tile=position})) {
                if(changed || panel==1) Click(4);
                sentPanel=panel;
                sentReading=reading;
                nextReading=now+.16;
            }
        }
        bool linked=panel!=0?task.Linked:viewSecurity && session.LocalPlayer.link>0;
        if(linked!=heardLink) Click(linked?5:6);
        heardLink=linked;
        int light=panel==3?reading/24-1:-1;
        if(light>=0 && light!=priorLight) Click(light);
        priorLight=light;
    }
    void Click(int index) {
        if(!keySpeaker) {
            keySpeaker=gameObject.AddComponent<AudioSource>();
            keySpeaker.playOnAwake=false;
            keySpeaker.spatialBlend=0;
            keySpeaker.priority=140;
        }
        if(!keys[index]) {
            const int rate=24000;
            float[] data=new float[index==4?1440:5280];
            float hz=index switch {0=>330,1=>415,2=>494,3=>659,4=>156,5=>554,_=>277};
            var noise=new System.Random(41+index);
            for(int n=0;n<data.Length;n++) {
                float t=n/(float)rate;
                float attack=(float)(noise.NextDouble()-.5)*Mathf.Exp(-t*285);
                data[n]=(.59f*Mathf.Sin(t*hz*6.283185f)*Mathf.Exp(-t*(index==4?85:22))+attack)*
                    Mathf.Clamp01((data.Length-n)/200f);
            }
            keys[index]=AudioClip.Create("Contact "+index,data.Length,1,rate,false);
            keys[index].SetData(data,0);
        }
        keySpeaker.PlayOneShot(keys[index],index==4?.17f:.23f);
    }

    void DrawCalibration(Rect viewport) {
        Color cyan=new Color32(83,242,246,255);
        Color gold=new Color32(251,197,91,255);
        float blink=.6f+.4f*Mathf.Cos(Time.unscaledTime*7);
        for(int i=0;i<3;i++){
            if(Technician(i)==null) continue;
            var status=Linked(i)?cyan:gold;
            if(!Linked(i))status.a=blink;
            Fill(new Rect(viewport.xMax-124+27*i,viewport.yMin+65,20,4),status);
        }
        var person=Technician(channel);
        if(person==null)return;
        bool mine=session.LocalPlayer.link==channel+1;
        repeater.Observe(channel,layout.Seed,person.reading,Linked(channel));
        const float size=.42f;
        float x=viewport.xMin+26,y=viewport.yMin+28;
        var rect=new Rect(x,y,900*size,540*size);
        Fill(new Rect(x-3,y-3,rect.width+6,rect.height+6),mine?cyan:Panel);
        var prior=GUI.matrix;
        GUI.matrix=prior*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.identity,new Vector3(size,size,1));
        repeater.DrawPanel(true);
        GUI.matrix=prior;
        // The whole inset is clickable. The operator must remain on this channel.
        var tint=mine?cyan:gold;
        if(!mine)tint.a=blink;
        Fill(new Rect(x+rect.width/2-28,rect.yMax+4,56,20),Panel);
        Fill(new Rect(x+rect.width/2-17,rect.yMax+10,8,8),tint);
        Fill(new Rect(x+rect.width/2+9,rect.yMax+10,8,8),tint);
        Fill(new Rect(x+rect.width/2-10,rect.yMax+13,mine?20:6,3),tint);
        if(GUI.Button(new Rect(x,y,rect.width,rect.height+24),GUIContent.none,GUIStyle.none)) ToggleLink();
    }
}
}
