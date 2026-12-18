using UnityEngine;

namespace ShiftInspection {
internal sealed partial class StationTaskPanel {
    enum RelayPhase { Waiting, Showing, Responding, Fault }

    const int MaxLoad=6;
    const float HoldTime=2.6f, RelayBeat=.76f, RelayFlash=.47f;
    static readonly Rect BleedButton=new Rect(292,289,156,156), ChargeButton=new Rect(832,289,156,156);
    static readonly Color Good=new Color32(115,255,174,255);
    static readonly Color Warning=new Color32(255,83,53,255);
    internal bool Linked;
    float fault;
    internal int Reading=>Index switch {
        0=>load[0]+7*load[1]+49*load[2]+343*selected,
        1=>Mathf.RoundToInt(pressure)+101*Mathf.Clamp(Mathf.FloorToInt(stableTime*5),0,13),
        2=>(int)relayPhase+4*relayEntered+24*(LitRelay+1),
        _=>0
    };
    // Read-only monitor copy. Its controls never run the local task simulation.
    internal void Observe(int index,int seed,int reading,bool linked) {
        if(Index!=index || monitoredSeed!=seed) { Begin(index,seed); monitoredSeed=seed; }
        Linked=linked;
        switch(index) {
            case 0:
                for(int j=0;j<3;j++){load[j]=reading%7; reading/=7;}
                selected=reading;
                break;
            case 1:
                pressure=reading%101;stableTime=(reading/101)*.2f;
                break;
            case 2:
                relayPhase=(RelayPhase)(reading%4);
                relayEntered=reading/4%6;
                observedLamp=reading/24-1;
                break;
        }
    }
    int monitoredSeed,observedLamp;
    readonly int[] load=new int[3], minimum=new int[3], maximum=new int[3];
    readonly int[] relaySequence=new int[5];
    int selected, targetLoad, minimumPressure, relayEntered, lastRelay;
    float pressure, stableTime, relayClock, relayAck;
    bool chargeHeld,bleedHeld;
    RelayPhase relayPhase;



    internal int Index { get; private set; }=-1;
    internal bool Active => Index>=0;
    internal bool Completed { get; private set; }
    internal string PracticeHint {
        get {
            if(Completed)return "这台设备已经检修完成。";
            if(Index==0) {
                if(!InRange(0) || !InRange(1) || !InRange(2))
                    return fault>0?"还有滑块没进绿区。":"让三只滑块都变绿。";
                return TotalLoad==targetLoad?"总量已对齐，按回车确认。":
                    TotalLoad<targetLoad?"三路已绿，总量还偏低。":"三路已绿，总量还偏高。";
            }
            if(Index==1)return PressureInRange?"稳住，等下面的灯条亮满。":
                pressure<minimumPressure?"压力偏低，按 D 加压。":"松开 D，或点按 A 泄压。";
            return relayPhase switch {
                RelayPhase.Showing=>"先听，等按键下方亮绿灯。",
                RelayPhase.Responding=>"按原顺序输入五个灯形。",
                RelayPhase.Fault=>"顺序有误，按空格重播。",
                _=>"按空格开始播放。"
            };
        }
    }
    Color Accent => Station3D.LandmarkColors[Index];

    internal static int PumpMinimum(int seed)=>new System.Random(unchecked(seed*397+1)).Next(48,59);

    internal void Begin(int index,int seed) {
        Index=index;
        Linked=false;
        Completed=false;
        fault=0;
        var random=new System.Random(unchecked(seed*397+index));
        switch(index) {
            case 0:
                selected=targetLoad=0;
                for(int i=0;i<load.Length;i++) {
                    int target=random.Next(2,6);
                    minimum[i]=target-1;
                    maximum[i]=target+1;
                    load[i]=0;
                    targetLoad+=target;
                }
                break;
            case 1:
                pressure=26f;
                stableTime=0f;
                chargeHeld=bleedHeld=false;
                minimumPressure=PumpMinimum(seed);
                break;
            case 2:
                relayPhase=RelayPhase.Waiting;
                relayEntered=0;
                relayAck=0f;
                relaySequence[0]=random.Next(4);
                for(int i=1;i<relaySequence.Length;i++)
                    relaySequence[i]=(relaySequence[i-1]+random.Next(1,4))%4;
                break;
        }
    }

    internal void Close() {
        Index=-1;
        Completed=false;
    }

    internal void Update(float deltaTime,Vector2 pointer) {
        if(Completed) return;
        if(Input.GetKeyDown(KeyCode.Escape)) {
            Close();
            return;
        }
        float dt=Mathf.Min(deltaTime,.1f);
        fault=Mathf.Max(0,fault-dt);
        switch(Index) {
            case 0:
                int circuit=DigitPressed(load.Length);
                if(circuit>=0) selected=circuit;
                if(Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) AdjustLoad(-1);
                if(Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) AdjustLoad(1);
                if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) RestorePower();
                break;
            case 1:
                bool mouse=Input.GetMouseButton(0);
                bleedHeld=Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || (mouse && BleedButton.Contains(pointer));
                chargeHeld=Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) || (mouse && ChargeButton.Contains(pointer));
                RegulatePressure(dt,chargeHeld,bleedHeld);
                break;
            case 2:
                if(Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space)) PlayRelay();
                AdvanceRelay(dt);
                int signal=DigitPressed(4);
                if(signal>=0) EnterRelay(signal);
                break;
        }
    }

    static int DigitPressed(int count) {
        for(int i=0;i<count;i++)
            if(Input.GetKeyDown(KeyCode.Alpha1+i) || Input.GetKeyDown(KeyCode.Keypad1+i)) return i;
        return -1;
    }

    void AdjustLoad(int amount) {
        load[selected]=Mathf.Clamp(load[selected]+amount,0,MaxLoad);
        fault=0;
    }

    bool InRange(int circuit) => load[circuit]>=minimum[circuit] && load[circuit]<=maximum[circuit];
    int TotalLoad => load[0]+load[1]+load[2];

    void RestorePower() {
        Completed=InRange(0) && InRange(1) && InRange(2) && TotalLoad==targetLoad;
        if(!Completed) fault=.75f;
    }

    bool PressureInRange => pressure>=minimumPressure && pressure<=minimumPressure+12;

    void RegulatePressure(float dt,bool charge,bool bleed) {
        float flow=(charge?27f:0f)-(bleed?32f:0f)-(Linked && !charge && !bleed?2f:6f);
        pressure=Mathf.Clamp(pressure+flow*dt,0f,100f);
        stableTime=PressureInRange?stableTime+dt:0f;
        if(stableTime>=HoldTime) Completed=true;
    }

    void PlayRelay() {
        relayEntered=0;
        relayAck=0;
        relayClock=-.37f;
        relayPhase=RelayPhase.Showing;
    }

    void AdvanceRelay(float dt) {
        relayAck=Mathf.Max(0f,relayAck-dt);
        if(relayPhase!=RelayPhase.Showing) return;
        relayClock+=dt;
        if(relayClock>=RelayBeat*relaySequence.Length) relayPhase=RelayPhase.Responding;
    }

    int LitRelay {
        get {
            if(relayPhase==RelayPhase.Responding && relayAck>0f) return lastRelay;
            if(relayPhase!=RelayPhase.Showing || relayClock<0f) return -1;
            int step=Mathf.FloorToInt(relayClock/RelayBeat);
            return step<relaySequence.Length && relayClock-step*RelayBeat<RelayFlash?relaySequence[step]:-1;
        }
    }

    void EnterRelay(int signal) {
        if(relayPhase!=RelayPhase.Responding || Completed) return;
        if(signal!=relaySequence[relayEntered]) {
            relayPhase=RelayPhase.Fault;
            return;
        }
        lastRelay=signal;
        relayAck=.18f;
        relayEntered++;
        if(relayEntered==relaySequence.Length) Completed=true;
    }

}
}
