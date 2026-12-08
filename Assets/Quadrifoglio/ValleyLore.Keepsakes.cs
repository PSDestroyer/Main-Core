using UnityEngine;
using Gift=Quadrifoglio.CloverField.Gift;

namespace Quadrifoglio
{
    internal sealed partial class ValleyLore
    {
        internal const string PostcardText="Dear Nonno,\nSave me the seat by the window. I miss the sails.\nLove, Lucia";
        internal const string PhotoText="Matteo fed them twice. Don’t tell Nonno. — Lucia";
        internal bool PhotoRead {get;private set;}
        internal bool CardFiled {get;private set;}
        internal bool ToyKept {get;private set;}
        internal bool SupperSeen {get;private set;}
        internal int Imprint {get;private set;}=-1;
        internal float StampAge {get;private set;}
        internal float BookOpening {get;private set;}
        float trail,angle,goalAngle,mealTime;
        int supperDay;
        internal bool AtRoot=>trail>=LoreProps.LastFootstep;
        bool Guiding=>game.Field.Delivered(Gift.Violet) && !ToyKept;
        internal bool SupperTonight=>game.Field.Delivered(Gift.Silver) && Night && DayNumber>=supperDay;
        LoreSite reading;
        bool turned;
        Transform item,home;
        Vector3 restPosition,cameraPosition;
        Quaternion restRotation,cameraRotation;
        float cameraFov;
        internal Transform FamilyPhotograph=>props.Souvenir(LoreSite.FamilyPhoto);
        internal Texture2D PostcardPrint=>props.PaperArt(true);

        internal void BuildKeepsakes(Texture2D family,Texture2D card)=>props.BuildKeepsakes(game.Story.FarmProps,family,card);

        void AdvanceKeepsakes(float dt){
            if(Guiding && !AtRoot && Vector3.Distance(game.PlayerPosition,props.Place(LoreSite.Piskie))<6f){
                trail=Mathf.Min(LoreProps.LastFootstep,trail+dt*.47f);
                props.GuideNino(trail);
            }
            if(game.Field.Delivered(Gift.Blue))BookOpening=Mathf.MoveTowards(BookOpening,1,dt*1.2f);
            if(Imprint>=0)StampAge+=dt;
        }

        internal string ReadingTitle=>reading switch{
            LoreSite.Guests=>"A place at supper",LoreSite.WoodenRabbit=>"The crooked rabbit",
            LoreSite.OldPostcard=>"Lucia’s postcard",_=>"Summer at the hutches"};
        internal string ReadingLine=>reading switch{
            LoreSite.Guests=>mealTime<2?"Three places. One stem.":mealTime<7?"They pass it round, one leaf apiece.":"The last guest stays to wash up.",
            LoreSite.WoodenRabbit=>angle>90?"M + L. Lucia carved the straight ear. I carved the other one.":"One ear bends just like the rabbit on my childhood card.",
            LoreSite.OldPostcard=>angle>90?PostcardText.Replace('\n',' '):"Poggio del Mulino, before the shutters were painted.",
            _=>angle>90?PhotoText:"Nonno’s rabbit in the feed bucket, one summer long ago."};
        internal string ReadingKeys=>reading==LoreSite.Guests?"Esc  Leave the table":
            !turned?"F  Turn over     Esc  Put back":reading==LoreSite.OldPostcard?"F  Turn over     E  File in journal":
            reading==LoreSite.WoodenRabbit?"F  Turn over     E  Keep the rabbit":"F  Turn over     E  Return the photograph";
        internal void OpenKeepsake(LoreSite site){
            reading=site;angle=goalAngle=0;turned=false;mealTime=0;
            var eye=props.Eyes;
            cameraPosition=eye.transform.localPosition;cameraRotation=eye.transform.localRotation;cameraFov=eye.fieldOfView;
            game.SetView(FieldSession.View.Keepsake);
            if(site==LoreSite.Guests){
                var focus=props.Place(site)+new Vector3(0,.14f,.035f);
                eye.transform.SetPositionAndRotation(focus+new Vector3(.21f,.24f,-.96f),Quaternion.LookRotation(new Vector3(-.21f,-.24f,.96f)));
                eye.fieldOfView=39;props.DinnerPose(0);return;
            }
            item=props.Souvenir(site);home=item.parent;restPosition=item.localPosition;restRotation=item.localRotation;
            item.SetParent(eye.transform,false);
            item.localPosition=site==LoreSite.WoodenRabbit?new(.015f,-.067f,.34f):new(0,.005f,.38f);
            PoseKeepsake();
            game.PaperRustle();
        }

        internal void ReadKeepsake(float dt,bool turn,bool keep,bool leave){
            if(leave){CloseKeepsake(false);return;}
            if(reading==LoreSite.Guests){
                mealTime+=dt;props.DinnerPose(mealTime);
                if(mealTime>=11.5f)CloseKeepsake(true);
                return;
            }
            if(turn)goalAngle=goalAngle==0?180:0;
            angle=Mathf.MoveTowards(angle,goalAngle,dt*300);
            PoseKeepsake();
            if(angle>165)turned=true;
            if(keep && turned)CloseKeepsake(true);
        }

        internal bool HasItemInHand=>item;
        void PoseKeepsake()
        {
            item.localRotation=reading==LoreSite.WoodenRabbit
                ?Quaternion.Euler(angle*.5f,0,-5)
                :Quaternion.Euler(-4,angle,-3);
        }

        internal void PresentReadingHand()
        {
            float turn=Mathf.Sin(angle*Mathf.Deg2Rad);
            // Let the bottom edge pass through the grip when turning. Both faces stay readable.
            float side=Mathf.Cos(angle*Mathf.Deg2Rad);
            var edge=reading==LoreSite.WoodenRabbit?new Vector3(.042f,.050f,-.024f)
                :new Vector3(.144f*side,-.064f,-.004f*side);
            yard.Tools.HoldKeepsake(item.TransformPoint(edge)-props.Eyes.transform.forward*.006f,turn);
        }

        void CloseKeepsake(bool finish){
            if(reading==LoreSite.Guests){props.ClearDinner();if(finish)SupperSeen=true;}
            else{
                item.SetParent(home,false);item.SetLocalPositionAndRotation(restPosition,restRotation);
                item=null;
                if(finish){
                    if(reading==LoreSite.FamilyPhoto)PhotoRead=true;
                    if(reading==LoreSite.OldPostcard)CardFiled=true;
                    if(reading==LoreSite.WoodenRabbit)ToyKept=true;
                }
            }
            var eye=props.Eyes;
            eye.transform.SetLocalPositionAndRotation(cameraPosition,cameraRotation);eye.fieldOfView=cameraFov;
            reading=LoreSite.None;game.SetView(FieldSession.View.Field);
            props.Present(this,clock,0,Vector3.zero);
        }
    }
}
