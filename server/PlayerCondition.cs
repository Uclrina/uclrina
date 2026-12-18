using ShiftInspection;

namespace LastShift.Server;

internal sealed class PlayerCondition {
    const float SprintCost=18f, RestartStamina=35f;
    float stamina=100f,san=100f;
    double lastSprint=double.NegativeInfinity;
    double nextMove;

    const float AidSeconds=2.4f;
    float aid;
    double protectedUntil;
    internal bool Lost { get; private set; }
    internal bool Straining { get; private set; }
    internal int Aid => (int)(100*aid/AidSeconds);
    internal int Grace { get; private set; }

    // Time in contact, never a client-supplied completion flag.
    internal bool Support(bool contact,float elapsed,double now) {
        if(!Lost) return false;
        int previous=Aid;
        aid=contact?aid+elapsed:0;
        if(aid<AidSeconds) return previous!=Aid;
        Lost=false;
        san=55f;
        protectedUntil=now+5;
        Grace=25;
        aid=0;
        return true;
    }

    internal int Stamina => (int)MathF.Round(stamina);
    internal int San => (int)MathF.Round(san);
    internal bool Running { get; private set; }
    internal bool Exhausted { get; private set; }

    internal bool CanMove(double now) => now>=nextMove;

    internal void DelayClocks(double pause) {
        lastSprint+=pause;
        nextMove+=pause;
        protectedUntil+=pause;
    }

    internal void BeginStep(bool wantsRun,bool stair,double now) {
        Running=!stair && wantsRun && !Exhausted && stamina>=SprintCost;
        if(stair) {
            nextMove=now+StationLayout.StairDistance/StationLayout.StairSpeed-.03;
            return;
        }
        if(!Running) return;
        stamina-=SprintCost;
        Exhausted=stamina<SprintCost;
        lastSprint=now;
        nextMove=now+StationLayout.TileMeters/StationLayout.RunSpeed-.03;
    }

    internal bool Update(float elapsed,double now,bool shelter,int threatDistance) {
        if(Lost) return false;
        int previousStamina=Stamina,previousSan=San;
        bool previousExhausted=Exhausted,previousRunning=Running;
        int previousGrace=Grace;
        Grace=(int)Math.Ceiling(5*Math.Clamp(protectedUntil-now,0,5));
        if(now-lastSprint>=StationLayout.TileMeters/StationLayout.RunSpeed) Running=false;
        float sanRate=shelter?16f:threatDistance switch {
            0 or 1=>-14f,
            2=>-8f,
            _=>6f
        };
        if(now<protectedUntil) sanRate=Math.Max(0,sanRate);
        bool wasStraining=Straining;
        Straining=sanRate<0;
        san=Math.Clamp(san+elapsed*sanRate,0f,100f);
        if(San==0) {
            san=0;
            Lost=true;
            Straining=false;
            Running=false;
            return true;
        }
        if(now-lastSprint>=1.05) {
            float recovery=shelter?25f:san<35f?7f:16f;
            stamina=Math.Min(100f,stamina+elapsed*recovery);
            if(Exhausted && stamina>=RestartStamina) Exhausted=false;
        }
        return previousGrace!=Grace || wasStraining!=Straining || previousRunning!=Running ||
            previousStamina!=Stamina || previousSan!=San || previousExhausted!=Exhausted;
    }
}

