Shader "Quadrifoglio/Pasture wash"
{
    Properties {
        [MainTexture] _BaseMap("Pasture brush marks",2D)="white" {}
        [NoScaleOffset] _Lanes("Painted lanes and wheel tracks",2D)="black" {}
        _LaneBounds("Lane origin and inverse size",Vector)=(0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Lanes); SAMPLER(sampler_Lanes);
            float4 _LaneBounds;
            #include "FieldLocalLighting.hlsl"
            struct Varyings {float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;};
            Varyings Vert(float4 v:POSITION,float3 n:NORMAL){
                Varyings o;o.normal=TransformObjectToWorldNormal(n);o.world=TransformObjectToWorld(v.xyz);o.pos=TransformWorldToHClip(o.world);
                return o;
            }
            float Seed(float2 p){float3 h=frac(p.xyx*.1031);h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
            float Wash(float2 p){
                float2 i=floor(p),f=frac(p);f=f*f*(3.-2.*f);
                return lerp(lerp(Seed(i),Seed(i+float2(1,0)),f.x),lerp(Seed(i+float2(0,1)),Seed(i+1),f.x),f.y);
            }
            half4 Frag(Varyings i):SV_Target{
                float2 p=i.world.xz;
                float2 slant=float2(p.x+p.y*.38,p.y-p.x*.22);
                float broad=Wash(slant*float2(.066,.14))*.65+Wash(slant*.33+11)*.35;
                float edge=smoothstep(.38,.52,broad)*.55+smoothstep(.55,.64,broad)*.45;
                // Pale stubble, sienna fallow and sage grass form broad strips along the hills.
                // Bend both boundaries in world space so the pattern carries over every hill mesh.
                float belt=p.y+.19*p.x+5.6*sin(p.x*.017)+2.8*sin(p.x*.032+p.y*.019);
                float tier=floor(belt/38.);
                float breadth=p.x-.21*p.y+10.*sin(p.y*.018)+tier*24.;
                float holding=floor(breadth/74.);
                float crop=Seed(float2(holding,tier)+19.);
                float2 borders=.5-abs(frac(float2(breadth/74.,belt/38.))-.5);
                float margin=smoothstep(.006,.042,min(borders.x,borders.y));
                half3 sage=lerp(half3(.46,.53,.34),half3(.61,.65,.42),broad);
                half3 stubble=lerp(half3(.63,.54,.34),half3(.81,.72,.47),broad);
                half3 umber=lerp(half3(.58,.48,.33),half3(.73,.59,.40),broad);
                half3 cropHue=crop<.38?sage:crop<.81?stubble:umber;
                float run=belt*(crop<.55?1.13:.57)+.7*sin(breadth*.073);
                float rows=cos(run*6.283)*saturate(1-fwidth(run)*2.);
                cropHue+=.025*rows;
                float farmstead=smoothstep(19.,71.,length((p-float2(6,13))*float2(.92,1.12)));
                half3 hue=lerp(half3(.43,.52,.34),half3(.61,.64,.42),edge);
                hue=lerp(hue,cropHue,margin*farmstead*.87);
                half pigment=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,slant*float2(.29,.48)).g;
                hue+=.045*(Wash(slant*float2(.8,2.6))-.5);
                half2 lane=SAMPLE_TEXTURE2D(_Lanes,sampler_Lanes,(p-_LaneBounds.xy)*_LaneBounds.zw).rg;
                half3 clay=lerp(half3(.76,.70,.57),half3(.87,.81,.66),Wash(slant*.83));
                clay=lerp(clay,half3(.66,.60,.48),lane.g*.65);
                hue=lerp(hue,clay,lane.r);
                #ifndef UNITY_COLORSPACE_GAMMA
                    hue=SRGBToLinear(hue);
                #endif
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 light=half3(.55,.63,.72)+sun.color*.52*lerp(.25,1.,sun.shadowAttenuation);
                // Keep the flat pasture colour continuous across the feet of the slopes.
                light*=1+.56*(dot(normalize(i.normal),sun.direction)-sun.direction.y);
                light*=lerp(half3(1,1,1),half3(.30,.36,.49),_FarmNightfall);
                light+=FieldLocalLighting(i.world,normalize(i.normal),i.pos);
                half fog=ComputeFogFactorZ0ToFar(max(0.,-TransformWorldToView(i.world).z-_ProjectionParams.y));
                return half4(MixFog(hue*light*(.93+.24*pigment),fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
