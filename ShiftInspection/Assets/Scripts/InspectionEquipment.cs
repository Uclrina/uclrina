using System.Collections.Generic;
using UnityEngine;

namespace ShiftInspection {
    internal static class InspectionEquipment {
        internal static Transform Build(Transform mount,List<Material> materials,List<Mesh> meshes,
            out Transform transmitButton) {
            var root=new GameObject("Handheld inspection recorder").transform;
            root.SetParent(mount,false);
            var shader=Resources.Load<Shader>("InspectionEquipment");

            Material Finish(string name,Color tint,float wear=0,float glow=0) {
                var material=new Material(shader){name=name,color=tint};
                material.SetFloat("_Wear",wear);
                material.SetFloat("_Glow",glow);
                materials.Add(material);
                return material;
            }

            var shell=Finish("Worn olive-brass",new Color32(126,108,70,255),.74f);
            var edge=Finish("Scuffed metal edge",new Color32(92,86,64,255),.66f);
            var grip=Finish("Graphite rubber",new Color32(45,45,38,255),.48f);
            var well=Finish("Dark recesses",new Color32(18,20,16,255));
            var glass=Finish("Tinted window inset",new Color32(60,63,49,255),.15f);
            var reel=Finish("Tape reel hubs",new Color32(94,92,72,255),.36f);
            var status=Finish("Green indicator",new Color32(108,211,159,255),0,.59f);
            var transmit=Finish("Worn transmit button",new Color32(148,106,56,255),.56f);

            void Panel(string name,Vector3 position,Vector3 size,float bevel,Material finish) =>
                BuildPanel(root,name,position,size,bevel,finish,meshes);
            void Discs(string name,IEnumerable<Vector3> centers,float radius,Material finish) =>
                BuildDiscs(root,name,centers,radius,finish,meshes);

            Panel("Rubber rear housing",new Vector3(0,0,.017f),new Vector3(.214f,.282f,.073f),.012f,grip);
            Panel("Metal perimeter",new Vector3(0,0,-.022f),new Vector3(.207f,.274f,.029f),.010f,edge);
            Panel("Brass faceplate",new Vector3(0,0,-.041f),new Vector3(.193f,.259f,.014f),.008f,shell);
            Panel("Observation window frame",new Vector3(-.006f,.056f,-.050f),new Vector3(.148f,.060f,.011f),.004f,grip);
            Panel("Dark window",new Vector3(-.006f,.056f,-.057f),new Vector3(.132f,.046f,.004f),.003f,well);
            Panel("Cassette inside window",new Vector3(-.008f,.056f,-.060f),new Vector3(.112f,.032f,.003f),.003f,glass);

            var reels=new[]{new Vector3(-.041f,.056f,-.062f),new Vector3(.022f,.056f,-.062f)};
            Discs("Cassette reels",reels,.010f,reel);
            Discs("Reel openings",new[]{
                reels[0]+Vector3.back*.001f,reels[1]+Vector3.back*.001f
            },.004f,well);
            Panel("Tape slot",new Vector3(-.009f,.053f,-.064f),new Vector3(.032f,.009f,.002f),.001f,well);
            Panel("Status indicator bezel",new Vector3(.067f,.105f,-.048f),new Vector3(.030f,.021f,.007f),.004f,grip);
            Panel("Green status lens",new Vector3(.067f,.105f,-.054f),new Vector3(.019f,.011f,.006f),.004f,status);

            for(int i=0;i<3;i++) {
                float x=-.061f+i*.058f;
                Panel("Rubber top key",new Vector3(x,.146f,.002f),new Vector3(.038f,.024f,.037f),.005f,grip);
                Panel("Worn top key cap",new Vector3(x,.159f,.002f),new Vector3(.033f,.007f,.031f),.002f,edge);
            }
            Panel("Side latch",new Vector3(-.109f,.042f,.006f),new Vector3(.014f,.046f,.034f),.005f,edge);
            Panel("Transmit button surround",new Vector3(.106f,-.018f,.010f),new Vector3(.012f,.049f,.034f),.004f,grip);
            transmitButton=new GameObject("Push to talk").transform;
            transmitButton.SetParent(root,false);
            transmitButton.localPosition=new Vector3(.117f,-.018f,.010f);
            BuildPanel(transmitButton,"Transmit button",Vector3.zero,new Vector3(.018f,.034f,.026f),.004f,transmit,meshes);

            var grille=new List<Vector3>();
            for(int row=0;row<8;row++) for(int column=0;column<6;column++)
                grille.Add(new Vector3((column-2.5f)*.016f-.010f,-.001f-row*.013f,-.049f));
            Discs("Speaker perforation rims",grille,.0045f,edge);
            for(int i=0;i<grille.Count;i++) grille[i]+=Vector3.back*.001f;
            Discs("Round speaker perforations",grille,.0036f,well);

            var screws=new[]{
                new Vector3(-.078f,.106f,-.050f),new Vector3(-.078f,.007f,-.050f),
                new Vector3(-.079f,-.110f,-.050f),new Vector3(.075f,-.113f,-.050f)
            };
            Discs("Faceplate screw heads",screws,.0048f,edge);
            foreach(var screw in screws)
                Panel("Screw slot",screw+Vector3.back*.001f,new Vector3(.006f,.0016f,.002f),.0005f,well);

            return root;
        }

        static void BuildPanel(Transform parent,string name,Vector3 position,Vector3 size,float bevel,
            Material material,List<Mesh> owned) {
            var vertices=new List<Vector3>();
            var triangles=new List<int>();
            var half=size*.5f;
            // Three rings give the front edge a real bevel and leave the rear face flat.
            float corner=Mathf.Min(half.x,half.y)*.30f;
            for(int ring=0;ring<3;ring++) {
                float x=half.x-(ring==0?bevel:0), y=half.y-(ring==0?bevel:0);
                float z=ring==0?-half.z:ring==1?-half.z+bevel:half.z;
                float c=Mathf.Min(corner,Mathf.Min(x,y)*.65f);
                vertices.AddRange(new[]{
                    new Vector3(-x+c,-y,z),new Vector3(-x,-y+c,z),new Vector3(-x,y-c,z),new Vector3(-x+c,y,z),
                    new Vector3(x-c,y,z),new Vector3(x,y-c,z),new Vector3(x,-y+c,z),new Vector3(x-c,-y,z)
                });
            }
            for(int i=1;i<7;i++) triangles.AddRange(new[]{0,i,i+1,16,17+i,16+i});
            for(int ring=0;ring<2;ring++) for(int i=0;i<8;i++) {
                int a=ring*8+i,b=ring*8+(i+1)%8;
                triangles.AddRange(new[]{a,a+8,b,b,a+8,b+8});
            }
            AddMesh(parent,name,position,material,owned,vertices,triangles);
        }

        static void BuildDiscs(Transform parent,string name,IEnumerable<Vector3> centers,float radius,
            Material material,List<Mesh> owned) {
            const int sides=12;
            var vertices=new List<Vector3>();
            var triangles=new List<int>();
            foreach(var center in centers) {
                int offset=vertices.Count;
                vertices.Add(center);
                for(int i=0;i<sides;i++) {
                    float angle=-i*Mathf.PI*2/sides;
                    vertices.Add(center+new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,0));
                    triangles.AddRange(new[]{offset,offset+1+i,offset+1+(i+1)%sides});
                }
            }
            AddMesh(parent,name,Vector3.zero,material,owned,vertices,triangles);
        }

        static void AddMesh(Transform parent,string name,Vector3 position,Material material,List<Mesh> owned,
            List<Vector3> vertices,List<int> triangles) {
            var flatVertices=new Vector3[triangles.Count];
            var indices=new int[triangles.Count];
            for(int i=0;i<indices.Length;i++) {
                flatVertices[i]=vertices[triangles[i]];
                indices[i]=i;
            }
            var mesh=new Mesh{name=name,vertices=flatVertices,triangles=indices};
            mesh.RecalculateNormals();
            owned.Add(mesh);
            var part=new GameObject(name);
            part.transform.SetParent(parent,false);
            part.transform.localPosition=position;
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
    }
}
