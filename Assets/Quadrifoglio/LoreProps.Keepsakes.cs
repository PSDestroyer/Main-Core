using UnityEngine;
using Gift=Quadrifoglio.CloverField.Gift;

namespace Quadrifoglio
{
    internal sealed partial class LoreProps
    {
        [SerializeField] Transform photo,letter,carving,magnet,plainMagnet,bookCover;
        [SerializeField] Transform[] plaster,imprints,diners,servingHands;
        [SerializeField] Transform feast,sharedStem,dishcloth,stampLeaf;
        [SerializeField] Texture2D familyPrint,postalPrint;
        internal Texture2D PaperArt(bool postcard)=>postcard?postalPrint:familyPrint;

        // Scene authoring uses the same assets for the objects in the player's hands and on the farm.
        internal void BuildKeepsakes(PromiseSet set,Texture2D family,Texture2D postal)
        {
            familyPrint=family;postalPrint=postal;
            var counter=Target(LoreSite.FamilyPhoto,"Enzo's family photograph",new(.69f,1.09f,8.48f),new(.40f,.11f,.29f));
            photo=Paper(counter,family,"Summer at the hutches","Matteo fed them twice.\nDon’t tell Nonno.\n— Lucia");
            var desk=yard.transform.Find("Ada's post route/Post desk");
            var book=Group(desk,"Ada's route ledger",new(-.28f,.90f,-.065f));
            Part(book,"Sewn pages",new(0,.012f,0),new(.26f,.025f,.24f),Pigment.Linen);
            bookCover=Group(book,"Hinged cloth cover",new(-.13f,.030f,0));
            Part(bookCover,"Blue cloth",new(.13f,.006f,0),new(.275f,.016f,.25f),Pigment.Shutter);
            var slip=Group(desk,"Lucia's old postcard",new(.012f,.91f,-.17f));
            Register(LoreSite.OldPostcard,slip,new(.30f,.13f,.22f));
            letter=Paper(slip,postal,"Saluti dal Mulino","Dear Nonno,\nSave me the seat by the window.\nI miss the sails. Love, Lucia");
            var cache=Target(LoreSite.WoodenRabbit,"A hollow under the treehouse mulberry",RabbitRoot,new(.54f,.48f,.46f));
            carving=Rabbit(cache,Vector3.up*.085f,1f);
            magnet=Rabbit(set.FridgeCard,new(-.03f,.30f,-.054f),.56f);
            plainMagnet=set.FridgeCard.Find("Red magnet");

            plaster=new Transform[3];imprints=new Transform[3];
            for(int i=0;i<3;i++){
                var spot=Group(sites[LoreSite.Wall],"Wet mortar "+(i+1),new(-.88f+i*.60f,.54f,-.21f));
                plaster[i]=spot;
                Part(spot,"Fresh lime mortar",Vector3.zero,new(.42f,.245f,.05f),Pigment.Paving,PrimitiveType.Sphere);
                Register(LoreSite.MortarLeft+i,spot,new(.45f,.24f,.105f));
                spot.GetComponent<BoxCollider>().center=Vector3.zero;
                imprints[i]=Group(spot,"Four pressed leaflets",Vector3.back*.033f);
                for(int k=0;k<4;k++){
                    var arm=Group(imprints[i],"Leaf vein",Vector3.zero);
                    arm.localRotation=Quaternion.Euler(0,0,k*90+18);
                    foreach(int side in new[]{-1,1})
                        Ball(arm,"Indented lobe",new(side*.016f,.040f,0),new(.044f,.069f,.009f),Pigment.Earth).localEulerAngles=new(0,0,-side*20);
                }
                Show(imprints[i],false);Show(spot,false);
            }
            stampLeaf=Group(Root,"Pietro's ivory cutting",Vector3.zero);
            var original=yard.Field.Plant(Gift.Ivory);
            stampLeaf.gameObject.AddComponent<MeshFilter>().sharedMesh=original.GetComponent<MeshFilter>().sharedMesh;
            stampLeaf.gameObject.AddComponent<MeshRenderer>().sharedMaterial=original.GetComponent<MeshRenderer>().sharedMaterial;
            BuildFeast();
            Show(counter,false);Show(slip,false);Show(cache,false);Show(magnet,false);Show(stampLeaf,false);
        }

        Transform Paper(Transform site,Texture2D art,string caption,string message)
        {
            var paper=Group(site,caption,Vector3.up*.015f);
            Part(paper,"Deckled edge",Vector3.zero,new(.32f,.209f,.006f),Pigment.Linen);
            var face=Part(paper,"Printed scene",new(0,.012f,-.0036f),new(.294f,.164f,1),Pigment.Linen,PrimitiveType.Quad);
            var material=yard.Paint(Color.white);material.name=caption;material.mainTexture=art;
            face.GetComponent<Renderer>().sharedMaterial=material;
            Ink(paper,caption,new(0,-.084f,-.004f),.17f);
            var back=Group(paper,"Correspondence",Vector3.forward*.004f);back.localRotation=Quaternion.Euler(0,180,0);
            Ink(back,message,Vector3.zero,.264f);
            paper.localRotation=Quaternion.Euler(78,0,-7);
            return paper;
        }
        void Ink(Transform paper,string words,Vector3 at,float width)
        {
            var ink=Group(paper,"Handwriting",at);
            var text=ink.gameObject.AddComponent<TextMesh>();text.text=words;text.anchor=TextAnchor.MiddleCenter;
            text.alignment=TextAlignment.Center;text.characterSize=.01f;text.fontSize=70;text.color=new(.20f,.12f,.07f);
            yard.Paintbox.LetterSigns(ink);
            var size=text.GetComponent<Renderer>().localBounds.size.x;ink.localScale=Vector3.one*(width/Mathf.Max(.001f,size));
        }
        Transform Rabbit(Transform parent,Vector3 at,float scale)
        {
            var toy=Group(parent,"Crooked-ear rabbit",at);toy.localScale=Vector3.one*scale;
            Ball(toy,"Carved body",new(0,.057f,.008f),new(.103f,.119f,.085f),Pigment.Leather);
            Ball(toy,"Head",new(0,.13f,-.017f),new(.093f,.086f,.075f),Pigment.Ochre);
            Ball(toy,"Upright ear",new(-.023f,.186f,-.009f),new(.029f,.083f,.031f),Pigment.Leather);
            Ball(toy,"Bent ear",new(.032f,.173f,-.005f),new(.031f,.065f,.030f),Pigment.Leather).localEulerAngles=new(0,0,-48);
            for(int side=-1;side<=1;side+=2)Ball(toy,"Inlaid eye",new(side*.023f,.137f,-.05f),Vector3.one*.012f,Pigment.Ink);
            Part(toy,"Flat wooden base",Vector3.zero,new(.114f,.017f,.09f),Pigment.Ochre);
            var sole=Group(toy,"Carver's mark",Vector3.down*.009f);sole.localRotation=Quaternion.Euler(-90,0,0);
            Ink(sole,"M + L",Vector3.zero,.082f);return toy;
        }

        internal static readonly Vector3 RabbitRoot=new(-6.35f,.06f,-13.88f);
        static readonly Vector3[] NinoPath={new(12.3f,0,-10.15f),new(10,0,-12.2f),new(6.2f,0,-13.9f),new(.8f,0,-14.4f),new(-4.5f,0,-14.45f),RabbitRoot+new Vector3(.38f,-.06f,-.12f)};
        internal void GuideNino(float travel){
            int leg=Mathf.Min(Mathf.FloorToInt(travel),NinoPath.Length-2);float t=Mathf.Clamp01(travel-leg);
            var nino=sites[LoreSite.Piskie];nino.position=Vector3.Lerp(NinoPath[leg],NinoPath[leg+1],t)+Vector3.up*(.052f*Mathf.Abs(Mathf.Sin(t*Mathf.PI*6)));
            nino.rotation=Quaternion.LookRotation(NinoPath[leg]-NinoPath[leg+1]);
            if(travel>=NinoPath.Length-1)nino.rotation=Quaternion.LookRotation(nino.position-new Vector3(RabbitRoot.x,nino.position.y,RabbitRoot.z));
        }
        internal static int LastFootstep=>NinoPath.Length-1;

        void BuildFeast()
        {
            feast=Group(sites[LoreSite.Guests],"Supper for three",Vector3.zero);
            diners=new Transform[3];servingHands=new Transform[3];
            var spots=new[]{new Vector3(-.22f,0,.07f),new Vector3(.02f,0,.19f),new Vector3(.24f,0,.055f)};
            for(int i=0;i<3;i++){
                var seat=Group(feast,"Supper guest "+(i+1),spots[i]);diners[i]=seat;
                Folk(seat,Vector3.zero,.31f,i==0?Pigment.Tile:i==1?Pigment.Orchard:Pigment.Serge);
                servingHands[i]=Ball(seat,"Serving hand",new(-.07f,.14f,-.07f),new(.047f,.036f,.042f),Pigment.Skin);
            }
            sharedStem=Group(feast,"One clover for three",Vector3.zero);Stem(sharedStem,false,Pigment.Leaf);
            sharedStem.localScale=Vector3.one*.38f;
            dishcloth=Part(feast,"Checkered dishcloth",Vector3.zero,new(.079f,.017f,.058f),Pigment.Linen);
            Part(dishcloth,"Woven stripe",new(.18f,.51f,0),new(.13f,.06f,1),Pigment.Shutter);
            Show(feast,false);
        }
        internal void DinnerPose(float t)
        {
            Show(feast,true);
            for(int i=0;i<3;i++){
                float serving=Mathf.Clamp01(1-Mathf.Abs(t-(2+i*2))/1.25f);
                diners[i].localRotation=Quaternion.Euler(14*serving+3*Mathf.Sin(t*3+i),-30+i*30,0);
                servingHands[i].localPosition=new(-.07f,.14f+serving*.044f,-.07f-serving*.052f);
            }
            float pass=Mathf.SmoothStep(0,2,Mathf.Clamp01((t-1)/5.5f));int left=Mathf.Min(1,(int)pass);
            sharedStem.position=Vector3.Lerp(servingHands[left].position,servingHands[left+1].position,pass-left);
            Show(sharedStem,t<7.0f);Show(dishcloth,t>=7.0f);
            if(t>=7){
                float scrub=Mathf.Sin((t-7)*9);
                saucer.localPosition=Vector3.Lerp(new(0,.04f,0),new(.15f,.084f,-.015f),Mathf.Clamp01(t-7));
                dishcloth.position=saucer.position+new Vector3(.031f*scrub,.037f,-.019f);
                servingHands[2].position=dishcloth.position+Vector3.up*.018f;
                saucer.localRotation=Quaternion.Euler(0,0,8*scrub);
            }
        }
        internal void ClearDinner(){
            Show(feast,false);saucer.localPosition=new(0,.04f,0);saucer.localRotation=Quaternion.identity;
        }

        internal void PresentMemories(ValleyLore lore)
        {
            Show(sites[LoreSite.FamilyPhoto],yard.Field.Delivered(Gift.Red));
            bool blue=yard.Field.Delivered(Gift.Blue);
            Show(sites[LoreSite.OldPostcard],blue && !lore.CardFiled);
            if(blue){
                bookCover.localRotation=Quaternion.Euler(0,0,145*lore.BookOpening);
                if(!lore.CardFiled){
                    float open=lore.BookOpening;
                    sites[LoreSite.OldPostcard].localPosition=Vector3.Lerp(new(-.20f,.94f,-.065f),new(.012f,.91f,-.17f),open)+Vector3.up*(.085f*Mathf.Sin(open*Mathf.PI));
                }
            }
            Show(sites[LoreSite.WoodenRabbit],lore.AtRoot && !lore.ToyKept);
            Show(magnet,lore.ToyKept);Show(plainMagnet,!lore.ToyKept);
            for(int i=0;i<3;i++){
                bool chosen=lore.Imprint==i;
                Show(plaster[i],yard.Field.Delivered(Gift.Ivory) && (lore.Imprint<0 || chosen));
                Show(imprints[i],chosen && lore.StampAge>.38f);
            }
            Show(stampLeaf,lore.Imprint>=0 && lore.StampAge<1.1f);
            if(stampLeaf.gameObject.activeSelf){
                float distance=.014f+.13f*Mathf.Clamp01(Mathf.Abs(lore.StampAge-.45f)*2.4f);
                stampLeaf.SetPositionAndRotation(plaster[lore.Imprint].position+Vector3.back*distance,Quaternion.Euler(-90,0,0));
                stampLeaf.localScale=new(.42f,.10f,.42f);
            }
        }
        internal Transform Souvenir(LoreSite site)=>site switch{LoreSite.FamilyPhoto=>photo,LoreSite.OldPostcard=>letter,_=>carving};
        internal Camera Eyes=>eyes;
    }
}
