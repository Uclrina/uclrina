using System.Collections.Generic;
using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    // Only fixed, unrotated architectural boxes are eligible. Cabinet doors, records,
    // hardware, actors and the editable overview keep their own GameObjects.
    Mesh masonryUnit;
    Transform lastBay,bayStory;
    Matrix4x4 bayToStory;
    Dictionary<(Transform story,Material material,int x,int z),List<CombineInstance>> masonry;
    void Block(string name,Vector3 centre,Vector3 size,Material material,Transform parent=null) {
        if(editorOverview || !parent || !masonryUnit) {
            var part=Cube(name,centre,size,material,parent);
            if(!editorOverview && !masonryUnit) masonryUnit=part.GetComponent<MeshFilter>().sharedMesh;
            return;
        }
        // Wall bays never move while being furnished. Reuse the transform
        // across boards, panels and fixtures in the same bay.
        if(!ReferenceEquals(lastBay,parent)) {
            var container=parent;
            var scene=root.transform;
            while(container!=scene && container.parent && container.parent!=scene) container=container.parent;
            if(!masonryUnit.isReadable || (container!=scene && System.Array.IndexOf(stories,container)<0)) {
                Cube(name,centre,size,material,parent);
                return;
            }
            lastBay=parent;
            bayStory=container;
            bayToStory=container==parent?Matrix4x4.identity:container.worldToLocalMatrix*parent.localToWorldMatrix;
        }
        // Group in small zones so a corridor never draws the entire storey.
        var matrix=bayToStory*Matrix4x4.TRS(centre,Quaternion.identity,size);
        const float zone=StationLayout.TileMeters*4;
        var key=(bayStory,material,Mathf.FloorToInt((matrix.m03+1.75f)/zone),Mathf.FloorToInt((1.75f-matrix.m23)/zone));
        masonry??=new Dictionary<(Transform,Material,int,int),List<CombineInstance>>();
        if(!masonry.TryGetValue(key,out var parts)) masonry[key]=parts=new List<CombineInstance>();
        parts.Add(new CombineInstance{mesh=masonryUnit,transform=matrix});
    }
    void FinishMasonry() {
        if(masonry==null) return;
        foreach(var entry in masonry) {
            var (story,material,x,z)=entry.Key;
            var mesh=new Mesh{name="Fixed "+material.name+" "+x+"/"+z};
            if(entry.Value.Count*masonryUnit.vertexCount>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(entry.Value.ToArray(),true,true,false);
            mesh.UploadMeshData(true);
            meshes.Add(mesh);
            var section=new GameObject(mesh.name);
            section.transform.SetParent(story,false);
            section.AddComponent<MeshFilter>().sharedMesh=mesh;
            section.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        masonry=null;
        lastBay=bayStory=null;
    }
}
}
