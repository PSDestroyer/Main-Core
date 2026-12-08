using UnityEngine;

namespace Quadrifoglio
{
    // Baked positions are shared by the Scene view and the game. Cells are only a culling boundary.
    [PreferBinarySerialization]
    public sealed class PasturePlanting : ScriptableObject
    {
        [System.Serializable]
        public struct Patch
        {
            public Vector3 position;
            public float size, yaw;
            public Vector2 slope;
            public int variety;
        }

        [System.Serializable]
        public sealed class Cell
        {
            public Bounds bounds;
            public Patch[] plants;
            [System.NonSerialized] Matrix4x4[] poses;

            internal Matrix4x4[] Poses()
            {
                if(poses!=null)return poses;
                poses=new Matrix4x4[plants.Length];
                for(int i=0;i<plants.Length;i++){
                    var p=plants[i];
                    poses[i]=Matrix4x4.TRS(p.position,Quaternion.FromToRotation(Vector3.up,new Vector3(-p.slope.x,1,-p.slope.y).normalized)*Quaternion.Euler(0,p.yaw,0),Vector3.one*p.size);
                }
                return poses;
            }
        }
        public Mesh[] varieties;
        public Material paint;
        public Cell[] cells;
    }
}
