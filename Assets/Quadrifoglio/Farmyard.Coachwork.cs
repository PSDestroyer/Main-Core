#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class Farmyard
    {
        // Used both when authoring the farm and to dress its existing serialized vehicles.
        public void FinishVehicleCoachwork()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Coachwork belongs in the saved farm scene.");
            var nodes=GetComponentsInChildren<Transform>(true);
            var tractor=nodes.Single(t=>t.name=="Tractor and silage trailer");
            var mower=nodes.Single(t=>t.name=="Sickle-bar mower");
            var car=nodes.Single(t=>t.name=="Brookside racing special");
            Coachwork.FitFieldTyres(tractor,mower);
            var trim=new CoachworkPalette(Paintbox,tractor);
            var large=new Coachwork(tractor,trim);large.Tractor();large.TractorHardware();large.Bake();
            var small=new Coachwork(mower,trim);small.Mower();small.MowerHardware();small.Bake();
            if(car.Find("Long riveted bonnet")){
                var body=new Coachwork(car,trim,true);
                body.Roadster();body.RoadsterHardware();body.Bake();
            }
        }
    }

    sealed class CoachworkPalette
    {
        internal readonly Material red,wine,chrome,iron,ivory,green,leather;
        internal CoachworkPalette(PostcardPaint paint,Transform tractor)
        {
            var existing=tractor.Find("Italian coachwork");
            Material Existing(string name)=>existing?existing.Find(name)?.GetComponent<Renderer>().sharedMaterial:null;
            red=Existing("Rosso corsa lacquer") ?? paint.MachineMetal("Rosso corsa lacquer",new Color32(177,42,39,255),new Color32(181,134,110,255),.34f,.76f);
            wine=existing?tractor.Find("Gearbox housing").GetComponent<Renderer>().sharedMaterial: paint.MachineMetal("Oxblood wheel enamel",new Color32(108,30,35,255),new Color32(155,124,115,255),.40f,.67f);
            chrome=tractor.Find("Steering shaft").GetComponent<Renderer>().sharedMaterial;
            iron=tractor.Find("Chassis").GetComponent<Renderer>().sharedMaterial;
            ivory=paint.Get(Pigment.Linen);green=paint.Get(Pigment.Shutter);leather=paint.Get(Pigment.Leather);
        }
    }

    // Parts are drawn in metres looking down the bonnet toward +Z. The roadster faces -Z.
    // Static details share one baked mesh per finish; existing moving parts retain their pivots.
    sealed partial class Coachwork
    {
        readonly Transform vehicle,body;
        readonly CoachworkPalette p;
        readonly Dictionary<Material,Sheet> sheets=new();
        sealed class Sheet
        {
            internal readonly List<Vector3> points=new();
            internal readonly List<Vector2> uv=new();
            internal readonly List<int> indices=new();
        }
        internal Coachwork(Transform vehicle,CoachworkPalette palette,bool reverse=false)
        {
            this.vehicle=vehicle;p=palette;
            body=vehicle.Find("Italian coachwork");
            if(!body){body=new GameObject("Italian coachwork").transform;body.SetParent(vehicle,false);}
            if(reverse)body.localRotation=Quaternion.Euler(0,180,0);
        }

        void Surface(Material finish,int rows,int columns,Func<int,int,Vector3> point,bool closed=false)
        {
            if(!sheets.TryGetValue(finish,out var sheet))sheets.Add(finish,sheet=new Sheet());
            int start=sheet.points.Count;
            for(int r=0;r<rows;r++)for(int c=0;c<columns;c++){
                sheet.points.Add(point(r,c));sheet.uv.Add(new(c/(float)(columns-1),r/(float)(rows-1)));
            }
            for(int r=0;r<rows-1;r++)for(int c=0;c<(closed?columns:columns-1);c++){
                int a=start+r*columns+c,b=start+r*columns+(c+1)%columns;
                sheet.indices.AddRange(new[]{a,b,b+columns,a,b+columns,a+columns});
            }
        }
        // Each transverse station specifies longitudinal position, half-width, sill and crown.
        void Shell(Material finish,float power,Vector4[] stations,float x=0)
        {
            const int sides=32;
            Vector3 Point(int i,int j){
                Vector4 s=stations[i];float a=j*2*Mathf.PI/sides;
                float Curve(float v)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),power);
                return new(x+s.y*Curve(Mathf.Cos(a)),Mathf.Lerp(s.z,s.w,(Curve(Mathf.Sin(a))+1)*.5f),s.x);
            }
            Surface(finish,stations.Length,sides,Point,true);
            foreach(int i in new[]{0,stations.Length-1}){
                Vector3 center=new(x,(stations[i].z+stations[i].w)*.5f,stations[i].x);
                Surface(finish,2,sides,(r,c)=>r==1?center:Point(i,i==0?(sides-c)%sides:c),true);
            }
        }
        void Pipe(Material finish,float radius,params Vector3[] path)
        {
            const int sides=8;
            Vector3[] up=new Vector3[path.Length],across=new Vector3[path.Length];
            for(int i=0;i<path.Length;i++){
                var axis=(path[Math.Min(i+1,path.Length-1)]-path[Math.Max(i-1,0)]).normalized;
                Vector3 guide=i>0?up[i-1]:Mathf.Abs(axis.y)<.9f?Vector3.up:Vector3.forward;
                up[i]=Vector3.ProjectOnPlane(guide,axis).normalized;across[i]=Vector3.Cross(axis,up[i]);
            }
            Surface(finish,path.Length,sides,(i,j)=>{
                float a=j*2*Mathf.PI/sides;return path[i]+radius*(up[i]*Mathf.Cos(a)+across[i]*Mathf.Sin(a));
            },true);
        }
        void Oval(Material finish,Vector3 center,float rx,float ry,float depth)
        {
            const int sides=28;
            Surface(finish,6,sides,(i,j)=>{
                float a=j*2*Mathf.PI/sides,b=Mathf.PI*i/5;
                return center+new Vector3(rx*Mathf.Sin(b)*Mathf.Cos(a),ry*Mathf.Sin(b)*Mathf.Sin(a),-depth*Mathf.Cos(b));
            },true);
        }
        void Panel(Material finish,Vector3[] edge){
            var center=edge.Aggregate(Vector3.zero,(sum,v)=>sum+v)/edge.Length;
            Surface(finish,2,edge.Length,(i,j)=>i==0?edge[j]:center,true);
        }

        // The scudetto has a rounded crown, tapering flanks and a bright folded return.
        void Nose(float z,float bottom,float height,float halfWidth,float shoulders,int blades)
        {
            float[] levels={0,.045f,.18f,.38f,.60f,.80f,.92f,.974f,1};
            float[] widths={.045f,.18f,.36f,.59f,.80f,.96f,1,.93f,.72f};
            Vector3 Point(float x,float y,float lift=0)=>new(x*halfWidth,bottom+y*height,z+height*(.025f+.048f*(1-y))+lift);
            var edge=new List<Vector3>();
            for(int i=0;i<levels.Length;i++)edge.Add(Point(widths[i],levels[i]));
            for(int i=levels.Length-1;i>=0;i--)edge.Add(Point(-widths[i],levels[i]));
            Panel(p.iron,edge.ToArray());
            var piping=edge.Select(v=>v+Vector3.forward*.008f).ToList();piping.Add(piping[0]);
            Pipe(p.chrome,height*.023f,piping.ToArray());
            for(int i=1;i<=blades;i++){
                float y=.10f+i*.73f/(blades+1);
                int hi=Array.FindIndex(levels,v=>v>=y);
                float w=Mathf.Lerp(widths[hi-1],widths[hi],Mathf.InverseLerp(levels[hi-1],levels[hi],y));
                Pipe(p.chrome,height*.014f,Point(-w,y,.009f),Point(0,y+.013f,.018f),Point(w,y,.009f));
            }
            var crest=Point(0,1,.016f);float r=height*.108f;
            Oval(p.chrome,crest,r,r,r*.23f);
            Oval(p.ivory,crest+Vector3.forward*r*.21f,r*.78f,r*.78f,r*.10f);
            for(int j=0;j<4;j++){
                float a=(45+90*j)*Mathf.Deg2Rad;
                Oval(p.green,crest+new Vector3(Mathf.Cos(a)*r*.29f,Mathf.Sin(a)*r*.29f,r*.33f),r*.24f,r*.24f,r*.045f);
            }
            for(int sign=-1;sign<=1;sign+=2){
                Vector3 Wing(float x,float y)=>new(sign*x,bottom+y*height,z+.013f-(x-halfWidth)*.065f);
                var lip=new[]{Wing(halfWidth*1.08f,.78f),Wing(shoulders,.77f),Wing(shoulders*.97f,.63f),Wing(halfWidth*1.04f,.57f)};
                Panel(p.iron,sign>0?lip.Reverse().ToArray():lip);
                Pipe(p.chrome,height*.010f,lip[0],lip[1]);
                var step=Vector3.forward*.008f;
                Pipe(p.chrome,height*.007f,Vector3.Lerp(lip[0],lip[3],.57f)+step,Vector3.Lerp(lip[1],lip[2],.57f)+step);
            }
        }

        void Retire(params string[] names){
            foreach(var renderer in vehicle.GetComponentsInChildren<MeshRenderer>(true))
                if(Array.IndexOf(names,renderer.name)>=0)renderer.enabled=false;
        }
        void Enamel(string name,Material finish){
            foreach(var part in vehicle.GetComponentsInChildren<Renderer>(true))
                if(part.name==name)part.sharedMaterial=finish;
        }

        void CutterRails()
        {
            foreach(Transform node in vehicle)
                if(node.name=="Rail" && node.localPosition.z>0)node.GetComponent<Renderer>().sharedMaterial=p.iron;
            Enamel("End shoe",p.wine);
        }

        internal void Tractor()
        {
            CutterRails();
            Retire("Radiator shell","Recessed radiator","Chromed grille bar","Radiator core fin","Radiator badge");
            foreach(string name in new[]{"Bonnet","Rolled mudguard","Instrument cowl","Stamped rear shell","Instrument nacelle"})Enamel(name,p.red);
            Enamel("Gearbox housing",p.wine);Enamel("Headlamp bowl",p.chrome);
            Shell(p.red,.66f,new Vector4[]{new(1.35f,.45f,.66f,1.338f),new(1.48f,.437f,.665f,1.316f),new(1.535f,.413f,.68f,1.28f),new(1.56f,.392f,.70f,1.256f)});
            Nose(1.565f,.70f,.536f,.182f,.377f,5);
            for(int s=-1;s<=1;s+=2)
                Pipe(p.chrome,.012f,new(s*.22f,1.31f,1.36f),new(s*.19f,1.32f,1.13f),new(s*.13f,1.343f,.77f),new(s*.07f,1.366f,.40f));
        }
        internal void Mower()
        {
            CutterRails();
            Retire("Cooling fin","Workshop enamel plate");
            Enamel("Pressed engine cover",p.red);Enamel("Fuel tank",p.wine);
            Shell(p.red,.60f,new Vector4[]{new(.32f,.38f,.39f,.89f),new(.424f,.366f,.40f,.876f),new(.477f,.337f,.42f,.84f)});
            Nose(.483f,.455f,.332f,.133f,.306f,3);
            for(int s=-1;s<=1;s+=2){
                Pipe(p.chrome,.009f,new(s*.34f,.79f,.46f),new(s*.397f,.78f,.32f),new(s*.409f,.78f,.07f));
                for(int i=0;i<4;i++){
                    float z=-.29f+i*.062f;
                    Pipe(p.iron,.011f,new(s*.416f,.65f,z),new(s*.414f,.735f,z-.024f));
                }
            }
        }

        internal void Roadster()
        {
            Retire("Long riveted bonnet","Boat tail","Radiator surround","Radiator core","Cooling fin","Bonnet louvre","Hammered mudguard");
            Retire("Chassis rails","Turned rim","Spoke");Enamel("Acetylene lamp",p.chrome);
            var badge=vehicle.Find("BadgeMount");
            badge.SetLocalPositionAndRotation(new(.79f,1.011f,-1.265f),Quaternion.Euler(77,0,0));
            // Twin frame horns and curved bright bumper leave daylight beneath the radiator.
            for(int side=-1;side<=1;side+=2)
                Shell(p.iron,.48f,new Vector4[]{new(-1.48f,.056f,.375f,.54f),new(.91f,.055f,.37f,.55f),new(1.62f,.046f,.395f,.49f)},side*.39f);
            Pipe(p.chrome,.031f,new(-.58f,.435f,1.58f),new(-.45f,.435f,1.68f),new(0,.435f,1.73f),new(.45f,.435f,1.68f),new(.58f,.435f,1.58f));
            // Low torpedo body, a separate scuttle and a pointed boat tail around the open cockpit.
            Shell(p.red,.78f,new Vector4[]{new(-.018f,.535f,.52f,1.245f),new(.20f,.55f,.51f,1.29f),new(.51f,.548f,.50f,1.285f),
                new(1.05f,.53f,.49f,1.245f),new(1.44f,.49f,.50f,1.19f),new(1.60f,.453f,.52f,1.143f),new(1.675f,.422f,.55f,1.105f)});
            Shell(p.red,.82f,new Vector4[]{new(-1.82f,.078f,.67f,.72f),new(-1.62f,.27f,.57f,.87f),new(-1.23f,.446f,.51f,1.01f),
                new(-.85f,.514f,.50f,1.085f),new(-.69f,.515f,.51f,1.07f)});
            Pipe(p.chrome,.010f,new(0,.734f,-1.806f),new(0,.877f,-1.62f),new(0,1.02f,-1.23f),new(0,1.092f,-.85f));
            Nose(1.682f,.555f,.511f,.193f,.388f,5);
            for(int s=-1;s<=1;s+=2){
                Shell(p.red,.68f,new Vector4[]{new(-.76f,.065f,.54f,1.056f),new(-.51f,.074f,.52f,1.01f),new(-.22f,.078f,.51f,.985f),new(.075f,.076f,.52f,1.115f)},s*.467f);
                Pipe(p.leather,.021f,new(s*.465f,1.053f,-.74f),new(s*.465f,1.015f,-.51f),new(s*.465f,.99f,-.22f),new(s*.465f,1.115f,.065f));
                for(int j=0;j<8;j++){
                    float z=.52f+j*.09f,x=.551f-.036f*(z-.52f);
                    Pipe(p.iron,.014f,new(s*x,.84f,z),new(s*(x-.005f),.955f,z-.035f),new(s*(x-.014f),1.01f,z-.049f));
                }
                foreach(int axle in new[]{-1,1}){
                    WireWheel(s,axle);
                    var arch=new Vector4[19];
                    for(int j=0;j<arch.Length;j++){
                        float a=Mathf.Lerp(-1.18f,1.23f,j/(arch.Length-1f));
                        float y=.435f+.540f*Mathf.Cos(a);
                        arch[j]=new(axle*1.15f+.563f*Mathf.Sin(a),.177f+.034f*Mathf.Cos(a),y-.034f,y+.033f);
                    }
                    Shell(p.wine,.76f,arch,s*.79f);
                }
                Pipe(p.chrome,.016f,new(s*.552f,.68f,.20f),new(s*.54f,.666f,.76f),new(s*.483f,.67f,1.40f));
            }
        }
        void WireWheel(int side,int axle)
        {
            float z=axle*1.15f;
            Vector3 OnWheel(float depth,float radius,float angle)=>new(side*(.76f+depth),.43f+radius*Mathf.Sin(angle),z+radius*Mathf.Cos(angle));
            const int count=48;
            var rim=new Vector3[count+1];
            for(int j=0;j<=count;j++)rim[j]=OnWheel(.15f,.301f,j*2*Mathf.PI/count);
            Pipe(p.chrome,.015f,rim);
            // Crossed steel spokes run from the wheel lip to two flanges on the projecting hub.
            for(int j=0;j<28;j++){
                float a=j*2*Mathf.PI/28;
                Pipe(p.chrome,.007f,OnWheel(.15f,.296f,a),OnWheel(j%2==0?.174f:.203f,.061f,a+(j%2==0?.86f:-.86f)));
            }
            Surface(p.chrome,4,24,(i,j)=>{
                float depth=i switch{0=>.122f,1=>.175f,2=>.210f,_=>.218f};
                float radius=i switch{0=>.079f,1=>.070f,2=>.053f,_=>.001f};
                return OnWheel(depth,radius,-side*j*2*Mathf.PI/24);
            },true);
            for(int j=0;j<2;j++){
                float a=.48f+j*Mathf.PI;
                Pipe(p.chrome,.016f,OnWheel(.211f,.033f,a),OnWheel(.217f,.090f,a+.18f));
            }
        }

        internal void Bake()
        {
            foreach(var pair in sheets){
                string label=pair.Key.name.Replace(" / "," · ");
                var part=body.Find(label);
                if(!part){
                    part=new GameObject(label).transform;part.SetParent(body,false);
                    part.gameObject.AddComponent<MeshFilter>().sharedMesh=new Mesh{name=vehicle.name+" / "+pair.Key.name};
                    part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
                }
                var mesh=part.GetComponent<MeshFilter>().sharedMesh;
                mesh.Clear();mesh.SetVertices(pair.Value.points);mesh.SetUVs(0,pair.Value.uv);
                mesh.SetTriangles(pair.Value.indices,0);mesh.RecalculateNormals();
                UnityEditor.EditorUtility.SetDirty(mesh);
            }
        }
    }
}
#endif
