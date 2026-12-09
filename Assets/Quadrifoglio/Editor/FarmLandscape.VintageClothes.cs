using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        // The same painted swatches as the other villagers, cut for the dancer's joint spacing.
        static Action<Transform,string,int> VintageClothes(Material atlas,Transform torso,Transform head)
        {
            const string path=GrandsonAuthoring.Folder+"Vendemmia garments.asset";
            var pieces=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m=>m.name);
            void Sew(string name,Action<TailoredMesh> pattern){
                if(pieces.ContainsKey(name))return;
                var cloth=new TailoredMesh();pattern(cloth);var mesh=cloth.Finish(name);
                if(pieces.Count==0)AssetDatabase.CreateAsset(mesh,path);
                else AssetDatabase.AddObjectToAsset(mesh,path);
                pieces.Add(name,mesh);
            }
            Sew("Harvest shirt",m=>{
                Vector4[] body={new(-.02f,.132f,.106f,0),new(.04f,.158f,.112f,0),new(.17f,.155f,.117f,0),
                    new(.31f,.183f,.122f,0),new(.406f,.208f,.116f,0),new(.45f,.179f,.092f,0),new(.49f,.073f,.069f,0)};
                m.Cut(34,0,body);
                m.Cut(24,0,new(.46f,.053f,.056f,0),new(.60f,.054f,.055f,0));
                m.Bib(24,body,new(.30f,-.003f,.003f),new(.407f,-.045f,.045f),new(.49f,-.056f,.056f));
                foreach(int side in new[]{-1,1})m.Panel(34,new(side*.052f,.49f,-.055f),new(side*.105f,.448f,-.074f),
                    new(side*.083f,.387f,-.114f),new(side*.033f,.431f,-.115f));
                m.Bib(6,body,new(.004f,-.131f,.131f),new(.025f,-.141f,.141f));
                for(int k=0;k<3;k++)m.Bead(6,new(0,.26f-k*.075f,-.123f),new(.004f,.004f,.0025f));
                m.Cord(19,new[]{new Vector3(-.041f,.43f,-.113f),new(0,.388f,-.128f),new(.041f,.43f,-.113f)},.0025f);
            });
            Sew("Felt fedora",m=>{
                Vector3 Brim(float a,float r)=>new(.189f*r*Mathf.Cos(a),.077f-.014f*r*r+.013f*r*r*Mathf.Cos(2*a),-.157f*r*Mathf.Sin(a));
                m.Grid(4,40,6,(i,j)=>Brim(j*Mathf.PI/20,1-.19f*i));
                m.Grid(2,40,6,(i,j)=>Brim(-j*Mathf.PI/20,1-.62f*i)-Vector3.up*.004f);
                m.Cut(6,0,new(.075f,.123f,.104f,0),new(.094f,.120f,.102f,0),new(.160f,.103f,.087f,.006f),new(.173f,.087f,.064f,.011f));
                m.Cut(15,0,new(.081f,.124f,.105f,0),new(.099f,.120f,.104f,0));
            });
            Sew("Rolled sleeve",m=>{
                m.Cut(34,0,new(-.214f,.061f,.061f,0),new(-.16f,.064f,.069f,0),new(-.06f,.072f,.075f,0),new(.015f,.065f,.065f,0),new(.045f,.041f,.046f,0));
                m.Cut(37,0,new(-.218f,.061f,.062f,0),new(-.20f,.068f,.067f,0),new(-.177f,.064f,.065f,0));
            });
            Sew("Bare forearm",m=>m.Cut(24,0,new(-.223f,.034f,.037f,0),new(-.17f,.035f,.038f,0),new(-.067f,.050f,.053f,0),new(.007f,.047f,.047f,0),new(.043f,.037f,.041f,0)));
            Sew("Bare calf",m=>{
                m.Cut(24,0,new(-.35f,.041f,.047f,0),new(-.24f,.042f,.049f,.005f),new(-.105f,.058f,.071f,.012f),new(.029f,.059f,.064f,0));
                m.Cut(6,0,new(-.087f,.064f,.069f,0),new(-.071f,.070f,.073f,0),new(.032f,.071f,.072f,0));
            });
            AssetDatabase.SaveAssetIfDirty(pieces["Harvest shirt"]);
            void Attach(Transform joint,string name,int side){
                var part=Group(joint,name,Vector3.zero);
                part.localRotation=name=="Harvest shirt"?Quaternion.Euler(0,180,0):
                    name=="Rolled sleeve"||name=="Bare forearm"?Quaternion.Euler(0,0,side*15):Quaternion.identity;
                part.gameObject.AddComponent<MeshFilter>().sharedMesh=pieces[name];
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=atlas;
            }
            Attach(torso,"Harvest shirt",0);Attach(head,"Felt fedora",0);
            return Attach;
        }
    }
}
