using System;
using System.Collections.Generic;

// Pure C# rules. No Unity objects or input dependencies.
namespace ShiftInspection {
public sealed class ShiftRules {
    public const int W = 13, H = 9, Limit = 44;
    public static readonly string[] Map = {
        "#############", "#E..#..R....#", "#.#.#.#.###.#", "#.#...#...#.#",
        "#.###.#.#.#.#", "#...R...#...#", "###.#.###.#.#", "#...#...R...#", "#############"
    };
    public static int Id(int x,int y) => y*W+x;
    public static readonly int Exit = Id(1,1);
    public static readonly int[] Relays = { Id(4,5), Id(7,1), Id(8,7) };
    static readonly int[][] Routes = {
        new[]{Id(5,5),Id(5,4),Id(5,3),Id(4,3),Id(5,3),Id(5,4)},
        new[]{Id(5,3),Id(5,2),Id(5,1),Id(6,1),Id(5,1),Id(5,2)},
        new[]{Id(9,7),Id(10,7),Id(11,7),Id(11,6),Id(11,7),Id(10,7)}
    };
    public enum Ending { Running, Escaped, Caught, PowerLost }
    public readonly bool[] Recovered = new bool[3];
    public readonly HashSet<int> Seen = new HashSet<int>();
    public int Position { get; private set; }
    public int Turn { get; private set; }
    public int Selected { get; private set; }
    public int Charge { get; private set; }
    public Ending Outcome { get; private set; }
    bool armed;
    public int Count => (Recovered[0]?1:0)+(Recovered[1]?1:0)+(Recovered[2]?1:0);
    public int Remaining => Limit-Turn;
    public int ActiveRoute => Count % Routes.Length;
    public int Ghost => Routes[ActiveRoute][Turn % Routes[ActiveRoute].Length];
    public int NextGhost => Routes[ActiveRoute][(Turn+1) % Routes[ActiveRoute].Length];
    public bool Armed => armed;
    public ShiftRules() { Reset(); }
    public void Reset() {
        Array.Clear(Recovered,0,3); Seen.Clear(); Position=Exit; Turn=0; Selected=0;
        Charge=2; armed=false; Outcome=Ending.Running; Reveal();
    }
    public static bool Open(int x,int y) => x>=0 && y>=0 && x<W && y<H && Map[y][x]!='#';
    void Reveal() {
        Seen.Add(Position);
        int x=Position%W,y=Position/W;
        for(int d=-1;d<=1;d++) for(int e=-1;e<=1;e++)
            if(x+d>=0 && y+e>=0 && x+d<W && y+e<H) Seen.Add(Id(x+d,y+e));
    }
    public void Tune(int r) { if(Outcome==Ending.Running && r>=0 && r<3) Selected=r; }
    public string Pulse() {
        if(armed || Charge==0) return "干扰器未就绪。";
        if(Outcome!=Ending.Running) return "";
        Charge--; armed=true; return "干扰已预置：下次撞上影子时，不会被抓。";
    }
    public string Move(int dx,int dy) {
        if(Outcome!=Ending.Running || Math.Abs(dx)+Math.Abs(dy)!=1) return "";
        int x=Position%W+dx,y=Position/W+dy;
        if(!Open(x,y)) return "前方有墙。未消耗电量。";
        int target=Id(x,y); bool contact=target==Ghost || target==NextGhost;
        Position=target; Reveal(); return Advance(contact);
    }
    public string Wait() {
        if(Outcome!=Ending.Running) return "";
        return Advance(Position==Ghost || Position==NextGhost, "原地等了一拍。");
    }
    public string Interact() {
        if(Outcome!=Ending.Running) return "";
        if(Position==Exit) {
            if(Count!=3) return "撤离闸门锁定。需要取回三个记录盒。";
            Outcome=Ending.Escaped; return "闸门关上了。广播还在数：一、二、三……四。";
        }
        int r=Array.IndexOf(Relays,Position);
        if(r<0) return "这里没有记录盒。";
        if(Recovered[r]) return "这个记录盒已经取回。";
        if(r!=Selected) return "记录盒无回应。请监控员选择正确频道。";
        bool contact=Position==Ghost || Position==NextGhost;
        Recovered[r]=true;
        return Advance(contact || Position==NextGhost, "记录盒 "+(char)('A'+r)+" 已取回。影子换了巡逻区。");
    }
    string Advance(bool contact,string normal="") {
        bool protectedStep=armed;
        if(contact && protectedStep) armed=false;
        Turn++;
        if(contact && !protectedStep) { Outcome=Ending.Caught; return "对讲机里，传来和你一模一样的脚步声。"; }
        if(Turn>=Limit) { Outcome=Ending.PowerLost; return "备用电源耗尽。值班室的灯灭了。"; }
        return contact ? "干扰生效。脚步在你身边停了一拍。" : normal;
    }
}
}
