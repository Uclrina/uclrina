using UnityEngine;

namespace ShiftInspection {
internal sealed partial class StationTaskPanel {
    // Pixel coordinates on the 900 x 540 orthographic Blender faceplate.
    static readonly Texture2D[] plates=new Texture2D[3];
    static readonly Color Bone=new Color32(238,224,183,255);
    static readonly Color Brass=new Color32(254,183,68,255);
    static readonly Color Aqua=new Color32(72,245,255,255);
    static readonly Color Off=new Color32(23,28,26,255);
    static readonly Color[] Bulbs={Brass,Aqua,new Color32(238,141,229,255),Good};
    static void Box(float x,float y,float w,float h,Color c,float r=0) {
        GUI.DrawTexture(new Rect(x-w/2,y-h/2,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,r);
    }
    // Rotate in dial space, before the GUI offset and the monitor's inset scale.
    static Matrix4x4 Around(float x,float y,float angle) {
        var point=new Vector3(x,y,0);
        return Matrix4x4.TRS(point,Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(-point);
    }
    static void Stroke(float x,float y,float length,float width,float angle,Color c) {
        var old=GUI.matrix;
        GUI.matrix=old*Around(x,y,angle);
        Box(x,y,length,width,c);
        GUI.matrix=old;
    }
    static void Lamp(float x,float y,float r,Color c,bool lit) {
        if(lit) {
            Box(x,y,3*r,3*r,new Color(c.r,c.g,c.b,.13f),2*r);
            Box(x,y,2.35f*r,2.35f*r,new Color(c.r,c.g,c.b,.26f),2*r);
        }
        Box(x,y,2*r,2*r,lit?c:Color.Lerp(Off,c,.19f),r);
        Box(x-r*.25f,y-r*.44f,r*.84f,r*.32f,new Color(1,1,1,lit?.55f:.15f),r);
    }
    static void Glyph(int i,float x,float y,float size,Color c) {
        float w=size*.175f;
        if(i==0) {
            Box(x,y,size,size,c,size);
            Box(x,y,size*.61f,size*.61f,Off,size);
        } else if(i==1) {
            Stroke(x,y,size,w,0,c);
            Stroke(x,y,size,w,90,c);
        } else if(i==2) {
            Stroke(x,y,size*.88f,size*.88f,45,c);
            Stroke(x,y,size*.45f,size*.45f,45,Off);
        } else {
            for(int j=-1;j<2;j++) Box(x+j*size*.36f,y,w,size,c,2);
        }
    }
    static void Arrow(float x,float y,Color c) {
        Stroke(x,y-6,24,6,35,c);
        Stroke(x,y+6,24,6,-35,c);
    }
    static bool Hit(float x,float y,float w,float h)=>GUI.Button(new Rect(x-w/2,y-h/2,w,h),GUIContent.none,GUIStyle.none);
    internal void DrawPanel(bool remote) {
        if(!Active) return;
        if(!plates[Index]) plates[Index]=Resources.Load<Texture2D>("StationHud/Dial"+Index);
        var prior=GUI.matrix;
        if(!remote) GUI.matrix=prior*Matrix4x4.Translate(new Vector3(190,90,0));
        GUI.DrawTexture(new Rect(0,0,900,540),plates[Index]);
        Lamp(94,55,15,Aqua,Linked);
        // The five small windows show a heartbeat, stable time or sequence progress.
        for(int i=0;i<5;i++) {
            bool on=Index==0?i<TotalLoad*5f/targetLoad:Index==1?i<stableTime*5/HoldTime:i<relayEntered;
            bool error=Index==2 && relayPhase==RelayPhase.Fault || fault>0;
            Box(386+i*32,55,23,11,error?Warning:on?Good:new Color32(62,70,61,255),3);
        }
        switch(Index){
            case 0:DrawLoad(remote);break;
            case 1:DrawPressure();break;
            case 2:DrawRelay(remote);break;
        }
        if(!remote && Hit(805,55,60,48)) Close();
        GUI.matrix=prior;
    }
    void DrawLoad(bool remote) {
        for(int i=0;i<3;i++){
            float x=184+204*i,y=351-27*load[i];
            Box(x-58,351-27*(minimum[i]+1),7,71,Good,2);
            if(Linked) Arrow(x-55,351-27*(minimum[i]+1),Aqua);
            if(i==selected) {
                Box(x-87,270,5,269,Brass,2);
                Box(x+87,270,5,269,Brass,2);
            }
            Box(x,y+6,87,19,Color.black,4);
            Box(x,y,87,19,InRange(i)?Good:Bone,4);
            Box(x,y,68,4,Off);
            for(int j=-2;j<3;j++) Box(x+8*j,y,3,13,Off);
            if(!remote) {
                if(Hit(x,145,120,51)) {selected=i;AdjustLoad(1);}
                if(Hit(x,395,120,51)) {selected=i;AdjustLoad(-1);}
                if(Hit(x,270,150,194))selected=i;
            }
        }
        bool ready=TotalLoad==targetLoad && InRange(0) && InRange(1) && InRange(2);
        for(int j=1;j<=18;j++)
            Box(750,419-15*j,56,10,j>TotalLoad?new Color32(64,63,49,255):j>targetLoad?Warning:ready?Good:Brass,2);
        Arrow(708,419-15*targetLoad,Bone);
        Box(787,419-15*targetLoad,12,4,Bone);
        Lamp(333,462,10,fault>0?Warning:Good,fault>0 || ready);
        Stroke(379,466,22,7,45,Bone);
        Stroke(398,462,37,7,-45,Bone);
        if(!remote && Hit(388,462,204,53))RestorePower();
    }
    void DrawPressure(){
        for(int j=0;j<=12;j++){
            float a=(minimumPressure+j-50)*2.4f*Mathf.Deg2Rad;
            Stroke(450+Mathf.Sin(a)*99,264-Mathf.Cos(a)*99,6,12,a*Mathf.Rad2Deg,new Color32(16,107,70,255));
        }
        var old=GUI.matrix;
        GUI.matrix=old*Around(450,264,(pressure-50)*2.4f);
        Box(450,220,7,150,new Color32(128,31,17,255),3);
        Box(450,222,2,140,Warning);
        GUI.matrix=old;
        Box(450,264,32,32,Off,16);
        Box(450,264,19,19,Brass,10);
        for(int i=0;i<13;i++)
            Box(300+25*i,453,19,15,stableTime*5>=i+1?Good:new Color32(55,68,58,255),3);
        Lamp(180,156,11,Brass,bleedHeld);
        Lamp(720,156,11,Aqua,chargeHeld);
        Lamp(450,332,9,Good,PressureInRange);
    }
    void DrawRelay(bool remote){
        int lit=remote?observedLamp:LitRelay;
        bool reply=relayPhase==RelayPhase.Responding;
        for(int j=0;j<5;j++){
            float x=290+j*80;
            if(relayPhase==RelayPhase.Fault) Lamp(x,152,15,Warning,true);
            else if(reply && (j<relayEntered || Linked && j==relayEntered)){
                int key=relaySequence[j];
                Glyph(key,x,152,26,j<relayEntered?Good:Aqua);
                if(j==relayEntered) Box(x,189,34,4,Aqua);
            } else Lamp(x,152,15,Brass,false);
        }
        for(int i=0;i<4;i++) {
            float x=177+i*182;
            Lamp(x,286,56,Bulbs[i],lit==i);
            Glyph(i,x,286,43,lit==i?Off:Bone);
            Box(x,383,85,7,reply?Good:new Color32(61,64,57,255),2);
            if(!remote && Hit(x,286,145,145)) EnterRelay(i);
        }
        Arrow(450,449,Bone);
        Lamp(406,449,8,relayPhase==RelayPhase.Fault?Warning:Good,!reply);
        if(!remote && Hit(450,449,168,65))PlayRelay();
    }
}
}
