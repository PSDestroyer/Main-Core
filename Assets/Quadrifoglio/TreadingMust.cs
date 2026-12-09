using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    // The vat owns a single deformable surface and a bounded spray of droplets.
    internal sealed class TreadingMust
    {
        const int Segments=32;
        const float WaveSeconds=.78f;
        struct Wave
        {
            public Vector2 centre;
            public float age,amplitude,speed;
        }

        readonly MeshFilter filter;
        readonly Mesh original,liquid;
        readonly Vector3[] vertices=new Vector3[(Segments+1)*(Segments+1)];
        readonly Wave[] waves=new Wave[3];
        readonly float[][] distances=new float[3][];
        readonly ParticleSystem spray;
        readonly System.Random scatter=new(311);
        readonly Vector3 scale;
        int next;

        public TreadingMust(Transform surface)
        {
            scale=surface.localScale;
            filter=surface.GetComponent<MeshFilter>();
            original=filter.sharedMesh;
            liquid=new Mesh {name="Rippling grape must"};
            liquid.MarkDynamic();
            var uv=new Vector2[vertices.Length];
            var indices=new int[Segments*Segments*6];
            int edge=Segments+1;
            for(int z=0;z<edge;z++)for(int x=0;x<edge;x++){
                int i=z*edge+x;
                float u=2f*x/Segments-1,v=2f*z/Segments-1;
                // Map the grid to a disk so waves reach the oak staves without spilling through them.
                vertices[i]=new(.5f*u*Mathf.Sqrt(1-v*v*.5f),1,.5f*v*Mathf.Sqrt(1-u*u*.5f));
                uv[i]=new(.5f+vertices[i].x,.5f+vertices[i].z);
                if(x==Segments || z==Segments)continue;
                int t=(z*Segments+x)*6;
                indices[t]=i;indices[t+1]=i+edge;indices[t+2]=i+1;
                indices[t+3]=i+1;indices[t+4]=i+edge;indices[t+5]=i+edge+1;
            }
            liquid.vertices=vertices;liquid.uv=uv;liquid.triangles=indices;liquid.RecalculateNormals();
            liquid.bounds=new Bounds(Vector3.up,new Vector3(1.02f,.4f/scale.y,1.02f));
            filter.sharedMesh=liquid;
            for(int i=0;i<waves.Length;i++)distances[i]=new float[vertices.Length];

            var emitter=new GameObject("Grape must droplets");
            emitter.transform.SetParent(surface.parent,false);
            emitter.transform.localPosition=surface.localPosition+Vector3.up*scale.y;
            spray=emitter.AddComponent<ParticleSystem>();
            spray.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=spray.main;
            main.playOnAwake=false;main.loop=false;main.maxParticles=40;main.gravityModifier=1;
            main.startSize3D=true;
            main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var emission=spray.emission;emission.enabled=false;
            var shape=spray.shape;shape.enabled=false;
            var renderer=emitter.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.alignment=ParticleSystemRenderSpace.Velocity;
            renderer.mesh=surface.parent.Find("Crushed grapes").GetComponent<MeshFilter>().sharedMesh;
            renderer.sharedMaterial=surface.GetComponent<MeshRenderer>().sharedMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        public void Press(Vector3 foot,bool quick,bool heavy)
        {
            var local=spray.transform.InverseTransformPoint(foot);
            var centre=new Vector2(local.x,local.z);
            var wave=new Wave {centre=centre,amplitude=heavy?.108f:quick?.037f:.061f,speed=heavy?1.60f:1.25f};
            waves[next]=wave;
            var radii=distances[next];
            for(int i=0;i<vertices.Length;i++)
                radii[i]=Vector2.Distance(centre,new Vector2(vertices[i].x*scale.x,vertices[i].z*scale.z));
            next=(next+1)%waves.Length;

            int drops=heavy?17:quick?4:7;
            float offset=(float)scatter.NextDouble()*2*Mathf.PI;
            for(int i=0;i<drops;i++){
                float angle=offset+(i+(float)scatter.NextDouble()*.6f)*2*Mathf.PI/drops;
                var outward=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                float spread=(heavy?.94f:quick?.42f:.62f)*Variation();
                float lift=(heavy?2.15f:quick?.96f:1.45f)*Variation();
                float width=(heavy?.036f:quick?.020f:.027f)*Variation();
                var drop=new ParticleSystem.EmitParams{
                    position=new Vector3(local.x,.007f,local.z)+outward*(.06f+.04f*(float)scatter.NextDouble()),
                    velocity=outward*spread+Vector3.up*lift,
                    startLifetime=2*lift/Mathf.Max(.1f,-Physics.gravity.y),
                    startSize3D=new Vector3(width,width,width*1.75f)
                };
                spray.Emit(drop,1);
            }
        }
        float Variation()=>.76f+.48f*(float)scatter.NextDouble();

        static float Displacement(Wave wave,float distance)
        {
            float front=distance-wave.speed*wave.age;
            if(front<-.25f || front>.15f)return 0;
            float crest=Mathf.Max(0,1-Mathf.Abs(front)/.15f);
            float trough=Mathf.Max(0,1-Mathf.Abs(front+.12f)/.13f);
            float fade=1-wave.age/WaveSeconds;
            return wave.amplitude*(crest*crest-.46f*trough*trough)*fade*fade;
        }
        public void Advance(float dt)
        {
            if(dt<=0)return;
            if(spray.particleCount>0)spray.Simulate(dt,false,false,false);
            bool moving=false;
            for(int w=0;w<waves.Length;w++){
                if(waves[w].amplitude==0)continue;
                waves[w].age+=dt;
                if(waves[w].age>=WaveSeconds)waves[w].amplitude=0;
                moving=true;
            }
            if(!moving)return;
            for(int i=0;i<vertices.Length;i++){
                float height=0;
                for(int w=0;w<waves.Length;w++)
                    if(waves[w].amplitude>0)height+=Displacement(waves[w],distances[w][i]);
                vertices[i].y=1+height/scale.y;
            }
            liquid.vertices=vertices;liquid.RecalculateNormals();
        }
        public float HeightAt(Vector3 world)
        {
            var local=spray.transform.InverseTransformPoint(world);
            float height=0;
            foreach(var wave in waves)
                if(wave.amplitude>0)height+=Displacement(wave,Vector2.Distance(wave.centre,new Vector2(local.x,local.z)));
            return height;
        }
        public void Dispose()
        {
            if(filter)filter.sharedMesh=original;
            Object.Destroy(liquid);
            if(spray)Object.Destroy(spray.gameObject);
        }
    }
}
