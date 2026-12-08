using UnityEngine;

namespace Quadrifoglio
{
    // The contact stroke ends at Open. Trained tools hold their lifted/end pose until Close.
    public sealed class ToolRhythm
    {
        public const float ContactStart = .075f, ContactEnd = .235f, Open = .26f, Close = .56f;
        public FieldTool Tool { get; private set; }
        public bool Reverse { get; private set; }
        public bool Armed { get; private set; }
        public int Stroke { get; private set; }
        float last = float.NegativeInfinity;
        public float Age(float now) => now-last;
        public void Reset() => Armed=false;
        public bool Ready(float now, FieldTool tool) =>
            Armed && Tool==tool && Age(now)>=Open && Age(now)<=Close;
        public void Record(float now, FieldTool tool, int rank, bool linked)
        {
            Reverse=tool==FieldTool.Scythe && linked && !Reverse;
            Tool=tool;
            last=now;
            Stroke++;
            Armed=tool!=FieldTool.Hand && rank>0 && (!linked || rank>=2);
        }

        public static float Contact(float fraction) => Mathf.Lerp(ContactStart,ContactEnd,fraction);
    }
}
