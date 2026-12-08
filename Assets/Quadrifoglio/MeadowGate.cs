using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    internal sealed class MeadowGate : MonoBehaviour
    {
        [SerializeField] int index;
        [SerializeField] CloverField field;
        [SerializeField] Transform hinge;
        Mesh rails;
        float swing;
        public string Prompt=>field.GatePrompt(index);

        public bool Open()
        {
            if(!field.TryOpen(index))return false;
            enabled=true;return true;
        }

        public void Assemble(int number,CloverField crops,Mesh cube,Material wood,Material iron,Material ink)
        {
            field=crops;index=number;
            var parcel=crops.Meadows.Parcels[index];
            transform.position=parcel.Entrance;
            GameObject Board(Transform parent,string name,Vector3 local,Vector3 size,Material mat,bool solid){
                var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;
                o.transform.SetParent(parent,false);o.transform.localPosition=local;o.transform.localScale=size;
                o.GetComponent<Renderer>().sharedMaterial=mat;o.GetComponent<BoxCollider>().enabled=solid;return o;
            }
            hinge=new GameObject("Gate hinge").transform;hinge.SetParent(transform,false);hinge.localPosition=Vector3.left*3.6f;
            for(int i=0;i<3;i++)Board(hinge,"Gate rail",new(3.6f,.34f+i*.38f,0),new(7.13f,.15f,.13f),iron,false);
            for(int i=0;i<=4;i++)Board(hinge,"Gate stile",new(.07f+i*1.76f,.68f,0),new(.1f,1.12f,.14f),iron,false);
            var hit=hinge.gameObject.AddComponent<BoxCollider>();hit.center=new(3.6f,.68f,0);hit.size=new(7.2f,1.36f,.22f);
            for(int s=-1;s<=1;s+=2)Board(transform,"Hinge post",new(s*3.7f,.77f,0),new(.21f,1.55f,.22f),wood,true);
            // Merge the perimeter rails and posts into one render mesh per field and five solid spans.
            var runs=new GameObject("Fences - "+parcel.Name);runs.transform.SetParent(transform.parent,false);
            var boxes=new List<CombineInstance>();
            void Timber(Vector3 at,Quaternion rotation,Vector3 scale){
                boxes.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(at,rotation,scale)});
            }
            void Span(Vector3 a,Vector3 b){
                float length=Vector3.Distance(a,b);if(length<.01f)return;
                var dir=(b-a)/length;var turn=Quaternion.LookRotation(dir);
                var mid=(a+b)*.5f;
                for(int j=0;j<2;j++)Timber(mid+Vector3.up*(.44f+.52f*j),turn,new(.09f,.11f,length));
                int posts=Mathf.CeilToInt(length/4);
                for(int j=0;j<=posts;j++)Timber(Vector3.Lerp(a,b,(float)j/posts)+Vector3.up*.57f,turn,new(.14f,1.14f,.14f));
                var block=new GameObject("Fence span").AddComponent<BoxCollider>();
                block.transform.SetParent(runs.transform,false);block.transform.SetPositionAndRotation(mid+Vector3.up*.55f,turn);
                block.size=new(.15f,1.1f,length);
            }
            var r=parcel.Bounds;float x=r.xMin-.45f,z=r.yMin-.45f,X=r.xMax+.45f,Z=r.yMax+.45f;
            Vector3[] corners={new(x,0,z),new(X,0,z),new(X,0,Z),new(x,0,Z)};
            for(int j=0;j<4;j++){
                var a=corners[j];var b=corners[(j+1)%4];
                if(j==0){
                    var along=(b-a).normalized;
                    Span(a,transform.position-along*3.7f);Span(transform.position+along*3.7f,b);
                }else Span(a,b);
            }
            rails=new Mesh{name=parcel.Name+" rails"};rails.CombineMeshes(boxes.ToArray());
            runs.AddComponent<MeshFilter>().sharedMesh=rails;runs.AddComponent<MeshRenderer>().sharedMaterial=wood;
            enabled=false;
        }
        void Update(){
            swing=Mathf.MoveTowards(swing,1,Time.deltaTime*1.65f);
            // Park the open leaf along the fence, clear of the trailer's turning path.
            hinge.localRotation=Quaternion.Euler(0,-179*Mathf.SmoothStep(0,1,swing),0);
            if(swing>=1)enabled=false;
        }
        void OnDestroy(){if(rails)Destroy(rails);}
    }

    public sealed partial class Farmyard
    {
        void BuildFieldGate(int number,Material wood){
            var gate=new GameObject("Field gate - "+Field.Meadows.Parcels[number].Name).AddComponent<MeadowGate>();
            gate.transform.SetParent(transform,false);
            gate.Assemble(number,Field,Plot.GetComponent<MeshFilter>().sharedMesh,wood,Colour(Pigment.Shutter),Colour(Pigment.Ink));

        }
    }
}
