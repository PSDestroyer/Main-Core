using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        internal static void FitLuciaEnvelope(FieldSession session)
        {
            var farm=new FarmLandscape(session.GetComponent<Farmyard>());
            var set=session.Story.FarmProps;
            var body=Group(set.Card,"Lucia's envelope",new(0,0,-.052f));
            farm.Part(body,"Linen paper",Vector3.zero,new(1.15f,.72f,.014f),"Linen");
            foreach(int side in new[]{-1,1})
                farm.Beam(body,"Folded seam",new(side*.556f,-.346f,-.011f),new(0,.067f,-.011f),.009f,.004f,"Ochre");
            var hinge=Group(body,"Envelope flap",new(0,.344f,-.018f));
            var flap=AssetDatabase.LoadAllAssetsAtPath("Assets/Quadrifoglio/Envelope flap.obj").OfType<Mesh>().Single();
            MountMesh(hinge,"Folded paper",Vector3.zero,flap,farm.paints["Plaster"]);
            var seal=farm.One("Brass clover seal");
            var stamp=Object.Instantiate(seal,body,false);
            stamp.name="Matteo's brass stamp";
            stamp.localRotation=Quaternion.Euler(90,0,0);
            stamp.localScale=Vector3.one*.68f;
            var wax=Group(body,"Wax impression",new(0,-.02f,-.047f));
            farm.Part(wax,"Wax bead",Vector3.zero,new(.216f,.190f,.035f),"Tile",PrimitiveType.Sphere);
            foreach(Transform leaf in seal){
                if(leaf.name!="Embossed leaf")continue;
                var mark=Object.Instantiate(leaf,wax,false);
                mark.localPosition=new(leaf.localPosition.x*.65f,leaf.localPosition.z*.65f,-.018f);
                mark.localScale=new(.058f,.087f,.015f);
                mark.localRotation=Quaternion.Euler(0,0,-leaf.localEulerAngles.y);
                mark.GetComponent<Renderer>().sharedMaterial=farm.paints["Leather"];
            }
            var souvenir=Object.Instantiate(body,set.FridgeCard,false);
            souvenir.name="Lucia's opened envelope";
            Object.DestroyImmediate(souvenir.Find(stamp.name).gameObject);
            souvenir.localScale=Vector3.one*.43f;
            souvenir.localRotation=Quaternion.Euler(0,0,9);
            souvenir.localPosition=new(.42f,-.30f,-.02f);
            body.gameObject.SetActive(false);souvenir.gameObject.SetActive(false);
            set.Envelope=body;set.EnvelopeFlap=hinge;set.WellStamp=stamp;set.Wax=wax;set.LuciaEnvelope=souvenir;
        }
    }
}
