using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    // Both faces share the same printed drums and the same transaction.
    [System.Serializable]
    internal sealed class PetrolRegister
    {
        PetrolRegister(){}

        const float Width=.99f, Height=.72f, Radius=.214f, Window=.125f;
        const int Digits=5;
        [SerializeField] Transform[] rollers=new Transform[4*Digits];
        readonly Mesh face,drum;
        readonly int[] totals=new int[2];
        readonly float[] readings=new float[2];
        bool moving;

        public PetrolRegister(Transform pump,Material print,Material dark,Material brass)
        {
            face=Fascia();drum=DigitDrum();
            for(int side=0;side<2;side++){
                var head=new GameObject("Mechanical register").transform;
                head.SetParent(pump,false);head.localPosition=new(0,1.57f,side==0?-.332f:.332f);
                head.localRotation=Quaternion.Euler(0,side*180,0);
                Panel(head,"Register surround",new(0,0,-.024f),new(1.035f,.76f,.06f),brass);
                Panel(head,"Counter recess",new(0,0,-.065f),new(.95f,.66f,.014f),dark);
                Part(head,"Enamel fascia",face,print).localPosition=Vector3.back*.116f;
                var tariff=new GameObject("Tariff").AddComponent<TextMesh>();
                tariff.transform.SetParent(head,false);tariff.transform.localPosition=new(0,-.307f,-.117f);
                tariff.text=HarvestLedger.Money(HarvestLedger.FuelPrice)+" / L";tariff.anchor=TextAnchor.MiddleCenter;
                tariff.fontSize=48;tariff.characterSize=.011f;tariff.color=new Color32(34,55,51,255);
                for(int row=0;row<2;row++){
                    float y=row==0?.126f:-.165f;
                    int decimalAfter=row==0?2:3;
                    for(int j=0;j<Digits;j++){
                        float x=-.314f+j*.148f+(j>=decimalAfter?.041f:0);
                        var t=Part(head,(row==0?"Litres":"Price")+" drum "+(j+1),drum,print);
                        t.localPosition=new(x,y,Radius-.106f);rollers[(side*2+row)*Digits+j]=t;
                    }
                    float dotX=-.314f+(decimalAfter-.5f)*.148f+.0205f;
                    Panel(head,"Decimal point",new(dotX,y-.035f,-.107f),new(.024f,.024f,.005f),brass);
                }
            }
        }

        public void Begin()
        {
            for(int row=0;row<2;row++){totals[row]=0;readings[row]=0;Pose(row,0);}
            moving=false;
        }
        public void SetDelivery(float litres,int cents)
        {
            totals[0]=Mathf.RoundToInt(litres*1000f);totals[1]=cents;moving=true;
        }
        public void Tick(float dt)
        {
            if(!moving)return;
            moving=false;
            for(int row=0;row<2;row++){
                float delta=totals[row]-readings[row];
                readings[row]=delta<.075f?totals[row]:Mathf.Lerp(readings[row],totals[row],1-Mathf.Exp(-21*dt));
                Pose(row,readings[row]);moving|=readings[row]!=totals[row];
            }
        }
        void Pose(int row,float value)
        {
            for(int j=Digits-1,place=1;j>=0;j--,place*=10){
                float whole=Mathf.Floor(value/place);
                // The next wheel advances only during the last unit before a carry.
                float carry=Mathf.Clamp01(value-whole*place-(place-1));
                var turn=Quaternion.AngleAxis(-36*(whole%10+carry),Vector3.right);
                for(int side=0;side<2;side++)rollers[(side*2+row)*Digits+j].localRotation=turn;
            }
        }
        public void Dispose(){Object.Destroy(face);Object.Destroy(drum);}

        static Transform Part(Transform parent,string name,Mesh mesh,Material mat)
        {
            var o=new GameObject(name);o.transform.SetParent(parent,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;return o.transform;
        }
        static void Panel(Transform p,string name,Vector3 at,Vector3 size,Material mat)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;
            o.transform.SetParent(p,false);o.transform.localPosition=at;o.transform.localScale=size;
            o.GetComponent<Collider>().enabled=false;o.GetComponent<Renderer>().sharedMaterial=mat;
        }
        static Mesh Fascia()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            void Rect(float x0,float y0,float x1,float y1){
                int i=v.Count;
                foreach(var p in new[]{new Vector2(x0,y0),new Vector2(x0,y1),new Vector2(x1,y1),new Vector2(x1,y0)}){
                    v.Add(p);uv.Add(new((385+(p.x/Width+.5f)*638)/1024,(1+(p.y/Height+.5f)*382)/512));}
                tris.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            float x=Width*.5f,h=Height*.5f,gap=Window*.5f;
            Rect(-x,-h,x,-.165f-gap);Rect(-x,-.165f+gap,x,.126f-gap);Rect(-x,.126f+gap,x,h);
            foreach(float y in new[]{-.165f,.126f}){Rect(-x,y-gap,-.397f,y+gap);Rect(.397f,y-gap,x,y+gap);}
            var mesh=new Mesh{name="Enamel face with roller windows"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();return mesh;
        }
        static Mesh DigitDrum()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            for(int digit=0;digit<10;digit++){
                int first=v.Count;
                for(int k=0;k<=4;k++){
                    float f=k*.25f,angle=(digit+f-.5f)*2*Mathf.PI/10;
                    for(int side=0;side<2;side++){
                        v.Add(new((side-.5f)*.145f,Radius*Mathf.Sin(angle),-Radius*Mathf.Cos(angle)));
                        uv.Add(new((digit*100+2+side*96)/1024f,(387+f*122)/512f));
                    }
                    int n=first+2*k;if(k>0)tris.AddRange(new[]{n-2,n,n+1,n-2,n+1,n-1});
                }
            }
            var mesh=new Mesh{name="Ten-number drum"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();return mesh;
        }
    }
}
