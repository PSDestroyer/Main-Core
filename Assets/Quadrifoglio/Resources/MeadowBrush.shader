Shader "Quadrifoglio/Meadow Brush"
{
    Properties { _Wind("Breeze",Float)=0.035
        _Wash("Paint grain",2D)="white" {}
        [HideInInspector] _CoverDistance("Cover distance",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D(_Wash); SAMPLER(sampler_Wash);
        CBUFFER_START(UnityPerMaterial)
        float _Wind, _CoverDistance;
        CBUFFER_END
        struct Attributes { float4 pos:POSITION; float3 normal:NORMAL; half4 tint:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 Bend(Attributes i)
        {
            float3 local=i.pos.xyz;
            if(_CoverDistance>0){
                float3 root=TransformObjectToWorld(float3(0,0,0));
                local*=1-smoothstep(_CoverDistance*.74,_CoverDistance,distance(root,_WorldSpaceCameraPos));
            }
            float3 p=TransformObjectToWorld(local);
            float wave=sin(p.z*.84+p.x*.6+_Time.y*1.15)+.36*sin(p.x*2.4-_Time.y*1.72);
            p.xz+=float2(1,.32)*(_Wind*i.uv.y*wave);
            return p;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma multi_compile_instancing
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "FieldLocalLighting.hlsl"
            struct Varyings {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half3 tint:TEXCOORD2; half fog:TEXCOORD3;};
            Varyings Vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;o.world=Bend(i);o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(i.normal);
                #ifdef UNITY_COLORSPACE_GAMMA
                    o.tint=i.tint.rgb;
                #else
                    o.tint=SRGBToLinear(i.tint.rgb);
                #endif
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half n=saturate(dot(normalize(i.normal),sun.direction)*.65+.35);
                half3 light=half3(.44,.52,.68)+sun.color*(.22+.67*n)*lerp(.36,1.0,sun.shadowAttenuation);
                light*=lerp(half3(1,1,1),half3(.30,.36,.49),_FarmNightfall);
                light+=FieldLocalLighting(i.world,normalize(i.normal),i.pos);
                float2 uv=float2(i.world.x*.42+i.world.z*.3,i.world.y*.63+i.world.z*.12);
                half paint=SAMPLE_TEXTURE2D(_Wash,sampler_Wash,uv).g;
                return half4(MixFog(i.tint*light*(.84+.55*paint),i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma multi_compile_instancing
            #pragma fragment Shadow
            float3 _LightDirection;
            float4 Cast(Attributes i):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 pos=ApplyShadowBias(Bend(i),TransformObjectToWorldNormal(i.normal),_LightDirection);
                return ApplyShadowClamping(TransformWorldToHClip(pos));
            }
            half4 Shadow():SV_Target{return 0;}
            ENDHLSL
        }
    }
}
