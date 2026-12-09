using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        internal static void PlaceVintner(FieldSession session)
        {
            var farm=new FarmLandscape(session.GetComponent<Farmyard>());
            var vines=farm.One("Vigna del Mulino");
            var site=Group(vines,"Adriano Vite · treading vat",Vector3.zero);
            var at=new Vector3(77.3f,0,30.7f);
            var ray=new Ray(at+Vector3.up*20,Vector3.down);
            foreach(var hill in farm.One("Pastures and hills").GetComponentsInChildren<MeshCollider>())
                if(hill.Raycast(ray,out var hit,25))at.y=Mathf.Max(at.y,hit.point.y);
            site.SetPositionAndRotation(at,Quaternion.Euler(0,235,0));
            var vat=site.gameObject.AddComponent<VineyardDancer>();
            var bounds=site.gameObject.AddComponent<CapsuleCollider>();
            bounds.radius=1.08f;bounds.height=2.22f;bounds.center=Vector3.up*1.07f;

            Transform Piece(Transform parent,string name,Vector3 p,Vector3 size,string pigment,PrimitiveType shape=PrimitiveType.Cube)=>
                farm.Part(parent,name,p,size,pigment,shape);
            Transform Oval(Transform parent,string name,Vector3 p,Vector3 size,string pigment)=>
                Piece(parent,name,p,size,pigment,PrimitiveType.Sphere);
            for(int i=0;i<28;i++){
                float a=i*360f/28;var q=Quaternion.Euler(0,a,0);
                var stave=Piece(site,"Oak stave",q*new Vector3(0,.38f,1.02f),new(.236f,.75f,.07f),i%4==1?"Leather":"Timber");
                stave.localRotation=q;
            }
            foreach(float y in new[]{.14f,.56f})for(int i=0;i<28;i++){
                var q=Quaternion.Euler(0,i*360f/28,0);
                var strap=Piece(site,"Iron hoop",q*new Vector3(0,y,1.06f),new(.245f,.045f,.023f),"Iron");
                strap.localRotation=q;
            }
            var winePaint=farm.One("Tractor and silage trailer").Find("Gearbox housing").GetComponent<MeshRenderer>().sharedMaterial;
            var must=Piece(site,"Grape must",new(0,.636f,0),new(2.01f,.033f,2.01f),"Tile",PrimitiveType.Cylinder);
            must.GetComponent<Renderer>().sharedMaterial=winePaint;
            var grapes=new System.Random(27);
            for(int i=0;i<84;i++){
                float a=(float)grapes.NextDouble()*2*Mathf.PI;
                float r=Mathf.Sqrt((float)grapes.NextDouble())*.94f;
                float size=.067f+(float)grapes.NextDouble()*.055f;
                var grape=Oval(site,"Crushed grapes",new(r*Mathf.Sin(a),.663f,r*Mathf.Cos(a)),new(size,size*.68f,size),i%3==0?"Ink":"Tile");
                if(i%3!=0)grape.GetComponent<Renderer>().sharedMaterial=winePaint;
            }
            Piece(site,"Tasting shelf",new(.83f,.84f,.37f),new(.57f,.065f,.44f),"Timber");
            Piece(site,"Earthenware tasting cup",new(.77f,.926f,.37f),new(.234f,.075f,.234f),"Ochre",PrimitiveType.Cylinder);
            var cup=Piece(site,"Wine in the cup",new(.77f,1.001f,.37f),new(.21f,.006f,.21f),"Tile",PrimitiveType.Cylinder);
            cup.GetComponent<Renderer>().sharedMaterial=winePaint;
            Piece(site,"Step",new(0,.14f,1.19f),new(.69f,.25f,.39f),"Timber");
            Piece(site,"Upper step",new(0,.37f,.98f),new(.70f,.14f,.30f),"Timber");

            var model=AssetDatabase.LoadAssetAtPath<GameObject>(GrandsonAuthoring.Folder+"Returning Grandson.prefab");
            var dancer=Object.Instantiate(model,site,false);
            dancer.name="Adriano Vite";var rig=dancer.GetComponent<GrandsonBody>();
            dancer.transform.localPosition=new(0,.64f,-.08f);
            foreach(var t in dancer.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
            foreach(var r in dancer.GetComponentsInChildren<MeshRenderer>(true)){
                string n=r.name;
                if(n=="Head" || n=="Torso" || n.StartsWith("Boot") || n.StartsWith("Shin") || n.StartsWith("Arm") || n.StartsWith("Forearm")){r.enabled=false;continue;}
                var pigment=n=="Torso"||n.StartsWith("Arm")?"Tile":n.StartsWith("Thigh")?"Ink":"Skin";
                r.sharedMaterial=farm.paints[pigment];
            }
            var neck=rig.torso.Find("Head");
            var portrait=farm.One("The restorer").Find("Painted portrait");
            var head=Object.Instantiate(portrait,neck,false);
            head.name="Vintner portrait";head.localPosition=new(0,.115f,.002f);head.localRotation=Quaternion.Euler(0,180,0);
            head.localScale=new(1.03f,1.13f,1.02f);
            Object.DestroyImmediate(head.Find("Hair and headwear").gameObject);
            var face=head.GetComponent<SkinnedMeshRenderer>();
            head.GetComponent<VillagePortrait>().Bind(face,null,null,1.2f);
            var costume=VintageClothes(face.sharedMaterial,rig.torso,head);
            for(int i=0;i<2;i++){
                int side=i==0?-1:1;
                costume(rig.shoulders[i],"Rolled sleeve",side);
                costume(rig.elbows[i],"Bare forearm",side);
                costume(rig.knees[i],"Bare calf",side);
                Oval(rig.ankles[i],"Bare heel",new(0,-.060f,0),new(.113f,.12f,.15f),"Skin");
                Oval(rig.ankles[i],"Bare foot",new(0,-.106f,.056f),new(.125f,.079f,.202f),"Skin");
                for(int j=0;j<5;j++)Oval(rig.ankles[i],"Toe",new(side*(-.044f+.021f*j),-.112f,.139f-.007f*j),Vector3.one*(.047f-.004f*j),"Skin");
            }
            var sprig=Group(site,"Ivory quadrifoglio in the wine",Vector3.zero);
            sprig.gameObject.AddComponent<MeshFilter>();sprig.gameObject.AddComponent<MeshRenderer>();
            sprig.localScale=Vector3.one*.47f;sprig.gameObject.SetActive(false);
            AudioClip Step(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Quadrifoglio/"+name+".wav");
            vat.Fit(rig,neck,rig.elbows[1].Find("Right wrist"),sprig,must,face,
                Step("GrapeTread"),Step("GrapeTap"),Step("GrapeStamp"));
            Object.DestroyImmediate(rig);
            var serialized=new SerializedObject(session);
            serialized.FindProperty("<Lore>k__BackingField.vintner").objectReferenceValue=vat;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
