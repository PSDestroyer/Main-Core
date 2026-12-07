using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    public sealed class ToolRack
    {
        readonly Material wood, iron;
        readonly GameObject[] held = new GameObject[3];
        readonly Dictionary<Collider, FieldTool> offers = new();
        FieldTool visible;
        bool returning;
        float lastStroke = float.NegativeInfinity;

        public ToolRack(Material wood, Material iron)
        {
            this.wood = wood;
            this.iron = iron;
        }

        public bool TryGetOffer(Collider hit, out FieldTool tool) => offers.TryGetValue(hit, out tool);

        public void Display(FieldTool tool, Transform parent, Vector3 position)
        {
            var model = Model(tool, parent);
            model.position = position;
            // Only the displayed parts receive a purchase ray. Leave the gap between the tools clear.
            foreach (var part in model.GetComponentsInChildren<BoxCollider>())
            {
                var size = part.transform.localScale;
                part.size = new Vector3(Mathf.Max(1f, .12f / size.x), 1f, Mathf.Max(1f, .12f / size.z));
                part.isTrigger = true;
                part.enabled = true;
                offers.Add(part, tool);
            }
        }

        Transform Model(FieldTool tool, Transform parent)
        {
            var root = new GameObject(HarvestLedger.ToolName(tool)).transform;
            root.SetParent(parent, false);
            Bar(root, "Shaft", Vector3.zero, Vector3.up * 1.28f, .055f, .055f, wood);
            if (tool == FieldTool.Rake)
            {
                Bar(root,"Crossbar",new(-.32f,1.28f,0),new(.32f,1.28f,0),.045f,.05f,iron);
                for (int i = -3; i <= 3; i++)
                    Bar(root,"Tine",new(i*.095f,1.28f,0),new(i*.095f,1.25f,-.19f),.025f,.025f,iron);
            }
            else
            {
                Bar(root,"Handle",new(0,.42f,0),new(.15f,.48f,-.04f),.05f,.05f,wood);
                Bar(root,"Blade",new(0,1.26f,0),new(-.28f,1.32f,-.02f),.10f,.032f,iron);
                Bar(root,"Blade",new(-.28f,1.32f,-.02f),new(-.58f,1.28f,-.04f),.075f,.028f,iron);
                Bar(root,"Tip",new(-.58f,1.28f,-.04f),new(-.82f,1.16f,-.06f),.04f,.02f,iron);
            }
            return root;
        }

        static void Bar(Transform parent, string name, Vector3 a, Vector3 b, float width, float depth, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.GetComponent<Collider>().enabled = false;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            var t = obj.transform;
            t.SetParent(parent, false);
            t.localPosition = (a + b) * .5f;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            t.localScale = new Vector3(width, (b-a).magnitude, depth);
        }

        public void AttachToCamera(Transform camera)
        {
            foreach (var tool in new[] { FieldTool.Rake, FieldTool.Scythe })
            {
                var model = Model(tool, camera);
                model.localScale = Vector3.one * .54f;
                held[(int)tool] = model.gameObject;
                model.gameObject.SetActive(false);
            }
        }

        public void Stroke(bool linked)
        {
            returning = linked && !returning;
            lastStroke = Time.time;
        }

        public void Present(FieldTool tool)
        {
            if (visible != tool)
            {
                if (visible != FieldTool.Hand) held[(int)visible].SetActive(false);
                if (tool != FieldTool.Hand) held[(int)tool].SetActive(true);
                visible = tool;
                returning = false;
                lastStroke = float.NegativeInfinity;
            }
            if (tool == FieldTool.Hand) return;
            float t = Mathf.Clamp01((Time.time - lastStroke) / .32f);
            float swing = Mathf.Sin(t * Mathf.PI);
            if (returning) swing = -swing;
            var grip = held[(int)tool].transform;
            grip.localPosition = new Vector3(.31f, -.44f, .40f + (tool == FieldTool.Rake ? .17f * swing : 0));
            grip.localRotation = Quaternion.Euler(65 + 10*swing, -10 - (tool == FieldTool.Scythe ? 55*swing : 0), -12);
        }
    }
}
