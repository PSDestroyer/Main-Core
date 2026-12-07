namespace Quadrifoglio
{
    // A missed beat still performs a normal harvest and starts a new timing window.
    public sealed class ToolRhythm
    {
        const float Open = .26f, Close = .56f;
        float last = float.NegativeInfinity;
        bool armed;
        FieldTool previous;
        public void Reset() => armed = false;
        public bool Ready(float now, FieldTool tool) =>
            armed && previous == tool && now - last >= Open && now - last <= Close;
        public void Record(float now, FieldTool tool, int rank, bool linked)
        {
            previous = tool;
            last = now;
            armed = tool != FieldTool.Hand && rank > 0 && (!linked || rank >= 2);
        }
    }
}
