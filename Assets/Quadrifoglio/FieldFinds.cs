using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    internal enum Variety { Dew, Copper, Moon }
    internal enum Discovery { SupperGuests, PiskieTrail, WallKeeper, DewPage, CopperPage, MoonPage, WellSeal, DancingVintage }
    internal enum Commission { SealedLetter, AwaitingVisit, SeekSpecimen, Fresh, Pressed, Traced, Mounted }

    internal sealed class FieldFinds
    {
        internal static readonly string[] Names={"Dew clover","Copper clover","Moon clover"};
        internal static readonly string[] Hints={
            "In the morning, follow the beads of light along Prato dei Conigli’s southern hedge.",
            "Below the windmill, watch for a copper underside when the sails turn.",
            "After sunset, look for a pale leaf reflected in the mill brook. Look beneath the bank it points to."};
        internal static readonly int[] Values={5,15,40};
        internal static readonly string[] CoinNames={"The supper guests","Nino’s footprints","The mended wall","Dew page","Copper page","Moon page","The old well seal","The dancing vintage"};
        readonly int[] pocket=new int[3];
        readonly bool[] pressed=new bool[3];
        readonly Dictionary<Discovery,Vector3> origins=new();
        readonly List<Discovery> album=new();
        public int Coins {get;private set;}
        public IReadOnlyList<Discovery> Album=>album;
        public Vector3 Origin(Discovery coin)=>origins[coin];
        public bool Has(Discovery discovery)=>origins.ContainsKey(discovery);
        public int Count(Variety v)=>pocket[(int)v];
        public bool Pressed(Variety v)=>pressed[(int)v];
        public void Collect(Variety v)=>pocket[(int)v]++;
        public bool Sell(Variety v,HarvestLedger ledger)
        {
            if(Count(v)==0)return false;
            pocket[(int)v]--;ledger.Credit(Values[(int)v]);return true;
        }
        internal void UsePigment(Variety v){if(Count(v)>0)pocket[(int)v]--;}
        public bool Press(Variety v,Vector3 where)
        {
            if(Count(v)==0 || Pressed(v))return false;
            pocket[(int)v]--;pressed[(int)v]=true;
            Discover(Discovery.DewPage+(int)v,where);return true;
        }
        public void Discover(Discovery discovery,Vector3 where)
        {
            if(!origins.TryAdd(discovery,where))return;
            // The first physical coin introduces the currency. Earlier discoveries stay on account.
            if(discovery==Discovery.SupperGuests){
                album.Insert(0,discovery);Coins=origins.Count;
            }else{
                album.Add(discovery);if(Has(Discovery.SupperGuests))Coins++;
            }
        }
        public bool Drawing {get;private set;}
        public bool Postcard {get;private set;}
        public bool Buy(bool postcard)
        {
            int price=postcard?3:1;
            if(Coins<price || (postcard?Postcard:Drawing))return false;
            Coins-=price;if(postcard)Postcard=true;else Drawing=true;return true;
        }
    }
}
