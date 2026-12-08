using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class Farmyard
    {
        readonly Mesh[] crowns=new Mesh[3];
        Mesh vergeMesh, laneMesh, awningMesh;
        Material canopyPaint;

        Material Colour(Pigment pigment) => Paintbox.Get(pigment);

        void Cottage(Vector3 centre)
        {
            int firstPart=transform.childCount;
            var plaster=Colour(Pigment.Plaster); var blue=Colour(Pigment.Shutter);
            var tiles=Colour(Pigment.Tile); var timber=Colour(Pigment.Timber);
            var linen=Colour(Pigment.Linen); var ink=Colour(Pigment.Ink);
            void Board(string name,Vector3 offset,Vector3 size,Material material,float tilt=0)
            {
                var board=Box(name,centre+offset,size,material);
                board.transform.rotation=Quaternion.Euler(0,0,tilt);
            }
            Box("Peach farmhouse",centre+new Vector3(0,1.7f,0),new(7.2f,3.4f,4.6f),plaster,true);
            // Stepped courses close the end gables under the pitched roof.
            for(int i=0;i<10;i++)
                Board("Gable plaster",new(0,3.48f+i*.16f,0),new(7.1f-i*.69f,.18f,4.58f),plaster);
            for(int side=-1;side<=1;side+=2) {
                Board("Clay roof",new(side*1.99f,4.13f,0),new(4.44f,.20f,5.22f),tiles,-side*24);
                for(int row=0;row<5;row++)
                    Board("Tile course",new(side*(.25f+row*.84f),5.04f-row*.374f,0),new(.10f,.12f,5.25f),tiles,-side*24);
                Board("Bargeboard",new(side*1.99f,4.11f,-2.62f),new(4.43f,.13f,.09f),linen,-side*24);
            }
            Board("Chimney",new(2.07f,4.56f,1.27f),new(.54f,1.96f,.63f),plaster);
            Board("Clay chimney cap",new(2.07f,5.56f,1.27f),new(.68f,.18f,.77f),tiles);
            Board("Blue front door",new(.27f,1.07f,-2.32f),new(1.09f,2.14f,.10f),blue);
            Board("Lintel",new(.27f,2.2f,-2.36f),new(1.42f,.15f,.18f),timber);
            Board("Brass knob",new(.65f,1.02f,-2.40f),new(.085f,.085f,.055f),linen);
            foreach(float x in new[]{-2.1f,2.26f,0f}) {
                float y=x==0?3.54f:1.87f, size=x==0?.72f:1;
                Board("Window frame",new(x,y,-2.34f),new(1.16f*size,1.25f*size,.1f),linen);
                Board("Window glass",new(x,y,-2.405f),new(.98f*size,1.07f*size,.04f),ink);
                Board("Window mullion",new(x,y,-2.44f),new(.055f,1.08f*size,.035f),linen);
                Board("Window rail",new(x,y,-2.44f),new(.98f*size,.05f,.035f),linen);
                if(x!=0){
                    Board("Window box",new(x,y-.75f,-2.49f),new(1.48f,.25f,.31f),tiles);
                    for(int j=-2;j<=2;j++){
                        Shape("Window herbs",PrimitiveType.Sphere,centre+new Vector3(x+j*.25f,y-.55f,-2.51f),new(.32f,.23f,.20f),Colour(Pigment.Orchard));
                        Shape("Geranium",PrimitiveType.Sphere,centre+new Vector3(x+j*.25f-.05f,y-.45f+.04f*(j%2),-2.55f),new(.17f,.13f,.14f),tiles);
                    }
                }
                for(int side=-1;side<=1;side+=2) {
                    float sx=x+side*.83f*size;
                    Board("Faded shutter",new(sx,y,-2.37f),new(.43f*size,1.21f*size,.10f),blue,side*2);
                    for(int k=-1;k<=1;k++)
                        Board("Shutter slat",new(sx,y+k*.32f*size,-2.43f),new(.38f*size,.045f,.025f),blue);
                }
            }
            for(int side=-1;side<=1;side+=2)foreach(float z in new[]{-.95f,1.02f}){
                Board("Side window",new(side*3.61f,1.96f,z),new(.08f,1.12f,1.00f),ink);
                Board("Window sill",new(side*3.65f,1.36f,z),new(.15f,.09f,1.18f),linen);
                Board("Cross rail",new(side*3.67f,1.99f,z),new(.04f,.07f,1f),linen);
                Board("Mullion",new(side*3.67f,1.96f,z),new(.04f,1.12f,.07f),linen);
            }
            var house=new GameObject("Farmhouse").transform;house.position=centre;
            for(int i=transform.childCount-1;i>=firstPart;i--)transform.GetChild(i).SetParent(house,true);
            house.SetParent(transform,true);house.rotation=Quaternion.Euler(0,27,0);house.localScale=Vector3.one*1.34f;
        }

        void DressFarm()
        {
            Cottage(new(-.5f,0,29.5f));
            var blue=Colour(Pigment.Shutter); var tile=Colour(Pigment.Tile); var pale=Colour(Pigment.Ochre);
            var wood=Colour(Pigment.Timber); var ink=Colour(Pigment.Ink);
            // Open front leaves the story rabbit, feeding trough and sale animation visible.
            Box("Rabbit hutch back",new(4.22f,.65f,10.05f),new(3.35f,1.30f,.13f),blue);
            for(int side=-1;side<=1;side+=2) {
                Box("Hutch upright",new(4.22f+side*1.58f,.72f,9.0f),new(.11f,1.44f,.11f),wood);
                Box("Hutch side",new(4.22f+side*1.61f,.28f,9.55f),new(.10f,.56f,1.10f),pale);
            }
            for(int side=-1;side<=1;side+=2){
                var slope=Box("Hutch tiles",new(4.22f,1.63f,9.50f+side*.46f),new(3.70f,.10f,1.08f),tile);
                slope.transform.rotation=Quaternion.Euler(side*23,0,0);
                Box("Hutch fascia",new(4.22f,1.41f,9.50f+side*.95f),new(3.71f,.14f,.075f),pale);
                for(int j=0;j<3;j++)
                    Box("Hutch slat",new(4.22f+side*1.60f,.77f+j*.19f,9.55f),new(.08f,.075f,1.08f),pale);
                Box("Awning post",ToolCounter+new Vector3(side*1.78f,1.40f,.87f),new(.12f,2.80f,.12f),wood);
            }
            Box("Hutch ridge",new(4.22f,1.86f,9.50f),new(3.78f,.105f,.14f),tile);
            // Front decoration sits behind the existing lettering.
            Box("Counter skirting",Counter+new Vector3(0,.16f,.032f),new(3.0f,.095f,.03f),wood);
            for(int side=-1;side<=1;side+=2){
                Box("Counter trim",Counter+new Vector3(side*1.42f,.52f,.034f),new(.075f,.82f,.029f),pale);
                Box("Sign screw",Counter+new Vector3(side*.83f,.68f,.031f),new(.034f,.034f,.027f),pale);
            }
            Awning();
            var nose=Shape("Grandpa's nose",PrimitiveType.Sphere,new(1,1.95f,9.30f),new(.12f,.14f,.13f),Colour(Pigment.Skin));
            nose.transform.SetParent(Grandpa,true);
            var moustache=Shape("Grandpa's moustache",PrimitiveType.Sphere,new(1,1.885f,9.285f),new(.27f,.077f,.10f),Colour(Pigment.Linen));
            moustache.transform.SetParent(Grandpa,true);
            var band=Shape("Hat ribbon",PrimitiveType.Cylinder,new(1,2.219f,9.55f),new(.50f,.024f,.46f),ink);
            band.transform.SetParent(Grandpa,true);
            for(int side=-1;side<=1;side+=2){
                var brow=Shape("Silver eyebrow",PrimitiveType.Sphere,new(1+side*.082f,2.024f,9.332f),new(.1f,.029f,.034f),Colour(Pigment.Linen));
                brow.transform.SetParent(Grandpa,true);brow.transform.rotation=Quaternion.Euler(0,0,side*8);
                var strap=Box("Overall strap",new(1+side*.15f,1.47f,9.314f),new(.091f,.39f,.07f),blue);
                strap.transform.rotation=Quaternion.Euler(-15,0,side*9);strap.transform.SetParent(Grandpa,true);
            }
            MakeVerges();
        }

        void Awning()
        {
            const int stripes=11,depthSteps=5,hemSteps=6;
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var indices=new[]{new List<int>(),new List<int>()};
            void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int stripe){
                int k=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                uv.Add(new(0,0));uv.Add(new(0,1));uv.Add(new(1,1));uv.Add(new(1,0));
                var t=indices[stripe%2];
                t.Add(k);t.Add(k+3);t.Add(k+1);t.Add(k+1);t.Add(k+3);t.Add(k+2);
                t.Add(k);t.Add(k+1);t.Add(k+3);t.Add(k+1);t.Add(k+2);t.Add(k+3);
            }
            Vector3 Cloth(float x,float v)=>new(x,3.12f-.45f*v-.13f*Mathf.Sin(Mathf.PI*v)+.034f*Mathf.Cos(x*7.8f)*v,1.06f-v*1.94f);
            for(int j=0;j<stripes;j++){
                float left=-2.05f+j*4.1f/stripes,right=-2.05f+(j+1)*4.1f/stripes;
                for(int n=0;n<depthSteps;n++){
                    float v=n/(float)depthSteps,w=(n+1f)/depthSteps;
                    Panel(Cloth(left,v),Cloth(left,w),Cloth(right,w),Cloth(right,v),j);
                }
                for(int n=0;n<hemSteps;n++){
                    float u=n/(float)hemSteps,v=(n+1f)/hemSteps;
                    var a=Cloth(Mathf.Lerp(left,right,u),1);var b=Cloth(Mathf.Lerp(left,right,v),1);
                    Panel(a,a+Vector3.down*(.115f+.075f*Mathf.Sin(u*Mathf.PI)),b+Vector3.down*(.115f+.075f*Mathf.Sin(v*Mathf.PI)),b,j);
                }
            }
            awningMesh=new Mesh{name="Striped scalloped canvas"};awningMesh.SetVertices(vertices);awningMesh.SetUVs(0,uv);
            awningMesh.subMeshCount=2;awningMesh.SetTriangles(indices[0],0);awningMesh.SetTriangles(indices[1],1);
            var normals=new Vector3[vertices.Count];
            for(int i=0;i<normals.Length;i+=4){
                var n=Vector3.Cross(vertices[i+1]-vertices[i],vertices[i+3]-vertices[i]).normalized;
                if(n.y<-.1f || n.z>.9f)n=-n;
                for(int j=0;j<4;j++)normals[i+j]=n;
            }
            awningMesh.normals=normals;
            var cloth=new GameObject("Canvas canopy");cloth.transform.SetParent(transform,false);cloth.transform.position=ToolCounter;
            cloth.AddComponent<MeshFilter>().sharedMesh=awningMesh;
            cloth.AddComponent<MeshRenderer>().sharedMaterials=new[]{Colour(Pigment.Tile),Colour(Pigment.Linen)};
        }

        void Canopy(string name,Vector3 centre,Vector3 size,int index)
        {
            int variety=index%crowns.Length;
            var obj=new GameObject(name);obj.transform.SetParent(transform,false);
            obj.transform.position=centre;
            obj.transform.rotation=Quaternion.Euler(2*Mathf.Sin(index),index*71,4*Mathf.Cos(index));
            var dimensions=size*(1+.17f*Mathf.Sin(index*5.48f));
            dimensions.y=centre.y/1.15f;obj.transform.localScale=dimensions;
            obj.AddComponent<MeshFilter>().sharedMesh=crowns[variety];
            obj.AddComponent<MeshRenderer>().sharedMaterial=canopyPaint;
        }

        void VergeObject(string name,Mesh mesh,float sway)
        {
            var obj=new GameObject(name);obj.transform.SetParent(transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Paintbox.BrushMaterial(sway);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void MakeVerges()
        {
            var bed=new MeadowPainting(85);
            // Keep the undergrowth below the picking crowns. Taller stalks and flowers grow along the fence.
            for(int i=0;i<5300;i++){
                float x=(bed.Unit()-.5f)*22.8f,z=(bed.Unit()-.5f)*15.0f;
                float patch=Mathf.PerlinNoise(x*.37f+10,z*.42f+6);
                if(bed.Unit()>patch+.22f)continue;
                bool interior=Mathf.Abs(x)<9.4f && Mathf.Abs(z)<6.9f;
                bed.Grass(new(x,.006f,z),interior?.046f+patch*.097f:.11f+patch*.21f,4,.073f);
            }
            void Flowers(Vector3 centre,int number,float spread){
                for(int j=0;j<number;j++){
                    float a=bed.Unit()*2*Mathf.PI, radius=Mathf.Sqrt(bed.Unit())*spread;
                    var p=centre+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius*.43f);
                    bed.Grass(p,.16f+bed.Unit()*.13f,5,.09f);
                    if(j%3!=0)bed.Flower(p,.20f+bed.Unit()*.22f,j%5<2);
                }
            }
            foreach(float side in new[]{-1f,1f})for(int k=0;k<5;k++)
                Flowers(new(side*(9.7f+bed.Unit()),.002f,-6.0f+k*2.9f),18,.72f);
            Flowers(new(-7.3f,0,6.88f),25,1.35f);Flowers(new(4.5f,0,6.92f),32,1.38f);
            Flowers(new(-2.14f,0,8.4f),18,.64f);Flowers(new(6.1f,0,9.25f),18,.65f);
            for(int i=0;i<2;i++){
                // Flowers at the tool stall are wearable landscape detail, clear of its raycast targets.
                var pot=new Vector3(-2.35f-i*3.68f,0,8.55f);
                Shape("Terracotta planter",PrimitiveType.Cylinder,pot+Vector3.up*.17f,new(.43f,.17f,.43f),Colour(Pigment.Tile));
                Flowers(pot+Vector3.up*.32f,9,.17f);
            }
            foreach(var plot in Field.Meadows.Parcels)for(int i=0;i<72;i++){
                var p=plot.Origin+new Vector3(bed.Unit()*30,0,-.36f-bed.Unit()*.8f);
                bed.Grass(p,.24f,7,.11f);if(i%4==0)bed.Flower(p,.33f,i%3==0);
            }
            vergeMesh=bed.Finish("Meadow grass and wayside flowers");VergeObject("Living verges",vergeMesh,.034f);

            var path=new MeadowPainting(29);
            path.Footpath(new Vector3[]{new(-12,.009f,-13),new(-10.4f,.009f,-8),new(-10.5f,.009f,-2),
                new(-10.3f,.009f,5.5f),new(-8.5f,.009f,7.6f),new(-4.1f,.009f,7.45f),new(.85f,.009f,7.48f),
                new(4,.009f,7.4f),new(9.6f,.009f,6.9f),new(12.2f,.009f,5f)},.55f);
            laneMesh=path.Finish("Worn farm lane");VergeObject("Farm lane",laneMesh,0);
        }
    }
}
