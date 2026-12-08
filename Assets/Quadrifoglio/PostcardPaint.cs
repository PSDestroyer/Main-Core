using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    internal enum Pigment { Earth, Grass, Timber, Ochre, Shutter, Tile, Plaster, Linen, Iron, Ink, Orchard, Leaf, Lucky, Skin }

    // Small seamless swatches shared by every prop. All marks are laid down once when the farm opens.
    internal sealed class PostcardPaint
    {
        readonly Material template;
        readonly Dictionary<Pigment, Material> paints = new();
        readonly List<Texture2D> textures = new();
        readonly List<Material> materials = new();
        readonly Dictionary<Font,Material> signInks=new();
        Material sky, previousSky;
        UnityEngine.Rendering.VolumeProfile gradingProfile;
        public Texture2D FarmStamp { get; private set; }

        public PostcardPaint(Material template)
        {
            this.template=template;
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
            Pigment.Grass => (0x687552,0x929659,0xb7ad6b),
            Pigment.Timber => (0x513b3b,0x865e47,0xb78c63),
            Pigment.Ochre => (0xb88252,0xd5aa72,0xefd097),
            Pigment.Shutter => (0x30556a,0x527d91,0x799ca6),
            Pigment.Tile => (0x964b42,0xcc6951,0xf29967),
            Pigment.Plaster => (0xc69686,0xe5bb9b,0xf6d8af),
            Pigment.Linen => (0xc7afa0,0xe6d6b9,0xffebcc),
            Pigment.Iron => (0x627080,0x95a6aa,0xd5d1bd),
            Pigment.Ink => (0x393844,0x514e51,0x726769),
            Pigment.Orchard => (0x476855,0x718958,0xa9ac6f),
            Pigment.Leaf => (0x638a79,0x9bb999,0xe9e1ae),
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
            m.mainTexture = Swatch(pigment);
            paints.Add(pigment, m);
            return m;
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
                _ => .74f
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
            if (p is Pigment.Leaf or Pigment.Lucky) {
                // Each leaflet has its own UV island with the stem at the bottom.
                for (int y=0; y<size; y++) for (int x=0; x<size; x++) {
                    float u=(x+.5f)/size-.5f, v=(y+.5f)/size;
                    float line = 1-Mathf.SmoothStep(0,1,Mathf.Abs(v-(.47f+Mathf.Abs(u)*.64f))/.074f);
                    float vein = Mathf.Clamp01(1-Mathf.Abs(u)*42)*(1-v);
                    int k=y*size+x;
                    float sideVein=Mathf.Repeat(v-.53f*Mathf.Abs(u)+.04f,.22f);
                    float ribs=(1-Mathf.SmoothStep(0,1,Mathf.Abs(sideVein-.11f)/.019f))*Mathf.Clamp01(1-2*Mathf.Abs(u));
                    Color baseTone=Color.Lerp(pixels[k],dark,(1-v)*.72f+Mathf.Max(-u,0)*.25f);
                    baseTone=Color.Lerp(baseTone,pale,ribs*.12f);
                    pixels[k]=Color.Lerp(baseTone,pale,Mathf.Max(line*.62f,vein*.78f));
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
            Font.textureRebuilt+=RefreshInk;
        }
        void RefreshInk(Font font)
        {
            if(signInks.TryGetValue(font,out var ink))ink.mainTexture=font.material.mainTexture;
        }

        public void LightScene(Camera camera, Light sun)
        {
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
            RenderSettings.fogDensity=.0038f;
            RenderSettings.fogColor=Rgb(0xc6c1b2);
            var grading=camera.gameObject.AddComponent<UnityEngine.Rendering.Volume>();
            grading.isGlobal=true;grading.priority=8;
            gradingProfile=grading.profile;
            var colour=gradingProfile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>();
            colour.contrast.Override(10f);colour.saturation.Override(12f);colour.postExposure.Override(.18f);
            if (!sun) return;
            sun.useColorTemperature=false; sun.color=Rgb(0xffead2); sun.intensity=1.27f;
            sun.transform.rotation=Quaternion.Euler(36,66,0);
            sun.shadows=LightShadows.Soft; sun.shadowStrength=.78f;
        }

        public void Dispose()
        {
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
