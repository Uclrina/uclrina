using ShiftInspection;

namespace LastShift.Server;

internal sealed class ShadowPatrol(StationLayout layout) {
    internal float TravelTime => FromTile>=0 && StationLayout.Floor(FromTile)!=StationLayout.Floor(Tile)?2.6f:1.2f;
    internal int Tile { get; private set; }=-1;
    internal int FromTile { get; private set; }=-1;
    internal int Heading { get; private set; }=3;
    internal float Delay { get; private set; }=11f;
    readonly Random random=new(layout.Seed^0x571129);
    int previousTile=-1,retreatSteps;
    bool introduced;

    internal bool Blocks(int tile) => Tile>=0 && (tile==Tile || tile==FromTile);

    internal void Advance(IEnumerable<Player> players) {
        if(FromTile>=0) {
            FromTile=-1;
            Delay=1.7f;
            return;
        }

        var occupied=players.Select(player=>player.Tile).ToHashSet();
        var distance=layout.DistancesFrom(occupied);
        if(Tile<0) {
            Tile=Enumerable.Range(0,distance.Length)
                .Where(tile=>distance[tile]>=3 && !StationLayout.IsShelter(tile))
                .OrderBy(tile=>DistanceToHideout(tile)).FirstOrDefault(-1);
            Delay=Tile<0?2.5f:introduced?1.8f:4f;
            introduced|=Tile>=0;
            return;
        }

        var choices=layout.Neighbors(Tile).Where(tile=>!StationLayout.IsShelter(tile) && !occupied.Contains(tile)).ToList();
        if(choices.Count==0) {
            Withdraw();
            return;
        }

        // Retreat for two steps when a player closes in, even on a single-width corridor.
        if(distance[Tile]==1 && retreatSteps==0) retreatSteps=2;
        int next;
        if(retreatSteps>0) {
            next=choices.OrderByDescending(tile=>distance[tile]).First();
            retreatSteps--;
        } else if(distance[Tile]<=4) {
            next=choices.OrderBy(tile=>distance[tile]).First();
        } else {
            if(choices.Count>1) choices.Remove(previousTile);
            next=choices[random.Next(choices.Count)];
        }
        int east=StationLayout.X(next)-StationLayout.X(Tile);
        int south=StationLayout.Y(next)-StationLayout.Y(Tile);
        Heading=east>0?1:east<0?3:south>0?2:0;
        previousTile=FromTile=Tile;
        Tile=next;
        Delay=TravelTime;
    }

    internal void Withdraw() {
        Tile=FromTile=previousTile=-1;
        retreatSteps=0;
        Delay=3f;
    }

    int DistanceToHideout(int tile) =>
        Math.Abs(StationLayout.X(tile)-StationLayout.X(layout.Shadow))+
        Math.Abs(StationLayout.Y(tile)-StationLayout.Y(layout.Shadow))+
        Math.Abs(StationLayout.Floor(tile)-StationLayout.Floor(layout.Shadow))*4;

}
