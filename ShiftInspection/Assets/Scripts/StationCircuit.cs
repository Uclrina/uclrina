namespace ShiftInspection {
// Zero means off. 1..3 identify a physical terminal, not a player or floor.
// A reading only drives the monitor replica. Never use it to award records.
internal static class StationCircuit {
    internal static bool Valid(int panel,int reading) {
        if(reading<0) return false;
        return panel switch {
            0=>reading==0,
            1=>reading<7*7*7*3,             // three detents and selected track
            2=>reading<101*14,              // pressure and 13 stable ticks
            3=>reading<4*6*5,               // phase, steps entered, illuminated key
            _=>false
        };
    }
}
}
