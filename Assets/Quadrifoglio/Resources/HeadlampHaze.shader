Shader "Quadrifoglio/Headlamp haze"
{
    Properties
    {
        _Strength("Night strength",Range(0,1))=1
        _Width("Volume diameter",Float)=6
        _Length("Visible length",Float)=12
        _Range("Lamp range",Float)=16
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" "RenderType"="Transparent" }
        Pass
        {
            Cull Front ZWrite Off ZTest Always
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Strength, _Width, _Length, _Range;
            CBUFFER_END

            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; };
            Varyings Vert(float3 positionOS:POSITION)
            {
                Varyings o;
                o.positionWS=TransformObjectToWorld(positionOS);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.positionCS);
                float raw=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
                #endif
                float3 surface=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP);
                float3 dir=-GetWorldSpaceNormalizeViewDir(i.positionWS);
                // Begin at the exit face and integrate backwards, in metres.
                float3 exitOS=TransformWorldToObject(i.positionWS);
                float3 back=mul((float3x3)unity_WorldToObject,-dir);
                float3 planes=(step(0,back)-.5-exitOS)/(back+lerp(-1e-7,1e-7,step(0,back)));
                float span=min(min(planes.x,planes.y),planes.z);
                span=min(span,dot(i.positionWS-GetCameraPositionWS(),dir));
                float skip=max(0,dot(i.positionWS-surface,dir));
                float stride=(span-skip)/20;
                if(stride<=0) discard;
                float3 samplePos=exitOS+back*(skip+stride*.5);
                float light=0;
                [unroll] for(int n=0;n<20;n++){
                    float z=saturate(samplePos.z+.5);
                    float radius=lerp(.09,_Width*.5,z);
                    float2 radial=samplePos.xy*(_Width/radius);
                    float edge=saturate(1-dot(radial,radial));
                    float metres=z*_Length;
                    light+=edge*edge*(1-smoothstep(_Range*.55,_Range,metres))/(1+.48*metres);
                    samplePos+=back*stride;
                }
                return half4(float3(1,.65,.30)*(light*stride*.19*_Strength),0);
            }
            ENDHLSL
        }
    }
}
