using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    // Small painted shapes follow the surface of the procedural head. The dialogue owns the clock.
    internal sealed class SpeakingMouth : MonoBehaviour
    {
        readonly List<(float time, Vector2 pose)> keys = new();
        [SerializeField] SkinnedMeshRenderer skin;
        Mesh mesh;
        int key;
        float playbackRate;
        Vector2 current;

        public static SpeakingMouth Attach(Transform head, float height, Material inside, Material lip)
        {
            var obj = new GameObject("Speaking mouth");
            obj.transform.SetParent(head, false);
            var mouth = obj.AddComponent<SpeakingMouth>();
            mouth.mesh = MakeMesh(height);
            mouth.skin = obj.AddComponent<SkinnedMeshRenderer>();
            mouth.skin.sharedMesh = mouth.mesh;
            mouth.skin.sharedMaterials = new[] { inside, lip };
            mouth.skin.localBounds = new Bounds(new Vector3(0,height,-.45f), new Vector3(.36f,.28f,.22f));
            mouth.skin.shadowCastingMode = ShadowCastingMode.Off;
            return mouth;
        }

#if UNITY_EDITOR
        internal void UsePortrait(SkinnedMeshRenderer portrait)
        {
            if(skin!=portrait)skin.enabled=false;
            skin=portrait;
        }
#endif

        static Mesh MakeMesh(float height)
        {
            const int columns = 13;
            Vector3[] Shape(float width, float opening)
            {
                var points = new Vector3[columns * 3];
                for (int i=0; i<columns; i++) {
                    float u=2f*i/(columns-1)-1, curve=1-u*u;
                    float x=u*width, smile=height+.021f*u*u;
                    float upper=smile+curve*(.003f+.18f*opening);
                    float lower=smile-curve*(.007f+.82f*opening);
                    Vector3 OnCheek(float y) => new(x,y,-Mathf.Sqrt(.25f-x*x-y*y)-.008f);
                    points[3*i]=OnCheek(upper);
                    points[3*i+1]=OnCheek(lower);
                    points[3*i+2]=OnCheek(lower-.012f*curve);
                }
                return points;
            }
            var rest=Shape(.125f,0);
            var mesh=new Mesh { name="Painted speaking mouth", vertices=rest, subMeshCount=2 };
            for(int row=0; row<2; row++){
                var indices=new List<int>((columns-1)*6);
                for(int i=0; i<columns-1; i++){
                    int a=i*3+row;
                    indices.Add(a);indices.Add(a+3);indices.Add(a+1);
                    indices.Add(a+3);indices.Add(a+4);indices.Add(a+1);
                }
                mesh.SetTriangles(indices,row);
            }
            mesh.RecalculateNormals();
            void Blend(string name, Vector3[] target){
                for(int i=0;i<target.Length;i++)target[i]-=rest[i];
                mesh.AddBlendShapeFrame(name,100,target,null,null);
            }
            Blend("Open",Shape(.136f,.094f));
            Blend("Round",Shape(.076f,.105f));
            return mesh;
        }

        public void BeginLine(string words,float availableSeconds)
        {
            Stop();
            float time=.07f;
            keys.Add((0,Vector2.zero));
            for(int i=0;i<words.Length;i++){
                char c=char.ToLowerInvariant(words[i]);
                Vector2 pose;
                float duration;
                switch(c){
                    case 'a': pose=new(.95f,0);duration=.125f;break;
                    case 'e': case 'i': case 'y': pose=new(.57f,0);duration=.105f;break;
                    case 'o': case 'u': case 'w': pose=new(0,.90f);duration=.12f;break;
                    case 'm': case 'b': case 'p': pose=Vector2.zero;duration=.075f;break;
                    case '.': case '?': case '!': pose=Vector2.zero;duration=.30f;break;
                    case ',': case ';': case ':': pose=Vector2.zero;duration=.18f;break;
                    case ' ': pose=Vector2.zero;duration=.055f;break;
                    default:
                        if(!char.IsLetterOrDigit(c))continue;
                        pose=new(.21f,.04f);duration=.05f;break;
                }
                keys.Add((time+duration*.45f,pose));
                time+=duration;
            }
            keys.Add((time+.09f,Vector2.zero));
            playbackRate=Mathf.Max(1,(time+.09f)/Mathf.Max(.1f,availableSeconds-.12f));
        }

        internal bool Delivering {get;private set;}

        public void Present(float elapsed)
        {
            float t=elapsed*playbackRate;
            if(keys.Count==0 || t<=0 || t>=keys[keys.Count-1].time){Rest();return;}
            Delivering=true;
            if(t<keys[key].time)key=0;
            while(key+1<keys.Count-1 && keys[key+1].time<=t)key++;
            var from=keys[key];var to=keys[key+1];
            float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(from.time,to.time,t));
            SetPose(Vector2.Lerp(from.pose,to.pose,blend));
        }

        public void Rest(){Delivering=false;SetPose(Vector2.zero);}
        public void Stop(){keys.Clear();key=0;Rest();}
        void SetPose(Vector2 pose){
            if(current==pose)return;
            current=pose;
            skin.SetBlendShapeWeight(0,pose.x*100);
            skin.SetBlendShapeWeight(1,pose.y*100);
        }
        void OnDestroy(){if(mesh)Destroy(mesh);}
    }
}
