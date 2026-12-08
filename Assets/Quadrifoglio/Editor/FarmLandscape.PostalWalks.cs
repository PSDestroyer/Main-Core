using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        internal static void PostalWalks(Farmyard yard)
        {
            var landscape=new FarmLandscape(yard);
            landscape.Footbridge();
            ClearMillCrossing(landscape.One("Living verges").GetComponent<MeshFilter>());
            landscape.Bootprints();
        }

        internal static void ClearMillCrossing(MeshFilter verge)
        {
            var mesh=verge.sharedMesh;
            var crossing=verge.transform.InverseTransformPoint(Farmyard.MillBridgeCentre);
            var vertices=mesh.vertices;
            var triangles=mesh.triangles;
            var kept=new List<int>(triangles.Length);
            for(int i=0;i<triangles.Length;i+=3){
                var a=vertices[triangles[i]];var b=vertices[triangles[i+1]];var c=vertices[triangles[i+2]];
                var low=Vector3.Min(a,Vector3.Min(b,c));
                var high=Vector3.Max(a,Vector3.Max(b,c));
                // The brook and its ripples are painted in this same mesh, below the stems.
                bool inPath=high.y>.04f && low.x<crossing.x+.95f && high.x>crossing.x-.95f &&
                    low.z<crossing.z+7.0f && high.z>crossing.z-4.4f;
                if(inPath)continue;
                kept.Add(triangles[i]);kept.Add(triangles[i+1]);kept.Add(triangles[i+2]);
            }
            if(kept.Count!=triangles.Length)mesh.SetTriangles(kept,0,false);
        }

        void Footbridge()
        {
            var bridge=Group(farm.transform,"Mill footbridge",Farmyard.MillBridgeCentre);
            float Height(float z)=>Mathf.Lerp(.42f,.055f,Mathf.InverseLerp(1.12f,2.8f,Mathf.Abs(z)));
            const float boardLength=.224f;
            for(int i=-12;i<=12;i++){
                float z=i*boardLength;
                var board=Part(bridge,"Chestnut deck plank",new(0,Height(z)-.05f,z),
                    new(1.66f+.024f*Mathf.Cos(i*7.32f),.10f,boardLength-.008f),i%5==0?"Leather":"Timber");
                float slope=(Height(z+.1f)-Height(z-.1f))/.2f;
                board.localRotation=Quaternion.Euler(-Mathf.Atan(slope)*Mathf.Rad2Deg,0,0);
            }

            float[] joints={-2.8f,-1.12f,1.12f,2.8f};
            for(int i=1;i<joints.Length;i++){
                float a=joints[i-1],b=joints[i],rise=Height(b)-Height(a);
                var deck=Group(bridge,"Walking surface",new(0,(Height(a)+Height(b))*.5f-.066f,(a+b)*.5f));
                deck.localRotation=Quaternion.Euler(-Mathf.Atan2(rise,b-a)*Mathf.Rad2Deg,0,0);
                deck.gameObject.AddComponent<BoxCollider>().size=new(1.68f,.132f,Mathf.Sqrt((b-a)*(b-a)+rise*rise)+.006f);
            }
            foreach(int side in new[]{-1,1}){
                float x=side*.80f;
                foreach(float z in joints){
                    var post=Part(bridge,"Handrail upright",new(x,Height(z)+.37f,z),new(.095f,.96f,.105f),"Timber");
                    post.gameObject.AddComponent<BoxCollider>();
                }
                for(int i=1;i<joints.Length;i++){
                    float a=joints[i-1],b=joints[i];
                    var rail=Beam(bridge,"Worn handrail",new(x,Height(a)+.83f,a),new(x,Height(b)+.83f,b),.094f,.096f,"Leather");
                    rail.gameObject.AddComponent<BoxCollider>();
                    Beam(bridge,"Deck stringer",new(x*.77f,Height(a)-.15f,a),new(x*.77f,Height(b)-.15f,b),.14f,.14f,"Timber");
                }
                foreach(int bank in new[]{-1,1}){
                    var block=Part(bridge,"Limestone footing",new(side*.60f,.07f,bank*1.66f),new(.45f,.27f,.53f),"Paving");
                    Skin(block,stone);
                }
            }
        }

        void Bootprints()
        {
            var tracks=One("The crooked trail");
            var path=Farmyard.PostalFootpath;
            var sole=FarmPropMeshes.BootTread();
            float next=.25f,walked=0;
            int step=0;
            Transform patch=null;
            for(int i=1;i<path.Length;i++){
                var leg=path[i]-path[i-1];
                float length=leg.magnitude;
                var rotation=Quaternion.LookRotation(leg);
                while(next<=walked+length){
                    var point=path[i-1]+leg.normalized*(next-walked);
                    var side=step%2==0?1:-1;
                    if(step%4==0){
                        patch=Group(tracks,"Bootprints around the bend",Vector3.zero);
                        patch.position=point;
                    }
                    var boot=MountMesh(patch,"Worn boot sole",Vector3.zero,sole,paints["Leather"]);
                    boot.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    boot.SetPositionAndRotation(point+rotation*new Vector3(side*.105f,.010f,0),
                        rotation*Quaternion.Euler(0,side*9+Mathf.Sin(step*2.4f)*6,0));
                    step++;
                    next+=step%4==0?1.65f:.59f;
                }
                walked+=length;
            }
            tracks.gameObject.SetActive(false);
        }
    }
}
