Shader "Quadrifoglio/Painted Lettering"
{
    Properties { [MainTexture] _MainTex("Font atlas",2D)="white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 ink : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 ink : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(v.positionOS.xyz);
                o.uv=v.uv; o.ink=v.ink;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                return half4(i.ink.rgb, i.ink.a*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a);
            }
            ENDHLSL
        }
    }
}
