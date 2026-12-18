using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

// The lattice is baked once on import. Each sample is a single linear byte.
// Texture filtering performs the eight-corner interpolation for StationIndustrial.
[ScriptedImporter(1, "shiftgrain")]
public sealed class ResidenceGrain : ScriptedImporter {
    [System.Serializable]
    sealed class Settings { public int width, height, depth; }

    static float Frac(float x) => x-Mathf.Floor(x);
    static float Axis(int index,float offset) => Frac(index*.3183099f+offset)*17f;
    static bool Valid(int size) => Mathf.IsPowerOfTwo(size) && size>=16 && size<=128;

    public override void OnImportAsset(AssetImportContext ctx) {
        var size=JsonUtility.FromJson<Settings>(File.ReadAllText(ctx.assetPath));
        if(size==null || !Valid(size.width) || !Valid(size.height) || !Valid(size.depth))
            throw new InvalidDataException("Expected power-of-two lattice dimensions from 16 through 128.");
        var buffer=new byte[size.width*size.height*size.depth];
        int k=0;
        for(int z=0;z<size.depth;z++){
            // The building extends along -Z. Preserve the original integer samples
            // around Z=0 and through the first complete length of the residence.
            float c=Axis(z==0?0:z-size.depth,.73f);
            for(int y=0;y<size.height;y++){
                float b=Axis(y,.37f);
                for(int x=0;x<size.width;x++){
                    float a=Axis(x,.11f);
                    float value=Frac(a*b*c*(a+b+c));
                    buffer[k++]=(byte)Mathf.RoundToInt(value*255);
                }
            }
        }
        var texture=new Texture3D(size.width,size.height,size.depth,TextureFormat.R8,false) {
            name="Residence grain",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear,anisoLevel=0
        };
        texture.SetPixelData(buffer,0);
        texture.Apply(false,true);
        ctx.AddObjectToAsset("Grain",texture);
        ctx.SetMainObject(texture);
    }
}
