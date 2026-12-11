namespace ShiftInspection {
internal static class StationLayout {
    // Art walk-through only: widen niches and open two loops without changing LastShift's balanced rules.
    internal static string[] ArtMap {
        get {
            var map=(string[])ShiftRules.Map.Clone();
            OpenCell(map,2,2); OpenCell(map,2,3); // guard room
            OpenCell(map,6,3); OpenCell(map,6,4); // services bypass
            OpenCell(map,8,6); OpenCell(map,10,6); // utility area
            return map;
        }
    }
    static void OpenCell(string[] m,int x,int y) {
        var row=m[y].ToCharArray();if(row[x]=='#') row[x]='.';m[y]=new string(row);
    }
    internal static bool Open(string[] map,int x,int y) => y>=0 && y<map.Length && x>=0 && x<map[y].Length && map[y][x]!='#';
}
}
