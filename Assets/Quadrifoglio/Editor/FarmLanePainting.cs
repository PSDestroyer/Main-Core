using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Quadrifoglio.Editor
{
    // One mask on the pasture gives every fork a single surface, including the shoulders.
    internal sealed class FarmLanePainting
    {
        readonly List<(Vector2 a,Vector2 b,float width,bool cart)> segments=new();
        Vector2 min=new(float.MaxValue,float.MaxValue),max=new(float.MinValue,float.MinValue);
        internal FarmLanePainting(Farmyard farm)
        {
            foreach(var (line,width,cart) in farm.LandscapeRoutes()){
                for(int i=1;i<line.Length;i++){
                    Vector2 a=new(line[i-1].x,line[i-1].z),b=new(line[i].x,line[i].z);
                    segments.Add((a,b,width,cart));
                    min=Vector2.Min(min,Vector2.Min(a,b)-Vector2.one*(width+1));
                    max=Vector2.Max(max,Vector2.Max(a,b)+Vector2.one*(width+1));
                }
            }
        }

        static float Distance(Vector2 p,Vector2 a,Vector2 b){
            var ab=b-a;
            return (p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude)).magnitude;
        }
        internal float Clearance(Vector3 p){
            float nearest=float.MaxValue;
            foreach(var (a,b,w,_) in segments)nearest=Mathf.Min(nearest,Distance(new(p.x,p.z),a,b)-w);
            return nearest;
        }
        internal void Bake(Material pasture,string folder)
        {
            const int density=10;
            int width=Mathf.CeilToInt((max.x-min.x)*density),height=Mathf.CeilToInt((max.y-min.y)*density);
            var pixels=new Color32[width*height];
            foreach(var (a,b,r,cart) in segments){
                Vector2 lo=(Vector2.Min(a,b)-min-Vector2.one*(r+.4f))*density;
                Vector2 hi=(Vector2.Max(a,b)-min+Vector2.one*(r+.4f))*density;
                for(int y=Mathf.Max(0,(int)lo.y);y<Mathf.Min(height,Mathf.CeilToInt(hi.y));y++)
                    for(int x=Mathf.Max(0,(int)lo.x);x<Mathf.Min(width,Mathf.CeilToInt(hi.x));x++){
                        Vector2 p=min+new Vector2(x+.5f,y+.5f)/density;
                        float d=Distance(p,a,b);
                        float drift=(Mathf.PerlinNoise(p.x*1.6f+37,p.y*1.6f+91)-.5f)*.18f;
                        float coverage=Mathf.SmoothStep(0,1,Mathf.InverseLerp(r+.14f,r-(cart?.49f:.21f),d+drift));
                        ref var c=ref pixels[y*width+x];
                        c.r=(byte)Mathf.Max(c.r,Mathf.RoundToInt(coverage*255));
                        if(cart){
                            // Measure against the whole centre-line network before painting either rut.
                            float depth=1-Mathf.Clamp01((d+drift*.25f)/r);
                            c.g=(byte)Mathf.Max(c.g,Mathf.RoundToInt(depth*255));
                        }
                        c.a=255;
                    }
            }
            for(int i=0;i<pixels.Length;i++){
                float band=(pixels[i].g/255f-.57f)/.078f;
                pixels[i].g=(byte)Mathf.RoundToInt(255*Mathf.Exp(-band*band));
            }
            var tex=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
            tex.SetPixels32(pixels);tex.Apply();
            string path=folder+"/Painted lanes.png";
            File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.sRGBTexture=false;
            importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;
            importer.alphaSource=TextureImporterAlphaSource.None;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;
            importer.SaveAndReimport();
            pasture.SetTexture("_Lanes",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            pasture.SetVector("_LaneBounds",new(min.x,min.y,(float)density/width,(float)density/height));
            EditorUtility.SetDirty(pasture);
        }
    }
}
