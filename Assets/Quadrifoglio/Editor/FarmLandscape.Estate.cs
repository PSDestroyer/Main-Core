using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        internal static void TuscanValley(Farmyard farm)
        {
            if(farm.transform.Find("Terre del podere"))return;
            new FarmLandscape(farm).LayOutEstate();
        }

        void LayOutEstate()
        {
            var root=Group(farm.transform,"Terre del podere",Vector3.zero);
            var hills=One("Pastures and hills").GetComponentsInChildren<MeshCollider>();
            var plots=farm.Field.Meadows.Parcels;
            var paint=One("Living verges").GetComponent<Renderer>().sharedMaterial;
            var vine=Farmyard.EstateVine();var olive=Farmyard.EstateOlive();var cypress=Farmyard.EstateCypress();
            Vector3 Surface(float x,float z){
                var ray=new Ray(new Vector3(x,40,z),Vector3.down);float h=-.009f;
                foreach(var hill in hills)
                    if(hill.bounds.IntersectRay(ray) && hill.Raycast(ray,out var hit,45))h=Mathf.Max(h,hit.point.y);
                return new(x,h,z);
            }
            bool Free(Vector3 p,float radius){
                if(lanes.Clearance(p)<radius+.6f)return false;
                foreach(var plot in plots){
                    var r=plot.Bounds;
                    if(p.x>=r.xMin-radius && p.x<=r.xMax+radius && p.z>=r.yMin-radius && p.z<=r.yMax+radius)return false;
                    if((p-plot.Entrance).sqrMagnitude<42)return false;
                }
                return true;
            }
            void CombinePlants(Transform parent,string name,Mesh mesh,List<Matrix4x4> poses){
                if(poses.Count==0)return;
                var baked=new Mesh{name=name};
                if(poses.Count*mesh.vertexCount>65535)baked.indexFormat=IndexFormat.UInt32;
                baked.CombineMeshes(poses.Select(m=>new CombineInstance{mesh=mesh,transform=parent.worldToLocalMatrix*m}).ToArray());
                MountMesh(parent,name,Vector3.zero,baked,paint);
            }
            void Vineyard(string name,float x,float z,int rows,int plants,float turn){
                var site=Group(root,name,Vector3.zero);
                var q=Quaternion.Euler(0,turn,0);var along=q*Vector3.right;var across=q*Vector3.forward;
                for(int j=0;j<rows;j++){
                    var train=Group(site,"Chestnut posts and training wire",Vector3.zero);
                    var poses=new List<Matrix4x4>();Vector3 last=Vector3.zero;bool hasPost=false;
                    for(int i=0;i<=plants;i++){
                        var centre=new Vector3(x,0,z)+along*(i*2.10f)+across*(j*2.75f+.54f*Mathf.Sin(i*.21f+j*.17f));
                        var p=Surface(centre.x,centre.z);
                        if(!Free(p,1.65f)){hasPost=false;continue;}
                        if(i%3==0 || i==plants){
                            Part(train,"Chestnut stake",p+Vector3.up*.77f,new(.085f,1.60f,.092f),"Timber");
                            if(hasPost)foreach(float h in new[]{.73f,1.18f})
                                Beam(train,"Trellis wire",last+Vector3.up*h,p+Vector3.up*h,.022f,.018f,"Iron");
                            last=p;hasPost=true;
                        }
                        if(i<plants)poses.Add(Matrix4x4.TRS(p,q*Quaternion.Euler(0,(i%2)*180+(i%5)*1.7f,0),new(1.09f,.92f+.17f*Mathf.PerlinNoise(i*.32f,j*1.8f),1)));
                    }
                    FinishFittings(train);CombinePlants(site,"Trained grapevines",vine,poses);
                }
            }
            void Grove(string name,float x,float z,int rows,int trees,float bearing){
                var site=Group(root,name,Vector3.zero);var poses=new List<Matrix4x4>();var q=Quaternion.Euler(0,bearing,0);
                for(int j=0;j<rows;j++)for(int i=0;i<trees;i++){
                    var offset=q*new Vector3(i*5.9f+j%2*1.65f,0,j*5.8f+.65f*Mathf.Sin(i*.75f));
                    var p=Surface(x+offset.x,z+offset.z);
                    if(!Free(p,2.15f))continue;
                    float scale=.85f+.26f*Mathf.PerlinNoise(i*.72f+.3f,j*.9f+3);
                    poses.Add(Matrix4x4.TRS(p,Quaternion.Euler(0,i*131+j*83,0),Vector3.one*scale));
                    var trunk=site.gameObject.AddComponent<CapsuleCollider>();trunk.radius=.24f;trunk.height=1.44f;trunk.center=p+Vector3.up*.70f;
                }
                CombinePlants(site,"Silver olive crowns",olive,poses);
            }
            void CypressLine(string name,Vector2 a,Vector2 b,int number,float bow,float scale){
                var site=Group(root,name,Vector3.zero);var poses=new List<Matrix4x4>();var normal=Vector2.Perpendicular((b-a).normalized);
                for(int i=0;i<number;i++){
                    float t=i/(number-1f);var xz=Vector2.Lerp(a,b,t)+normal*(bow*Mathf.Sin(Mathf.PI*t));
                    var p=Surface(xz.x,xz.y);
                    if(!Free(p,1.05f))continue;
                    float h=scale*(.91f+.17f*Mathf.PerlinNoise(i*.56f,a.x*.13f));
                    poses.Add(Matrix4x4.TRS(p,Quaternion.Euler(0,i*97,0),new(h,h*(1+.04f*Mathf.Sin(i)),h)));
                    var trunk=site.gameObject.AddComponent<CapsuleCollider>();trunk.radius=.17f;trunk.height=2.60f;trunk.center=p+Vector3.up*1.28f;
                }
                CombinePlants(site,"Cypresses",cypress,poses);
            }

            void Terrace(string name,Vector2 start,Vector2 end,float bow){
                var site=Group(root,name,Vector3.zero);
                Vector2 line=end-start,normal=Vector2.Perpendicular(line.normalized);
                int stones=Mathf.CeilToInt(line.magnitude/.87f);
                for(int row=0;row<2;row++)for(int i=0;i<stones;i++){
                    float t=(i+.5f+.38f*row)/stones;
                    var xz=Vector2.Lerp(start,end,t)+normal*(bow*Mathf.Sin(t*Mathf.PI));
                    var p=Surface(xz.x,xz.y);
                    if(!Free(p,.9f))continue;
                    var tangent=line+normal*(bow*Mathf.PI*Mathf.Cos(t*Mathf.PI));
                    var block=Part(site,"Laid fieldstone",p+Vector3.up*(.135f+row*.243f),new(.91f,.29f,.44f-row*.045f),"Paving");
                    block.localRotation=Quaternion.Euler(0,-Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg,0);
                    Skin(block,stone);
                }
                FinishFittings(site);
            }
            Terrace("Muretto del Mulino",new(81,25),new(113,26.6f),.55f);
            Terrace("Muretto del Gelseto",new(50,-9),new(58,-3),1.0f);
            Terrace("Muretto del Cidraio",new(157,-44.8f),new(196,-41),1.35f);
            EstateRoofs(root);
            Vineyard("Vigna del Mulino",80,27,6,17,-3);
            Vineyard("Vigna del Cidraio",155,-43,5,22,-6);
            Vineyard("Vigna sul Poggio",226,7,8,24,-8);
            Grove("Oliveta dei Conigli",-5,-56,3,7,-7);
            Grove("Olivi del Mulino",-10,73,4,4,8);
            Grove("Oliveta del Prato Lungo",466,110,5,5,-14);
            Grove("Olivi dell’Alta Valle",295,267,4,8,-12);
            CypressLine("Ingresso al podere",new(-12,-24),new(1,-24.4f),3,-.25f,1.06f);
            CypressLine("Poggio del Gelseto",new(51,-11),new(57,10),4,-1.65f,.94f);
            CypressLine("Viale del Mulino",new(63,-12),new(62,28),8,-.9f,1.10f);
            CypressLine("Strada del Frutteto",new(80,-23),new(139,-23),11,.7f,.98f);
            CypressLine("Cipressi della Vigna",new(79,48),new(131,49),9,.9f,1.05f);
            CypressLine("Cipressi del Prato Lungo",new(171,53),new(322,52),18,2.1f,1.05f);
            CypressLine("Viale del Borgo",new(280,11),new(298,24),5,-1.7f,1.12f);
            CypressLine("Cipressi del Crinale",new(83,326),new(160,332),10,3.1f,1.02f);
            CypressLine("Filare di Ponente",new(-65,-14),new(-78,17),6,2.5f,1.13f);

            FarmShelter(root,"Capanno della vigna",Surface(117.8f,40),-18,4.5f,3.4f,false);
            FarmShelter(root,"Casa del borgo",Surface(290,25),-16,7.3f,4.8f,false);
            FarmShelter(root,"Casa del forno",Surface(299,31),12,5.5f,4.0f,false);
            FarmShelter(root,"Campanile del poggio",Surface(292.7f,33),-16,2.9f,2.9f,true);

            // Real parcel surfaces keep the same harvest lookup; their distant colour also follows the land.
            Color32[] colours={new(132,151,106,255),new(151,161,111,255),new(161,164,119,255),
                new(163,153,108,255),new(137,155,117,255),new(150,165,115,255)};
            for(int i=0;i<plots.Length;i++){
                plots[i].PaintSummerCover(colours[i]);EditorUtility.SetDirty(plots[i].Map);
            }
            Object.DestroyImmediate(vine);Object.DestroyImmediate(olive);Object.DestroyImmediate(cypress);
        }

        void EstateRoofs(Transform root)
        {
            var roofs=Group(root,"Farmyard pantiles",Vector3.zero);
            foreach(var board in Named("Roof standing seam"))Object.DestroyImmediate(board.gameObject);
            foreach(var roof in Named("Service roof").Concat(Named("Hutch pantiles"))){
                // Work on each original pitched deck so gutters, nest boxes and pump clearances still align.
                var deck=Group(roofs,"Pantiles",roof.position);
                deck.rotation=roof.rotation;
                Vector3 dimensions=roof.lossyScale;
                float w=dimensions.x*.5f,d=dimensions.z*.5f,h=dimensions.y*.5f+.014f;
                bool front=roof.forward.y>0;
                float edge=front?-d:d;
                var a=new Vector3(front?-w:w,h,edge);var b=new Vector3(-a.x,h,edge);
                RoofField(deck,a,b,new(a.x,h,-edge),new(b.x,h,-edge));
                FinishFittings(deck);
            }
        }

        void FarmShelter(Transform estate,string name,Vector3 at,float yaw,float width,float depth,bool tower)
        {
            var house=Group(estate,name,at);house.localRotation=Quaternion.Euler(0,yaw,0);
            float h=tower?7.0f:2.72f;
            SolidWall(house,"Stone footing",new(0,-.31f,0),new(width+.1f,1.20f,depth+.1f),"Paving");
            SolidWall(house,"Limewashed walls",new(0,h*.5f,0),new(width,h,depth),"Plaster");
            if(tower){
                Part(house,"Belfry cornice",new(0,h,0),new(width+.27f,.20f,depth+.27f),"Linen");
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                    Part(house,"Bell pier",new(x*(width*.5f-.19f),h+1.08f,z*(depth*.5f-.19f)),new(.37f,2.14f,.37f),"Plaster");
                Beam(house,"Bell headstock",new(-1.21f,h+1.64f,0),new(1.21f,h+1.64f,0),.17f,.19f,"Timber");
                var bell=FarmPropMeshes.Turned("Bronze bell",new(.052f,1.57f),new(.29f,1.43f),new(.36f,.97f),new(.51f,.81f),new(.49f,.75f),new(.42f,.80f),new(.27f,1.17f));
                MountMesh(house,"Bell",Vector3.up*h,bell,paints["Brass"]);
                float s=width*.5f+.28f;var peak=new Vector3(0,h+3.63f,0);
                var corners=new[]{new Vector3(-s,h+2.13f,-s),new Vector3(s,h+2.13f,-s),new Vector3(s,h+2.13f,s),new Vector3(-s,h+2.13f,s)};
                for(int i=0;i<4;i++){RoofField(house,corners[i],corners[(i+1)%4],peak,peak);HipCaps(house,corners[i],peak);}
                Part(house,"Bell rope shutter",new(0,h-.99f,-depth*.50f-.028f),new(.44f,.96f,.088f),"Shutter");
            }else{
                ClayRoof(house,width+.49f,depth+.50f,h,.91f);
                foreach(int side in new[]{-1,1}){
                    float x=side*width*.29f;
                    Casement(house,new(x,1.48f,-depth*.50f-.05f),.74f,.84f);
                    foreach(int s in new[]{-1,1})Part(house,"Olive shutter",new(x+s*.56f,1.47f,-depth*.5f-.09f),new(.27f,.88f,.056f),"Shutter");
                }
                Part(house,"Chestnut door",new(0,1.03f,-depth*.50f-.049f),new(.91f,2.03f,.10f),"Timber");
                Part(house,"Stone door lintel",new(0,2.10f,-depth*.50f-.066f),new(1.13f,.13f,.16f),"Paving");
            }
            FinishFittings(house);
        }
    }
}
