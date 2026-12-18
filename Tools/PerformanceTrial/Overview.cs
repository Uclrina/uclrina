using UnityEngine;
using ShiftInspection;
using System;
using System.Linq;
public static class Overview {
    public static void Inspect(){
        var go=new GameObject("QA panorama");
        var app=go.AddComponent<ArtWalkthrough>();
        try{
            using var scene=app.CreateEditorOverview(out var bounds,out var select);
            if(go.transform.childCount!=1)throw new Exception("Missing root");
            var root=go.transform.GetChild(0);
            var floors=root.Cast<Transform>().Where(t=>t.name.Length>3 && t.name.Substring(1,2)=="F ").ToArray();
            if(floors.Length!=7 || floors.Any(t=>!t.gameObject.activeSelf))throw new Exception("Panorama missing a floor");
            if(go.GetComponentsInChildren<Camera>(true).Length!=0 || go.GetComponentsInChildren<AudioSource>(true).Length!=0)throw new Exception("Runtime camera / audio in editor");
            int[] parts=new int[7];
            for(int floor=0;floor<7;floor++){
                var focus=select(floor);
                if(floors.Count(t=>t.gameObject.activeSelf)!=1 || !floors[floor].gameObject.activeSelf)throw new Exception("Isolated floor mismatch");
                parts[floor]=floors[floor].GetComponentsInChildren<Renderer>().Length;
                if(parts[floor]<50)throw new Exception("Missing geometry");
                if(!bounds.Contains(focus.center))throw new Exception("Bad bounds");
            }
            select(-1);
            if(floors.Any(t=>!t.gameObject.activeSelf))throw new Exception("Could not restore panorama");
            Debug.Log("PANORAMA PASS "+string.Join(",",parts));
        }finally{UnityEngine.Object.DestroyImmediate(go);}
    }
}
