using UnityEngine;

namespace ShiftInspection {
internal sealed partial class StationMultiplayerMenu {
    bool journalOpen;
    static readonly string[] Advice={
        "看见红十字，到同格或相邻通道守着，等队友起身再走。",
        "一楼起跳前先退远。值守员看红条，等它熄灭再发通行信号。",
        "二楼离它三格仍有危险。先绕开走廊，别对着它闪手电。",
        "三楼说话会引来狐狸。手电朝墙闪一下，等值守员回信。",
        "四楼贴身一直有危险。强光照过之后也别急着靠近。",
        "五楼靠近小丑时慢走、安静，别连续打强光。",
        "六楼靠近鹿时要留灯。看到它往前探，提醒队友检查手电。",
        "七楼新娘回头前关灯。别用强光叫人，等红条熄灭再走。"
    };

    static string Handoff(StationMessage result) {
        StationEntry pick=null;
        foreach(var row in result.ledger)
            if(row.lastLoss!=0 && (pick==null || (!pick.lost && row.lost)))pick=row;
        if(pick!=null)return pick.lastLoss<0?"听见刮擦先停下。只有监控看得见影子，等值守员确认过道已空。":Advice[pick.lastLoss];
        if(result.failed)return Advice[0];
        if(result.checkedIn<result.shiftSize)return "还有人未归。下次先看台上的队员灯，等它们全部变绿再交班。";
        foreach(var row in result.ledger)
            if(row.bridges!=0)return "下班前已完成对表。下一班可以换人坐台，轮流熟悉两端的仪表。";
        return "下次试试双人对表。现场打开仪表，值守员切到对应机位，按 Q 接通。";
    }

    static string Stations(int bits) => bits==0?"—":
        ((bits&1)!=0?"A ":"")+((bits&2)!=0?"B ":"")+((bits&4)!=0?"C":"");

    void DrawJournal(StationMessage result,bool history) {
        var rows=result.ledger;
        float h=303+42*rows.Length,top=(720-h)*.5f;
        bool together=result.checkedIn==result.shiftSize;
        var tint=result.failed || !together?Alert:Signal;
        Fill(new Rect(142,top,996,h),Card);
        Fill(new Rect(142,top,996,3),tint);
        GUI.Label(new Rect(182,top+21,540,27),"安保室    /    交班簿",caption);
        GUI.Label(new Rect(899,top+21,204,27),$"NO. {result.seed:D10}",numeric);
        GUI.Label(new Rect(180,top+53,646,48),result.failed?"全员失神，巡检中止":
            together?"人齐了，交班吧":"提前交班，有人未归",title);
        int count=0;
        for(int bits=result.records;bits>0;bits>>=1)count+=bits&1;
        GUI.Label(new Rect(615,top+61,500,36),
            $"归队 {result.checkedIn} / {result.shiftSize}      回收 {count} / 3      接应 {result.rescues} 次      用时 {result.seconds/60:00}:{result.seconds%60:00}",label);
        Fill(new Rect(182,top+115,916,1),Line);
        float y=top+122;
        void Text(float x,float w,string value,GUIStyle style)=>GUI.Label(new Rect(x,y,w,36),value,style);
        Text(184,239,"队员",caption);
        Text(420,140,"交班时",caption);
        Text(556,105,"回收盒",caption);
        Text(662,98,"台上对表",caption);
        Text(775,100,"查看楼层",caption);
        Text(882,72,"接应",caption);
        Text(961,138,"末次失神",caption);
        y+=41;
        foreach(var row in rows) {
            Fill(new Rect(182,y-1,916,38),Field);
            Fill(new Rect(182,y-1,4,38),StationCrew.Ink(row.badge));
            Text(197,31,$"{row.badge:00}",numeric);
            Text(234,176,row.name,caption);
            Text(420,134,row.absent?"断线留位":row.home?"已归队":$"{row.level} 楼 · "+(row.lost?"失神":"未归"),row.home?label:incident);
            Text(556,101,Stations(row.boxes),row.boxes!=0?numeric:caption);
            Text(662,96,Stations(row.bridges),row.bridges!=0?numeric:caption);
            for(int i=0;i<7;i++) {
                bool on=(row.watched&(1<<i))!=0;
                Fill(new Rect(776+11*i,y+13,7,11),on?Signal:Line);
            }
            Text(882,66,row.assists>0?row.assists+" 次":"—",caption);
            Text(961,133,row.lastLoss<0?"影子":row.lastLoss>0?row.lastLoss+" 楼异客":"—",row.lastLoss==0?caption:incident);
            y+=42;
        }
        y+=14;
        Fill(new Rect(182,y,916,1),Line);
        y+=12;
        Text(182,94,"交接提醒",label);
        Text(290,810,Handoff(result),label);
        y+=48;
        Text(182,707,history?"楼层灯从左到右对应一至七楼。对表只记回收时仍接通的线路。":
            "稍后返回大厅，可点「上次交班」回看。",caption);
        if(history && (Button(new Rect(958,y-2,140,40),"返回大厅",Field,secondary) || EscapePressed()))
            journalOpen=false;
    }
}
}
