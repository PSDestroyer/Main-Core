using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        // Tiles in Resources/JournalIllustrations, from top left to bottom right.
        enum JournalIllustration
        {
            Matteo, Enzo, Ada, Nino, Lorenzo, Adriano, Folletti,
            RabbitPin = 8, MulberryPin, ApplePin, WindmillPin, SunPin
        }

        const int RingSize = 256;
        Texture2D journalIllustrations, upgradeRing;
        Color32[] ringPixels;
        int ringRank,ringTotal;

        static JournalIllustration? PortraitOf(string person) => person switch
        {
            "Matteo" or "Matteo · personal"=>JournalIllustration.Matteo,
            "Nonno Enzo"=>JournalIllustration.Enzo,
            "Ada Bellini"=>JournalIllustration.Ada,
            "Nino" or "Nino the folletto"=>JournalIllustration.Nino,
            "Lorenzo" or "Lorenzo the restorer"=>JournalIllustration.Lorenzo,
            "Adriano Vite"=>JournalIllustration.Adriano,
            "The Folletti" or "the Folletti"=>JournalIllustration.Folletti,
            _=>null
        };

        static void DrawJournalAtlas(Rect rect,Texture2D atlas,int tile,int rows,Color color)
        {
            const int columns = 8;
            var uv = new Rect((tile%columns)/(float)columns,1f-(tile/columns+1)/(float)rows,1f/columns,1f/rows);
            var tint = GUI.color;
            GUI.color = tint*color;
            GUI.DrawTextureWithTexCoords(rect,atlas,uv);
            GUI.color = tint;
        }

        void DrawJournalIllustration(Rect rect,JournalIllustration illustration,float opacity=1)
        {
            journalIllustrations ??= Resources.Load<Texture2D>("JournalIllustrations");
            if (journalIllustrations)
                DrawJournalAtlas(rect,journalIllustrations,(int)illustration,2,new Color(1,1,1,opacity));
        }

        void DrawUpgradeEmblem(Rect rect,JournalIcon icon,int rank,int total)
        {
            if (Event.current.type!=EventType.Repaint) return;

            var center = rect.center;
            Rounded(new Rect(center.x-40,center.y-40,80,80),rule,40);
            Rounded(new Rect(center.x-39,center.y-39,78,78),bookWash,39);
            if (total>0)
            {
                RefreshUpgradeRing(rank,total);
                GUI.DrawTexture(rect,upgradeRing);
            }
            DrawJournalIcon(new Rect(center.x-34,center.y-34,68,68),icon,oliveInk);
        }

        void RefreshUpgradeRing(int rank,int total)
        {
            if (upgradeRing && rank==ringRank && total==ringTotal) return;
            if (!upgradeRing)
            {
                upgradeRing = new Texture2D(RingSize,RingSize,TextureFormat.RGBA32,false,true)
                {
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Upgrade rank ring"
                };
                ringPixels = new Color32[RingSize*RingSize];
            }

            // Measure the two radial edges and the nearest gap in texture space.
            const float outer = 126f, inner = 105f, fullCircle = 2*Mathf.PI;
            float sweep = fullCircle/total;
            float gap = Mathf.Min(.035f,sweep*.135f);
            Color32 earned = olive, remaining = rule;
            for (int y=0;y<RingSize;y++)
            for (int x=0;x<RingSize;x++)
            {
                int pixel = y*RingSize+x;
                float dx = x+.5f-RingSize*.5f, dy = y+.5f-RingSize*.5f;
                float radius = Mathf.Sqrt(dx*dx+dy*dy);
                float edge = Mathf.Min(radius-inner,outer-radius);
                if (edge<=-.5f)
                {
                    ringPixels[pixel] = default;
                    continue;
                }

                float angle = Mathf.Repeat(Mathf.Atan2(dx,dy),fullCircle);
                int segment = Mathf.Min(total-1,Mathf.FloorToInt(angle/sweep));
                if (total>1)
                {
                    float localAngle = angle-segment*sweep;
                    float distanceToGap = Mathf.Min(localAngle,sweep-localAngle)-gap;
                    edge = Mathf.Min(edge,distanceToGap*radius);
                }
                var color = segment<rank ? earned : remaining;
                color.a = (byte)(255*Mathf.Clamp01(edge+.5f));
                ringPixels[pixel] = color;
            }
            upgradeRing.SetPixels32(ringPixels);
            upgradeRing.Apply(false);
            ringRank = rank;
            ringTotal = total;
        }

        void ReleaseUpgradeRing()
        {
            if (upgradeRing) Destroy(upgradeRing);
            upgradeRing = null;
            ringPixels = null;
        }
    }
}
