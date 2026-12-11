using UnityEngine;
using System.Collections.Generic;

namespace ShiftInspection {
// Compact low-poly forms with polygonal cloth profiles; no external textures or meshes.
internal static class StationModels {
    internal static GameObject Form(Transform parent,string label,Material material,List<Mesh> ownership,
        Vector3[] ringCenters, Vector2[] radii,int sides=8) {
        var v=new List<Vector3>();
        var faces=new List<int>();
        for(int j=0;j<ringCenters.Length;j++) for(int i=0;i<sides;i++) {
            float a=(i+.5f)*Mathf.PI*2/sides;
            v.Add(ringCenters[j]+new Vector3(Mathf.Sin(a)*radii[j].x,0,Mathf.Cos(a)*radii[j].y));
        }
        for(int j=0;j<ringCenters.Length-1;j++) for(int k=0;k<sides;k++) {
            int a=j*sides+k,b=j*sides+((k+1)%sides),c=a+sides,d=b+sides;
            faces.AddRange(new[]{a,b,c,b,d,c});
        }
        int top=(ringCenters.Length-1)*sides;
        for(int i=1;i<sides-1;i++) faces.AddRange(new[]{0,i+1,i,top,top+i,top+i+1});
        // Split every face into its own vertices so silhouette materials stay faceted.
        var flat=new Vector3[faces.Count]; var indices=new int[faces.Count];
        for(int i=0;i<faces.Count;i++){flat[i]=v[faces[i]];indices[i]=i;}
        var mesh=new Mesh {name=label};mesh.vertices=flat;mesh.triangles=indices;mesh.RecalculateNormals();ownership.Add(mesh);
        var go=new GameObject(label);go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
        return go;
    }
    internal static void Build(Transform root,bool apparition,Material coat,Material trousers,Material face,
        Material detail,List<Mesh> meshes) {
        GameObject Part(string name,Material mat,params (float x,float y,float z,float w,float d)[] data) {
            var p=new Vector3[data.Length];var r=new Vector2[data.Length];
            for(int i=0;i<data.Length;i++){ var k=data[i];p[i]=new Vector3(k.x,k.y,k.z);r[i]=new Vector2(k.w,k.d);}
            return Form(root,name,mat,meshes,p,r);
        }
        if(apparition) {
            Part("Long hanging coat",coat,(0,.34f,.03f,.29f,.15f),(-.03f,.8f,0,.29f,.16f),(0,1.39f,-.04f,.23f,.17f),
                (.025f,1.84f,.02f,.33f,.195f),(.04f,1.94f,.07f,.19f,.14f));
            Part("Wordless hood",coat,(.042f,1.83f,.08f,.115f,.115f),(.06f,1.99f,.12f,.153f,.145f),
                (.082f,2.22f,.15f,.136f,.14f),(.07f,2.28f,.115f,.067f,.071f));
            Part("Recessed unlit face",face,(.06f,1.95f,.225f,.063f,.022f),(.082f,2.07f,.258f,.09f,.028f),
                (.09f,2.16f,.235f,.073f,.025f));
        } else {
            Part("Cuffed work jacket",coat,(0,.87f,0,.26f,.17f),(0,1.2f,-.01f,.26f,.18f),(0,1.46f,0,.35f,.18f),
                (0,1.54f,.018f,.21f,.13f));
            Part("Folded collar",detail,(0,1.51f,.016f,.146f,.12f),(0,1.61f,.021f,.117f,.102f));
            Part("Head",face,(0,1.555f,.025f,.088f,.093f),(0,1.65f,.031f,.121f,.127f),(0,1.79f,.015f,.12f,.117f));
            Part("Work cap",trousers,(0,1.754f,.019f,.14f,.145f),(0,1.825f,.002f,.127f,.123f),(0,1.865f,0,.10f,.092f));
            Part("Helmet brim",trousers,(0,1.755f,.099f,.127f,.106f),(0,1.773f,.099f,.127f,.106f));
            Part("Reflective back yoke",detail,(0,1.366f,-.167f,.237f,.018f),(0,1.43f,-.171f,.266f,.02f));
        }
        foreach(int side in new[]{-1,1}) {
            float s=side;
            Part("Boot",trousers,(s*.145f,.014f,.066f,.096f,.186f),(s*.145f,.105f,.069f,.101f,.178f),(s*.147f,.205f,.01f,.095f,.106f));
            Part("Trouser leg",trousers,(s*.145f,.18f,0,.089f,.105f),(s*.16f,.55f,-.025f,.106f,.105f),(s*.13f,.96f,.01f,.135f,.139f));
            Part("Hanging sleeve",coat,(s*(apparition?.37f:.364f),apparition?.53f:.83f,apparition?.08f:.16f,.074f,.077f),
                (s*.394f,apparition?1.18f:1.16f,.02f,.095f,.106f),(s*.294f,apparition?1.855f:1.485f,0,.119f,.118f));
            if(!apparition) Part("Glove",trousers,(s*.365f,.758f,.171f,.06f,.063f),(s*.365f,.879f,.165f,.07f,.069f));
        }
    }
}
}
