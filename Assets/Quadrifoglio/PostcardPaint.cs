using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    internal enum Pigment { Earth, Grass, Timber, Ochre, Shutter, Tile, Plaster, Linen, Iron, Ink, Orchard, Leaf, Lucky, Skin, Clover, Enamel, Brass, Leather, Siding, Glass, Paving, Serge }

    internal enum FarmPlate { Barn, Petrol, Tractor, Meter, Rabbits, Tools, Grove, Orchard, Mill, Meadow, Cart, Workshop }

    // Small seamless swatches shared by every prop. All marks are laid down once when the farm opens.
    [System.Serializable]
    internal sealed class PostcardPaint
    {
        PostcardPaint(){}

        [SerializeField] Material template;
        [SerializeField] Texture2D plates;
        readonly Dictionary<FarmPlate,Material> transfers=new();
        public WorkshopCastings Castings {get;private set;}
        public Texture2D PlateSheet=>plates;

        public static Rect PlateUV(FarmPlate plate)
        {
            int i=(int)plate;
            // Sample inside the bleed on all four sides.
            return new Rect((i%3+.004f)/3,(3-i/3+.008f)/4,.992f/3,.984f/4);
        }

        public Transform Plate(FarmPlate design, Transform parent, Vector3 at, float width, float height,float yaw=0)
        {
            if(!transfers.TryGetValue(design,out var enamel)){
                var uv=PlateUV(design);
                enamel=NewMaterial();enamel.name=design+" / lithographed enamel";
                enamel.color=Color.white;enamel.mainTexture=plates;
                enamel.mainTextureScale=uv.size;enamel.mainTextureOffset=uv.position;
                transfers.Add(design,enamel);
            }
            var o=GameObject.CreatePrimitive(PrimitiveType.Quad);o.name=design+" enamel plate";
            var collider=o.GetComponent<Collider>();collider.enabled=false;
            var r=o.GetComponent<Renderer>();r.sharedMaterial=enamel;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var t=o.transform;t.SetParent(parent,false);t.localPosition=at;
            t.localRotation=Quaternion.Euler(0,yaw,0);t.localScale=new(width,height,1);
            return t;
        }
        [SerializeField] SceneLookup<Pigment, Material> paints= new();
        readonly List<Texture2D> textures = new();
        readonly List<Material> materials = new();
        [SerializeField] SceneLookup<Font,Material> signInks=new();
        Material sky, previousSky;
        PostcardImpression impression;
        UnityEngine.Rendering.VolumeProfile gradingProfile;
        [field: SerializeField] public Texture2D FarmStamp { get; private set; }

        public PostcardPaint(Material template)
        {
            this.template=template;plates=Resources.Load<Texture2D>("ValleyEnamel");Castings=new WorkshopCastings();
            FarmStamp=PrintStamp(); textures.Add(FarmStamp);
        }

        static Texture2D PrintStamp()
        {
            const int w=80,h=60;
            var pixels=new Color32[w*h];
            Color32 paper=Rgb(0xf4e4c5), blue=Rgb(0x516f82), clay=Rgb(0xb86950);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int border=Mathf.Min(Mathf.Min(x,w-1-x),Mathf.Min(y,h-1-y));
                bool notch=(x%8<3 && (y<2 || y>=h-2)) || (y%8<3 && (x<2 || x>=w-2));
                Color32 colour=paper;
                if(border>=5 && border<=6)colour=blue;
                if(border>8){
                    if(y<18+3*Mathf.Sin(x*.09f))colour=blue;
                    if((x-59)*(x-59)+(y-41)*(y-41)<29)colour=clay;
                    if(x>=24 && x<=54 && y>=16 && y<=32)colour=clay;
                    if(y>=31 && y<44-Mathf.Abs(x-39)*.62f)colour=clay;
                    if(x>=36 && x<=41 && y>=16 && y<=25)colour=paper;
                    if(x>=46 && x<=50 && y>=23 && y<=27)colour=paper;
                }
                if(notch)colour.a=0;
                pixels[y*w+x]=colour;
            }
            var image=new Texture2D(w,h,TextureFormat.RGBA32,true){name="Farm postmark",wrapMode=TextureWrapMode.Clamp};
            image.SetPixels32(pixels);image.Apply(true,true);return image;
        }

        static Color32 Rgb(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static (int shade, int body, int light) Colours(Pigment p) => p switch {
            Pigment.Earth => (0x455650,0x758565,0x9a9c70),
            Pigment.Grass => (0x637650,0x909769,0xb3b27e),
            Pigment.Timber => (0x503b36,0x826249,0xb18a62),
            Pigment.Ochre => (0xb88252,0xd5aa72,0xefd097),
            Pigment.Shutter => (0x294e51,0x497773,0x83a298),
            Pigment.Tile => (0x843f36,0xb45c46,0xd98760),
            Pigment.Plaster => (0xc69686,0xe5bb9b,0xf6d8af),
            Pigment.Linen => (0xc7afa0,0xe6d6b9,0xffebcc),
            Pigment.Iron => (0x515d60,0x808c89,0xb7b6a5),
            Pigment.Ink => (0x393844,0x514e51,0x726769),
            Pigment.Orchard => (0x476855,0x718958,0xa9ac6f),
            Pigment.Enamel => (0x1c4645,0x39726a,0x72a395),
            Pigment.Brass => (0x896431,0xc19857,0xe0bc7a),
            Pigment.Leather => (0x50382f,0x78513b,0xa27953),
            Pigment.Leaf => (0x527d71,0x91af90,0xe5dfb1),
            Pigment.Lucky => (0x116345,0x209657,0x7bd287),
            _ => (0xb48170,0xdba88c,0xeac4a4)
        };

        public Material NewMaterial()
        {
            var m = new Material(template) { enableInstancing = true };
            m.SetFloat("_Smoothness", .07f);
            materials.Add(m);
            return m;
        }

        Material bonnetEnamel;
        public Material WorkshopEnamel => bonnetEnamel ??= MachineMetal("Stove enamel over steel",new Color32(47,115,105,255),new Color32(159,163,153,255),.31f,.66f);
        Material redEnamel;
        public Material ImplementRed => redEnamel ??= MachineMetal("Oxide red implement enamel",new Color32(151,77,54,255),new Color32(157,153,143,255),.30f,.54f);
        Material brightSteel;
        public Material PolishedSteel => brightSteel ??= MachineMetal("Drawn and polished steel",new Color32(158,168,168,255),new Color32(211,212,198,255),.84f,.70f);
        Material castIron;
        public Material ForgedIron => castIron ??= MachineMetal("Graphite engine casting",new Color32(67,75,74,255),new Color32(143,148,143,255),.64f,.42f);
        Material antiqueBrass;
        public Material TurnedBrass => antiqueBrass ??= MachineMetal("Turned brass",new Color32(190,151,91,255),new Color32(221,192,126,255),.78f,.64f);

        public Material InstrumentPrint()
        {
            var m=NewMaterial();m.name="Printed instrument enamel";m.color=Color.white;
            m.mainTexture=Resources.Load<Texture2D>("FieldInstruments");m.SetFloat("_Smoothness",.24f);return m;
        }
        public Material ExhaustInk()
        {
            var m=new Material(Resources.Load<Shader>("StackSmoke")){name="Soft graphite exhaust"};
            materials.Add(m);return m;
        }

        // Red carries exposed metal and alpha carries polish in URP's metallic workflow.
        public Material MachineMetal(string name,Color coat,Color exposed,float metallic,float gloss)
        {
            const int size=128;
            var paint=new Color32[size*size];var finish=new Color32[paint.Length];
            var random=new System.Random(843);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float a=x*Mathf.PI*2/size,b=y*Mathf.PI*2/size;
                float grain=Mathf.PerlinNoise(13+Mathf.Cos(a)*1.8f+Mathf.Sin(b)*12,24+Mathf.Sin(a)*1.8f+Mathf.Cos(b)*12);
                float ageing=Mathf.PerlinNoise(9+Mathf.Cos(a)*4+Mathf.Sin(b),3+Mathf.Sin(a)*4+Mathf.Cos(b));
                float nick=Mathf.SmoothStep(0,1,(grain-.74f)*5)*Mathf.SmoothStep(0,1,(ageing-.52f)*5);
                float hair=Mathf.SmoothStep(0,1,(Mathf.Cos(47*b+.17f*Mathf.Sin(2*a))-.96f)*25);
                float scratch=.30f*nick+.34f*hair*Mathf.SmoothStep(0,1,(grain-.52f)*4);
                float fibre=(float)random.NextDouble()*.034f+(grain-.5f)*.13f;
                paint[y*size+x]=Color.Lerp(coat,exposed,scratch)*(.98f+fibre);
                finish[y*size+x]=new Color(Mathf.Lerp(metallic,.91f,scratch),0,0,Mathf.Clamp01(gloss+fibre+(ageing-.5f)*.12f));
            }
            Texture2D Map(string n,Color32[] pixels,bool linear){
                var t=new Texture2D(size,size,TextureFormat.RGBA32,true,linear){name=n,filterMode=FilterMode.Trilinear,anisoLevel=4};
                t.SetPixels32(pixels);t.Apply(true,true);textures.Add(t);return t;
            }
            var m=NewMaterial();m.name=name;m.color=Color.white;m.mainTexture=Map(name+" grain",paint,false);
            m.SetTexture("_MetallicGlossMap",Map(name+" wear",finish,true));m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Smoothness",1);m.SetFloat("_Metallic",1);return m;
        }

        public Material Pasture()
        {
            var ground=new Material(Resources.Load<Shader>("PastureWash")){name="Broken washes of summer grass"};
            ground.mainTexture=Get(Pigment.Grass).mainTexture;materials.Add(ground);return ground;
        }

        public Material BrushMaterial(float breeze)
        {
            var m=new Material(Resources.Load<Shader>("MeadowBrush")){name="Pigment and breeze"};
            m.SetFloat("_Wind",breeze);
            m.SetTexture("_Wash",Get(Pigment.Orchard).mainTexture);materials.Add(m);return m;
        }

        public Material Get(Pigment pigment)
        {
            if (paints.TryGetValue(pigment, out var m)) return m;
            m = NewMaterial();
            m.name = "Gouache / " + pigment;
            m.color = Color.white;
            if(pigment is Pigment.Enamel or Pigment.Brass)m.SetFloat("_Smoothness",.32f);
            if(pigment is Pigment.Clover or Pigment.Lucky){
                m.mainTexture=PrintLeaflets(pigment==Pigment.Lucky);
                m.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Off);
                m.SetFloat("_Smoothness",.17f);
                m.doubleSidedGI=true;
            }else if(pigment is Pigment.Siding or Pigment.Glass or Pigment.Paving or Pigment.Serge)m.mainTexture=Surface(pigment);
            else m.mainTexture=Swatch(pigment);
            paints.Add(pigment, m);
            return m;
        }

        Texture2D neutralLeaf;
        internal Material QuestLeaf(Color color){
            if(!neutralLeaf)neutralLeaf=PrintLeaflets(false,true);
            var mat=NewMaterial();
            mat.CopyPropertiesFromMaterial(Get(Pigment.Clover));mat.mainTexture=neutralLeaf;mat.color=color;
            return mat;
        }
        Texture2D PrintLeaflets(bool lucky,bool neutral=false)
        {
            // Four small paintings in one atlas. The margin keeps adjacent paintings apart in the mipmaps.
            const int panel=128,size=panel*2;
            var pixels=new Color32[size*size];
            Color shadow=Rgb(lucky?0x10563d:0x395d4e), body=Rgb(lucky?0x279957:0x73966b);
            Color tip=Rgb(lucky?0x88cb68:0xafbd85), chalk=Rgb(lucky?0xb9df8c:0xd0d5a6);
            if(neutral){shadow=Rgb(0x55524e);body=Rgb(0xc1beb7);tip=Rgb(0xf2f0e8);chalk=Color.white;}
            for(int i=0;i<4;i++)for(int y=0;y<panel;y++)for(int x=0;x<panel;x++){
                float u=2*Mathf.Clamp01(((x+.5f)/panel-.018f)/.964f)-1;
                float t=Mathf.Clamp01(((y+.5f)/panel-.018f)/.964f), side=Mathf.Abs(u);
                float wash=Mathf.PerlinNoise(11+i*7+u*2.1f,t*3.5f);
                float grain=Mathf.PerlinNoise(27+i+u*16,t*18-u*6);
                float light=.20f+.60f*Mathf.SmoothStep(0,1,t)+.17f*u+.22f*(wash-.5f);
                Color ink=Color.Lerp(shadow,body,Mathf.Clamp01(light*1.5f));
                ink=Color.Lerp(ink,tip,Mathf.Clamp01(light-.40f)*1.45f);
                // The silver watermark is a soft, broken crescent across the two lobes.
                float arc=.47f+(.23f+i*.017f)*side-.055f*u*u+.018f*Mathf.Sin(4*u+i);
                float band=Mathf.Abs(t-arc-.019f*(grain-.5f));
                float silver=(1-Mathf.SmoothStep(0,1,band/(.026f+.045f*wash)))
                    * Mathf.SmoothStep(0,1,(1-side)*4f)*(.51f+.34f*grain);
                ink=Color.Lerp(ink,chalk,silver);
                float vein=Mathf.Repeat(t-.24f*side-.08f*side*side+i*.026f,.205f);
                float hairline=(1-Mathf.SmoothStep(0,1,Mathf.Abs(vein-.10f)/.012f))*side*(1-side);
                ink=Color.Lerp(ink,tip,hairline*.72f);
                float midrib=(1-Mathf.SmoothStep(0,1,side/(.020f+.036f*(1-t))))*(1-.75f*t);
                ink=Color.Lerp(ink,tip,midrib*.52f);
                float rim=Mathf.Max(side,Mathf.SmoothStep(0,1,t));
                ink=Color.Lerp(ink,tip,Mathf.SmoothStep(0,1,(rim-.93f)/.07f)*.29f);
                ink*=.97f+.07f*grain;
                pixels[(y+i/2*panel)*size+x+i%2*panel]=ink;
            }
            var tex=new Texture2D(size,size,TextureFormat.RGB24,true){name=neutral?"Veins for coloured quadrifogli":lucky?"Emerald leaflets":"Sage leaflets",
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
            tex.SetPixels32(pixels);tex.Apply(true,true);textures.Add(tex);return tex;
        }

        Texture2D Surface(Pigment material)
        {
            const int size=192;
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=(x+.5f)/size,v=(y+.5f)/size;
                // A periodic coordinate keeps the wash continuous across repeating siding and slabs.
                float a=u*Mathf.PI*2,b=v*Mathf.PI*2;
                float grain=Mathf.PerlinNoise(13+Mathf.Cos(a)*3+Mathf.Sin(b),8+Mathf.Sin(a)*3+Mathf.Cos(b));
                Color c;
                if(material==Pigment.Siding){
                    float plank=Mathf.Repeat(u*5,1);
                    c=Color.Lerp(Rgb(0x9c4a38),Rgb(0xb66446),grain*.64f+.18f*Mathf.Sin(Mathf.Floor(u*5)*4)+.18f);
                    float dragged=.5f+.5f*Mathf.Sin(98*a+.5f*Mathf.Sin(2*b)+2*grain);
                    c=Color.Lerp(c,Rgb(0xd59061),dragged*dragged*.09f);
                    if(plank<.024f)c=Rgb(0x744538);
                    else if(plank<.052f)c=Color.Lerp(c,Rgb(0xcb845c),.49f);
                }else if(material==Pigment.Serge){
                    float weft=(1+Mathf.Cos((x-y)*Mathf.PI*.5f))*.5f;
                    c=Color.Lerp(Rgb(0x355458),Rgb(0x63847f),.20f+grain*.55f+weft*.16f);
                }else if(material==Pigment.Glass){
                    float reflection=Mathf.Repeat(v-u*.49f,1);
                    c=Color.Lerp(Rgb(0x3a5356),Rgb(0x91a9a0),.1f+.47f*v+.19f*grain);
                    c=Color.Lerp(c,Rgb(0xbfcec0),.34f*(1-Mathf.SmoothStep(0,1,Mathf.Abs(reflection-.68f)/.055f)));
                }else{
                    float seam=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
                    c=Color.Lerp(Rgb(0xa19a84),Rgb(0xbfb49b),grain);
                    if(seam<.006f)c=Color.Lerp(c,Rgb(0x746f60),.55f);
                }
                pixels[y*size+x]=c;
            }
            var tex=new Texture2D(size,size,TextureFormat.RGB24,true){name=material+" brushwork",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            tex.SetPixels32(pixels);tex.Apply(true,true);textures.Add(tex);return tex;
        }

        Texture2D Swatch(Pigment p)
        {
            const int size = 128;
            var (shadow, body, light) = Colours(p);
            Color mid = Rgb(body), dark = Rgb(shadow), pale = Rgb(light);
            var pixels = new Color32[size * size];
            System.Array.Fill(pixels, (Color32)mid);
            var rng = new System.Random(421 + 31 * (int)p);
            bool wood = p is Pigment.Timber or Pigment.Shutter or Pigment.Ochre;
            float strength = p switch {
                Pigment.Skin or Pigment.Linen or Pigment.Iron => .28f,
                Pigment.Leaf or Pigment.Lucky or Pigment.Shutter or Pigment.Timber => .52f,
                Pigment.Enamel or Pigment.Leather or Pigment.Brass => .25f,
                _ => .46f
            };
            for (int i = 0; i < 360; i++) {
                int x = rng.Next(size), y = rng.Next(size);
                bool broad = i < 150;
                int length = wood ? rng.Next(9,39) : rng.Next(4,broad ? 24 : 12);
                int width = wood ? rng.Next(1,4) : rng.Next(1,broad ? 11 : 5);
                float slope = (float)rng.NextDouble() * .34f - (wood ? .18f : .38f);
                Color stroke = Color.Lerp(mid, i % 3 == 0 ? dark : pale, strength * (.20f + .80f*(float)rng.NextDouble()));
                for (int u = 0; u < length; u++) {
                    int edge = (int)(width * (1 - Mathf.Abs(2f*u/length-1)*.66f));
                    int offset = Mathf.FloorToInt(slope*u);
                    for (int v = 0; v <= edge; v++) {
                        int index = ((y+offset+v+size)%size)*size + (x+u)%size;
                        pixels[index] = Color.Lerp(pixels[index], stroke, v==edge ? .45f : .84f);
                    }
                }
            }
            if (p == Pigment.Leaf) {
                // Each leaflet has its own UV island with the stem at the bottom.
                for (int y=0; y<size; y++) for (int x=0; x<size; x++) {
                    float u=(x+.5f)/size-.5f, v=(y+.5f)/size;
                    float fibre=Mathf.PerlinNoise(x*.19f,y*.14f);
                    float arch=.43f+Mathf.Abs(u)*.69f+.014f*Mathf.Sin(15*u)+.018f*(fibre-.5f);
                    float line=(1-Mathf.SmoothStep(0,1,Mathf.Abs(v-arch)/(.044f+.033f*fibre)))
                        * Mathf.Clamp01((.49f-Mathf.Abs(u))*9f);
                    float vein = Mathf.Clamp01(1-Mathf.Abs(u)*42)*(1-v);
                    int k=y*size+x;
                    float sideVein=Mathf.Repeat(v-.53f*Mathf.Abs(u)+.04f,.22f);
                    float ribs=(1-Mathf.SmoothStep(0,1,Mathf.Abs(sideVein-.11f)/.019f))*Mathf.Clamp01(1-2*Mathf.Abs(u));
                    Color baseTone=Color.Lerp(pixels[k],dark,(1-v)*.72f+Mathf.Max(-u,0)*.25f);
                    baseTone=Color.Lerp(baseTone,pale,ribs*.12f);
                    pixels[k]=Color.Lerp(baseTone,pale,Mathf.Max(line*(.70f+.22f*fibre),vein*.78f));
                }
            }
            var tex = new Texture2D(size,size,TextureFormat.RGB24,true) { name=p+" brushwork", wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=2 };
            tex.SetPixels32(pixels); tex.Apply(true,true); textures.Add(tex);
            return tex;
        }

        public void LetterSigns(Transform farm)
        {
            // Default TextMesh ink draws through opaque stalls and distant buildings.
            var shader=Resources.Load<Shader>("PostcardLettering");
            foreach(var label in farm.GetComponentsInChildren<TextMesh>(true)){
                var font=label.font;
                if(!font)continue;
                if(!signInks.TryGetValue(font,out var ink)){
                    ink=new Material(shader){name="Hand-lettered farm signs",mainTexture=font.material.mainTexture};
                    materials.Add(ink);signInks.Add(font,ink);
                }
                label.GetComponent<MeshRenderer>().sharedMaterial=ink;
            }

        }
        void RefreshInk(Font font)
        {
            if(signInks.TryGetValue(font,out var ink))ink.mainTexture=font.material.mainTexture;
        }

        [SerializeField] Material printingInk;
        internal void BeginSession(Camera camera){
            previousSky=RenderSettings.skybox;sky=new Material(previousSky);RenderSettings.skybox=sky;
            impression=new PostcardImpression(camera,printingInk);
            foreach(var label in camera.transform.root.GetComponentsInChildren<TextMesh>(true))
                if(label.font){RefreshInk(label.font);break;}
            Font.textureRebuilt+=RefreshInk;
        }
        internal void EndSession(){
            if(impression==null)return;
            impression.Dispose();impression=null;Font.textureRebuilt-=RefreshInk;
            if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;
            Object.Destroy(sky);
        }
        public void LightScene(Camera camera, Light sun)
        {
            var print=new Material(Resources.Load<Shader>("PostcardImpression")){name="Valley printing ink"};
            materials.Add(print);printingInk=print;
            previousSky = RenderSettings.skybox;
            sky = new Material(Resources.Load<Shader>("PostcardSky")) { name = "Late summer over the valley" };
            materials.Add(sky);
            RenderSettings.skybox = sky;
            camera.clearFlags = CameraClearFlags.Skybox;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Rgb(0xb0c9dd);
            RenderSettings.ambientEquatorColor=Rgb(0xa4a8bd);
            RenderSettings.ambientGroundColor=Rgb(0x927a73);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.00265f;
            RenderSettings.fogColor=Rgb(0xc6c1b2);
            var grading=camera.gameObject.AddComponent<UnityEngine.Rendering.Volume>();
            grading.isGlobal=true;grading.priority=8;
            gradingProfile=ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();grading.sharedProfile=gradingProfile;
            var colour=gradingProfile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>();
            colour.contrast.Override(6f);colour.saturation.Override(4f);colour.postExposure.Override(.16f);
            if (!sun) return;
            sun.useColorTemperature=false; sun.color=Rgb(0xffe3c1); sun.intensity=1.30f;
            sun.transform.rotation=Quaternion.Euler(29,59,0);
            sun.shadows=LightShadows.Soft; sun.shadowStrength=.72f;
        }

        public void Dispose()
        {
            impression?.Dispose();
            Castings.Dispose();
            Font.textureRebuilt-=RefreshInk;
            if(gradingProfile){
                foreach(var component in gradingProfile.components) Object.Destroy(component);
                Object.Destroy(gradingProfile);
            }
            if (sky && RenderSettings.skybox==sky) RenderSettings.skybox=previousSky;
            foreach (var m in materials) Object.Destroy(m);
            foreach (var t in textures) Object.Destroy(t);
        }
    }
}
