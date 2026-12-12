using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftInspection.Art {
    public static class B2ImportCheck {
        const string Scene="Assets/Scenes/B2CorridorTrial.unity";
        const string Root="Assets/B2Corridor/Resources/B2Corridor/";

        [MenuItem("Tools/Last Shift/Check B2 Corridor Import")]
        public static void Check() {
            var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"B2-Corridor.fbx");
            if (!fbx) throw new InvalidOperationException("Corridor FBX was not imported.");
            var meshes=fbx.GetComponentsInChildren<MeshFilter>(true);
            if (meshes.Length!=165 || meshes.Any(m=>!m.sharedMesh))
                throw new InvalidOperationException("Expected 165 imported mesh objects; got "+meshes.Length);
            var slots=fbx.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r=>r.sharedMaterials)
                .Where(m=>m).Select(m=>m.name).Distinct().OrderBy(n=>n).ToArray();
            if(slots.Length!=10) throw new InvalidOperationException("Expected 10 named materials: "+string.Join(", ",slots));
            foreach(var name in new[]{"B2CorridorSurface","B2FeedLook"}) {
                var shader=AssetDatabase.LoadAssetAtPath<Shader>(Root+name+".shader");
                if(!shader || ShaderUtil.ShaderHasError(shader))
                    throw new InvalidOperationException("Missing or invalid shader: "+name);
            }
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene))
                throw new InvalidOperationException("Missing trial scene.");
            Debug.Log("B2_IMPORT_OK | 165 meshes | 10 materials | 2 shaders | B2CorridorTrial scene");
        }
    }
}
