using ShiftInspection;

namespace LastShift.Server;

// Reject whole plans instead of moving landmarks after generation. Clients
// and test replays must be able to rebuild the full plan from the seed alone.
internal static class RoundSelection {
    internal static bool Fresh(StationLayout next, StationLayout previous) {
        if(next.HasSamePlan(previous)) return false;
        int changed=0;
        for(int i=0;i<StationLayout.TaskCount;i++)
            if(next.Relays[i]!=previous.Relays[i]) changed++;
        return changed>=2;
    }
}
