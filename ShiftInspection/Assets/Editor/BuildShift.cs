using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildShift {
    // Run on a staging copy. PlayerSettings are serialized by the editor.
    public static void Windows() {
        string[] args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-shiftOutput");
        if(i<0 || i+1>=args.Length) throw new ArgumentException("-shiftOutput is required");
        PlayerSettings.productName="末班巡检";
        PlayerSettings.bundleVersion="0.4.2";
        PlayerSettings.companyName="Last Shift";
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=true;
        PlayerSettings.forceSingleInstance=false;
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{"Assets/Scenes/StationArt.unity"},
            target=BuildTarget.StandaloneWindows64,
            locationPathName=Path.GetFullPath(args[i+1]),
            options=BuildOptions.CompressWithLz4
        });
        Debug.Log("SHIFT BUILD "+report.summary.result+" errors="+report.summary.totalErrors+" size="+report.summary.totalSize);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Player build failed");
    }
}
