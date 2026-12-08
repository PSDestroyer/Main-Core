Shader "Quadrifoglio/Postcard Sky"
{
    Properties { _Night ("Evening wash", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float _Night;
            struct Varyings { float4 positionCS : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float4 pos : POSITION)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(pos.xyz);
                o.ray=pos.xyz;
                return o;
            }
            float Hash(float2 p) { float3 v=frac(p.xyx*.1031); v+=dot(v,v.yzx+33.33); return frac((v.x+v.y)*v.z); }
            float Noise(float2 p)
            {
                float2 cell=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),
                            lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
            }
            // Rounded banks of cumulus above a low patchwork valley. Longitude wraps at the seam.
            float Cloud(float longitude,float altitude)
            {
                float sector=longitude*10;
                float key=floor(sector);
                float x=frac(sector)-.5;
                float h=Hash(float2(key,11));
                float y=(altitude-(.12+.24*h))*(1.45+.8*Hash(float2(key,7)));
                float scale=.58+.34*Hash(float2(key,23));
                float2 p=float2(x,y)/scale;
                p+=.036*float2(Noise(float2(x*31+key,y*21)),Noise(float2(x*46+key*.3,y*37)))-.018;
                float l=4;
                for(int k=0;k<5;k++){
                    float r=Hash(float2(key,k+31));
                    float cx=(k-2)*.094;
                    float cy=(.25-abs(cx))*(.32+.47*r)-.07;
                    float2 radius=float2(.105+.085*r,.070+.075*r);
                    l=min(l,length((p-float2(cx,cy))/radius));
                }
                return 1-l+(.5-Noise(float2(sector*44,altitude*115)))*.18;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d=normalize(i.ray);
                float a=atan2(d.x,d.z);
                float longitude=frac(a*.15915494+.5);
                float3 sky=lerp(float3(.99,.85,.75),float3(.36,.66,.91),smoothstep(-.03,.43,d.y));
                sky=lerp(sky,float3(.22,.49,.77),smoothstep(.35,1,d.y)*.65);
                float cloud=Cloud(longitude,d.y);
                float rim=Cloud(longitude+.0015,d.y-.013);
                float3 cotton=lerp(float3(.76,.80,.88),float3(1,.97,.88),smoothstep(-.16,.18,rim));
                sky=lerp(sky,cotton,smoothstep(-.012,.018,cloud)*smoothstep(.05,.15,d.y));
                float2 compass=float2(sin(a),cos(a));
                float hillWash=Noise(compass*21.+float2(d.y*41.,d.y*28.));
                float ridge=.10+.030*sin(5*a+.8)+.023*sin(9*a)+.011*sin(19*a);
                sky=lerp(sky,float3(.70,.70,.76)+.032*(hillWash-.5),1-smoothstep(ridge-.001,ridge+.001,d.y));
                float middle=.066+.025*sin(6*a-.7)+.011*sin(14*a);
                // Broken lines of poplars follow the ridge. The farm plots below follow its slope.
                float cells=longitude*252.;
                float bunch=Noise(compass*17.+4.);
                float height=smoothstep(.54,.72,bunch)*(.001+.010*Hash(float2(floor(cells),41)));
                float crown=saturate(1.-abs(frac(cells)-.5)*3.);
                float treeLine=middle+height*crown;
                float3 olive=lerp(float3(.48,.60,.62),float3(.58,.65,.63),hillWash);
                float parcels=Noise(compass*26.+(middle-d.y)*float2(73.,129.));
                olive+=float3(.036,.028,.006)*(smoothstep(.44,.55,parcels)-.5);
                sky=lerp(sky,olive,1-smoothstep(treeLine-.0008,treeLine+.0008,d.y));
                float low=.026+.018*sin(7*a)+.012*sin(16*a+.7);
                float field=smoothstep(.47,.51,Noise(float2(sin(a)*12+cos(a)*6,d.y*38+cos(a)*2)));
                float furrow=.5+.5*cos((d.y+.018*sin(8*a))*1450.);
                float3 stubble=lerp(float3(.54,.61,.49),float3(.76,.70,.49),field);
                stubble+=.024*field*(furrow-.5)+.035*(hillWash-.5);
                sky=lerp(sky,stubble,1-smoothstep(low-.001,low+.001,d.y));
                float moon = 1-smoothstep(.014,.019,distance(d,normalize(float3(.28,.32,.90))));
                float3 dusk = sky*float3(.33,.42,.61)+float3(.035,.035,.075);
                sky=lerp(sky,lerp(dusk,float3(.94,.91,.73),moon),_Night);
                #ifndef UNITY_COLORSPACE_GAMMA
                    sky=SRGBToLinear(sky);
                #endif
                // The part of the sky dome below the horizon meets the fog at the far edge of the farm.
                sky=lerp(sky,unity_FogColor.rgb,smoothstep(.003,.08,-d.y));
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
