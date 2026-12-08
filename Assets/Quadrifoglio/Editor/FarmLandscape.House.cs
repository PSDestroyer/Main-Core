using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        internal static void TuscanHouse(Farmyard farm)
        {
            var pass=new FarmLandscape(farm);
            var house=pass.One("Farmhouse");
            if(house.Find("Casa colonica"))return;
            pass.DressHouse(house);
        }

        void DressHouse(Transform house)
        {
            var home=Group(house,"Casa colonica",Vector3.zero);
            foreach(var name in new[]{"Clay roof","Tile course","Bargeboard","Gable plaster","Clay chimney cap",
                "Porch roof","Porch post","Porch foot","Garden picket","Garden rail","Faded shutter","Shutter slat"})
                Drop(house,name);
            foreach(var name in new[]{"Window frame","Window glass","Window rail","Window mullion","Drawn linen curtain","Curtain tie"})
                foreach(var old in Children(house,name).Where(t=>t.localPosition.y>2.8f))Object.DestroyImmediate(old.gameObject);

            var roof=Group(home,"Hipped coppi roof",Vector3.zero);
            const float w=3.92f,d=2.61f,eave=3.41f,ridge=4.79f,end=1.38f;
            var fl=new Vector3(-w,eave,-d);var fr=new Vector3(w,eave,-d);
            var bl=new Vector3(-w,eave,d);var br=new Vector3(w,eave,d);
            var l=new Vector3(-end,ridge,0);var r=new Vector3(end,ridge,0);
            RoofField(roof,fl,fr,l,r);RoofField(roof,br,bl,r,l);
            RoofField(roof,bl,fl,l,l);RoofField(roof,fr,br,r,r);
            foreach(var pair in new[]{(fl,l),(bl,l),(fr,r),(br,r),(l,r)})HipCaps(roof,pair.Item1,pair.Item2);
            foreach(var pair in new[]{(fl,fr),(fr,br),(br,bl),(bl,fl)})
                Beam(roof,"Chestnut eaves",pair.Item1,pair.Item2,.095f,.13f,"Timber");
            FinishFittings(roof);

            var detail=Group(home,"House joinery and masonry",Vector3.zero);
            // A vented stack with a pitched cap sits over the kitchen hearth.
            var chimney=house.Find("Chimney");
            chimney.localPosition=new(2.07f,4.42f,1.27f);chimney.localScale=new(.54f,1.53f,.63f);
            Vector3 stack=new(2.07f,5.18f,1.27f);
            Part(detail,"Stack collar",stack,new(.69f,.12f,.77f),"Tile");
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                Part(detail,"Chimney cheek",stack+new Vector3(x*.213f,.18f,z*.26f),new(.13f,.28f,.14f),"Tile");
            Part(detail,"Flue shadow",stack+Vector3.up*.068f,new(.42f,.023f,.46f),"Ink");
            for(int s=-1;s<=1;s+=2)
                Part(detail,"Chimney weather cap",stack+new Vector3(s*.16f,.37f,0),new(.39f,.079f,.82f),"Tile").localEulerAngles=new(0,0,-s*18);

            foreach(float x in new[]{-2.1f,2.26f})
                HouseShutters(detail,new(x,1.87f,-2.42f),0,1.14f,1.23f);
            foreach(int s in new[]{-1,1})foreach(float z in new[]{-.95f,1.02f})
                HouseShutters(detail,new(s*3.68f,1.96f,z),-90*s,1.01f,1.14f);
            var rear=Group(home,"Kitchen windows",new(0,0,2.35f));rear.localRotation=Quaternion.Euler(0,180,0);
            foreach(float x in new[]{-1.95f,1.31f}){
                Casement(rear,new(x,1.76f,0),1.02f,1.13f);
                HouseShutters(rear,new(x,1.76f,-.09f),0,1.02f,1.13f);
            }
            FinishFittings(rear);
            var plinth=house.Find("Stone plinth");
            plinth.GetComponent<Renderer>().sharedMaterial=paints["Paving"];
            for(int s=-1;s<=1;s+=2){
                // The low walls stop at the existing opening in the garden path.
                float start=s<0?-3.78f:1.38f;
                for(int row=0;row<3;row++){
                    float run=0;
                    for(int j=0;run<2.65f-.02f;j++){
                        float span=Mathf.Min(2.65f-run,(j==0 && row==1)?.30f:.59f+.10f*Mathf.Cos(j+row));
                        var block=Part(detail,"Garden limestone",new(start+run+span*.5f,.087f+row*.143f,-5.33f),
                            new(span+.024f,.171f,.26f-row*.014f),"Paving");
                        Skin(block,stone);run+=span;
                    }
                }
            }
            FinishFittings(detail);
            HouseLoggia(home);
            HouseRainwater(house,home);
        }

        void HouseRainwater(Transform house,Transform home)
        {
            Drop(house,"Downpipe");
            var metal=Group(home,"Kitchen rainwater",Vector3.zero);
            var pipe=new Vector3[]{
                new(3.91f,3.36f,-2.15f),new(3.91f,3.25f,-2.15f),new(3.70f,3.08f,-2.15f),
                new(3.70f,1.01f,-2.15f),new(3.78f,.91f,-1.92f),new(3.78f,.91f,-1.66f)};
            MountMesh(metal,"Cast iron downpipe",Vector3.zero,FarmPropMeshes.Tube("Downpipe elbows",pipe,.045f),paints["Iron"]);
            var gutter=new[]{new Vector3(3.91f,3.36f,2.51f),new Vector3(3.91f,3.34f,-2.47f)};
            MountMesh(metal,"Eaves gutter",Vector3.zero,FarmPropMeshes.Tube("Eaves gutter",gutter,.065f),paints["Iron"]);
            foreach(float h in new[]{1.20f,2.92f})
                Part(metal,"Pipe bracket",new(3.65f,h,-2.15f),new(.19f,.033f,.125f),"Iron");
            FinishFittings(metal);
        }

        void HouseShutters(Transform room,Vector3 at,float yaw,float width,float height)
        {
            var joinery=Group(room,"Persiane",at);
            joinery.localRotation=Quaternion.Euler(0,yaw,0);
            float leaf=width*.405f;
            for(int s=-1;s<=1;s+=2){
                float x=s*(width*.5f+leaf*.5f+.048f);
                foreach(int side in new[]{-1,1}){
                    Part(joinery,"Shutter stile",new(x+side*(leaf*.5f-.022f),0,-.029f),new(.044f,height,.063f),"Shutter");
                    Part(joinery,"Shutter rail",new(x,side*(height*.5f-.04f),-.029f),new(leaf,.08f,.063f),"Shutter");
                }
                for(int i=0;i<10;i++){
                    float y=(i-4.5f)*(height-.16f)/10;
                    Part(joinery,"Angled louvre",new(x,y,-.038f),new(leaf-.061f,(height-.16f)*.094f,.044f),"Shutter")
                        .localRotation=Quaternion.Euler(-27,0,0);
                }
                Part(joinery,"Forged shutter dog",new(x+s*leaf*.28f,-height*.5f-.038f,-.048f),new(.042f,.088f,.035f),"Iron");
            }
            Part(joinery,"Limestone head",new(0,height*.5f+.076f,.005f),new(width+.29f,.12f,.15f),"Plaster");
            FinishFittings(joinery);
        }

        void HouseLoggia(Transform home)
        {
            var room=Group(home,"Garden loggia",Vector3.zero);
            const float z=-3.79f, spring=1.86f,top=2.66f;
            float[] piers={-3.32f,-1.26f,1.65f,3.34f};
            foreach(float x in piers){
                var p=Part(room,"Limewashed pier",new(x,1.095f,z),new(.226f,1.59f,.25f),"Plaster");
                var c=room.gameObject.AddComponent<BoxCollider>();c.center=new(x,.95f,z);c.size=new(.25f,1.90f,.27f);
                Part(room,"Column shoe",new(x,.16f,z),new(.32f,.32f,.34f),"Paving");
                Part(room,"Impost",p.localPosition+Vector3.up*.765f,new(.36f,.11f,.36f),"Plaster");
            }
            for(int k=1;k<piers.Length;k++){
                float left=piers[k-1],right=piers[k],cx=(left+right)*.5f;
                float radius=(right-left)*.5f-.11f;
                float rise=k==2?.68f:.51f;
                Vector2 Arc(float a,float pad)=>new(cx-(radius+pad)*Mathf.Cos(a),spring+(rise+pad)*Mathf.Sin(a));
                const int segments=17;
                var low=new Vector2[segments+3];var high=new Vector2[low.Length];
                low[0]=new(left,spring);low[low.Length-1]=new(right,spring);
                for(int i=0;i<=segments;i++)low[i+1]=Arc(i*Mathf.PI/segments,0);
                for(int i=0;i<low.Length;i++)high[i]=new(low[i].x,top);
                MountMesh(room,"Limewashed arcade",new(0,0,z),MasonryStrip("Arcade soffit",low,high,.25f),paints["Plaster"]);
                for(int i=0;i<segments;i++){
                    float a=(i+.055f)*Mathf.PI/segments,b=(i+.945f)*Mathf.PI/segments;
                    var brick=MasonryStrip("Arch brick",new[]{Arc(a,0),Arc(b,0)},new[]{Arc(a,.085f),Arc(b,.085f)},.054f);
                    MountMesh(room,"Brick arch trim",new(0,0,z-.134f),brick,paints["Tile"]);
                }
            }
            var a1=new Vector3(-3.62f,2.69f,-4.08f);var b1=new Vector3(3.63f,2.69f,-4.08f);
            var a2=new Vector3(-3.62f,3.21f,-2.28f);var b2=new Vector3(3.63f,3.21f,-2.28f);
            RoofField(room,a1,b1,a2,b2);
            float angle=Mathf.Atan2(.52f,1.80f)*Mathf.Rad2Deg;
            Part(room,"Porch decking",(a1+b2)*.5f-Vector3.up*.047f,new(7.24f,.088f,1.88f),"Timber").localRotation=Quaternion.Euler(-angle,0,0);
            for(int i=0;i<=12;i++){
                float x=-3.45f+.57f*i;
                Beam(room,"Exposed rafter",new(x,2.61f,-4.07f),new(x,3.14f,-2.30f),.09f,.10f,"Timber");
            }
            FinishFittings(room);
        }

        void HipCaps(Transform roof,Vector3 a,Vector3 b)
        {
            int count=Mathf.CeilToInt(Vector3.Distance(a,b)/.35f);
            for(int i=0;i<count;i++){
                var at=Vector3.Lerp(a,b,(i+.5f)/count)+Vector3.up*.066f;
                var cap=Disc(roof,"Overlapping hip cap",at,.096f,Vector3.Distance(a,b)/count+.015f,"Tile");
                cap.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            }
        }

        // Clip each tile course to the hip while keeping the channels parallel from ridge to gutter.
        void RoofField(Transform root,Vector3 left,Vector3 right,Vector3 topLeft,Vector3 topRight,float tileWidth=.21f)
        {
            var verts=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            Vector3 along=(right-left).normalized;
            int courses=Mathf.CeilToInt(Vector3.Distance((left+right)*.5f,(topLeft+topRight)*.5f)/.32f);
            int strips=Mathf.CeilToInt(Vector3.Distance(left,right)/tileWidth)*6;
            for(int row=0;row<courses;row++){
                int start=verts.Count;
                for(int line=0;line<3;line++){
                    float t=(row+(line==2?1:0))/(float)courses;
                    var a=Vector3.Lerp(left,topLeft,t);var b=Vector3.Lerp(right,topRight,t);
                    float min=Vector3.Dot(a-left,along),max=Vector3.Dot(b-left,along);
                    for(int i=0;i<=strips;i++){
                        float coord=Mathf.Clamp(Vector3.Distance(left,right)*i/strips,min,max);
                        float crown=.157f*tileWidth*(1+Mathf.Cos(coord*2*Mathf.PI/tileWidth));
                        verts.Add(a+along*(coord-min)+Vector3.up*(crown+(line==1?.026f:0)));
                        uv.Add(new(coord,t*courses*.32f));
                        if(line==0 || i==0)continue;
                        int d=start+line*(strips+1)+i,c=d-1,b0=d-strips-1,a0=b0-1;
                        tris.AddRange(new[]{a0,c,b0,b0,c,d});
                    }
                }
            }
            var mesh=new Mesh{name="Tapered terracotta courses"};
            mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
            MountMesh(root,"Coppi",Vector3.zero,mesh,paints["Tile"]);
        }
    }
}
