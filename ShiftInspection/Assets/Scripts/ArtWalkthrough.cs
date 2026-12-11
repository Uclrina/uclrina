using UnityEngine;

namespace ShiftInspection {
// Separate no-objectives scene for walking the layout and inspecting the two models.
public sealed class ArtWalkthrough : MonoBehaviour {
    Station3D station;
    string[] map;
    int position,channel;
    bool showMap=true,showModel=true;
    Font font;
    GUIStyle label,button,major;
    string feedback="";
    void Awake() {
        map=StationLayout.ArtMap;
        position=ShiftRules.Exit;
        font=Resources.Load<Font>("ShiftConsole");
        station=new Station3D(true);
        Application.targetFrameRate=45;
    }
    void LateUpdate() { if(station!=null) station.Explore(position,channel,showModel); }
    void OnDestroy() { if(station!=null) station.Dispose(); }
    void Move(int f,int r) {
        var d=station.Direction(f,r);
        int x=position%ShiftRules.W+d.x,y=position/ShiftRules.W+d.y;
        if(StationLayout.Open(map,x,y)) {position=ShiftRules.Id(x,y);feedback="";}
        else feedback="墙面挡住了去路。";
    }
    void Keys() {
        var e=Event.current;
        if(e.type!=EventType.KeyDown)return;
        switch(e.keyCode) {
            case KeyCode.W:case KeyCode.UpArrow:Move(1,0);break;
            case KeyCode.S:case KeyCode.DownArrow:Move(-1,0);break;
            case KeyCode.A:Move(0,-1);break;
            case KeyCode.D:Move(0,1);break;
            case KeyCode.Q:case KeyCode.LeftArrow:station.Turn(-90);break;
            case KeyCode.R:case KeyCode.RightArrow:station.Turn(90);break;
            case KeyCode.Tab:showMap=!showMap;break;
            case KeyCode.Alpha1:channel=0;break;
            case KeyCode.Alpha2:channel=1;break;
            case KeyCode.Alpha3:channel=2;break;
            case KeyCode.M:showModel=!showModel;break;
            default:return;
        }
        e.Use();
    }
    void Fill(Rect r,Color c) {
        Color old=GUI.color; GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
    }
    void Text(float x,float y,float w,float h,string s,GUIStyle style) =>
        GUI.Label(new Rect(x,y,w,h),s,style);
    bool Btn(int x,int y,int w,string s) => GUI.Button(new Rect(x,y,w,33),s,button);
    GUIStyle Style(int size,Color color) {
        var s=new GUIStyle(GUI.skin.label) {font=font,fontSize=size}; s.normal.textColor=color;return s;
    }
    static readonly Color Mint=new Color32(137,189,162,255), Gold=new Color32(187,158,96,255),
        Ink=new Color32(12,18,20,255), Field=new Color32(22,32,33,255), Grey=new Color32(129,150,145,255);
    void OnGUI() {
        if(station==null)return;
        if(label==null) {
            label=Style(15,Grey);major=Style(26,Mint);
            button=new GUIStyle(GUI.skin.button){font=font,fontSize=15};
        }
        Keys();
        var old=GUI.matrix;
        Fill(new Rect(0,0,Screen.width,Screen.height),Ink);
        float s=Mathf.Min(Screen.width/1080f,Screen.height/680f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1080*s)*.5f,(Screen.height-680*s)*.5f,0),
            Quaternion.identity,new Vector3(s,s,1));
        Text(30,20,650,43,"末班巡检  /  地下二层美术漫游",major);
        Text(800,30,240,30,"B2  /  ART WALKTHROUGH",label);
        var left=new Rect(30,83,614,382);
        GUI.DrawTexture(left,station.EyeVideo,ScaleMode.ScaleAndCrop,false);
        var right=new Rect(666,83,384,216);
        GUI.DrawTexture(right,station.SecurityVideo,ScaleMode.ScaleAndCrop,false);
        for(int i=1;i<54;i++) Fill(new Rect(666,83+i*4,384,1),new Color(.035f,.08f,.06f,.18f));
        Text(674,91,255,32,"CAM "+(char)('A'+channel)+"   /   02:17",label);
        Text(36,91,145,32,"朝向 "+station.Facing,label);
        if(showMap) Map();
        else Text(675,324,365,65,"地图已隐藏。按 Tab 显示。",label);
        Text(30,481,610,42,"WASD 移动    Q/R 转身    1/2/3 切监控",label);
        if(Btn(30,532,74,"↑"))Move(1,0);
        if(Btn(115,532,74,"↓"))Move(-1,0);
        if(Btn(202,532,88,"左转"))station.Turn(-90);
        if(Btn(300,532,88,"右转"))station.Turn(90);
        if(Btn(410,532,116,"返回入口")){position=ShiftRules.Exit;station.Reset();}
        for(int i=0;i<3;i++) if(Btn(668+i*49,521,43,((char)('A'+i)).ToString()))channel=i;
        if(Btn(822,521,110,showMap?"隐藏地图":"显示地图"))showMap=!showMap;
        if(Btn(668,561,172,showModel?"隐藏怪物模型":"显示怪物模型"))showModel=!showModel;
        Text(30,580,610,42,feedback,label);
        Text(30,631,1000,29,"美术漫游：没有目标、追逐、耗电或触发事件。怪物是固定位置的模型。",label);
        GUI.matrix=old;
    }
    void Map() {
        int x0=672,y0=315;
        Fill(new Rect(666,310,384,199),Field);
        for(int y=0;y<map.Length;y++) for(int x=0;x<map[y].Length;x++) {
            int id=ShiftRules.Id(x,y);
            bool monster=showModel && id==ShiftRules.Id(5,5);
            bool special=map[y][x]=='R'||map[y][x]=='E';
            var c=id==position?Mint:monster?new Color32(130,80,66,255):special?Gold:
                map[y][x]=='#'?Ink:new Color32(50,70,67,255);
            Fill(new Rect(x0+x*19,y0+y*19,17,17),c);
        }
        Text(928,329,115,24,"绿：巡检员",label);
        Text(928,359,115,24,"黄：设施",label);
        Text(928,389,115,24,"红：怪物",label);
    }
}
}
