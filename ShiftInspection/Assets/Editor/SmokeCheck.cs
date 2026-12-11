using System;
using UnityEditor;
using UnityEngine;
using ShiftInspection;

public static class SmokeCheck {
    [MenuItem("Tools/Last Shift/Run Rule Checks")]
    public static void Run() {
        var g=new ShiftRules();
        void Require(bool pass,string text) { if(!pass) throw new Exception(text); }
        Require(g.Position==ShiftRules.Exit && g.Count==0,"Initial state");
        g.Move(-1,0);
        Require(g.Turn==0,"Wall must not consume a turn");
        g.Interact();
        Require(g.Outcome==ShiftRules.Ending.Running,"Early exit must stay locked");
        foreach(char c in "DDSSDDWWDD2ESSDDSSSSA3EAAAWWA1EAAAWWWWE") {
            switch(c) {
                case 'W': g.Move(0,-1); break;
                case 'A': g.Move(-1,0); break;
                case 'S': g.Move(0,1); break;
                case 'D': g.Move(1,0); break;
                case 'E': g.Interact(); break;
                default: g.Tune(c-'1'); break;
            }
        }
        Require(g.Outcome==ShiftRules.Ending.Escaped && g.Turn==35,"Safe route must win in 35 turns");
        g.Reset();
        for(int i=0;i<ShiftRules.Limit;i++) g.Wait();
        Require(g.Outcome==ShiftRules.Ending.PowerLost,"Battery depletion");
        g.Reset(); g.Pulse(); g.Pulse();
        Require(g.Armed && g.Charge==1,"Pulse cannot be stacked");
        Debug.Log("Last Shift: all rule checks passed.");
    }
}
