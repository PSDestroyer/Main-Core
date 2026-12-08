Shader "Quadrifoglio/Stack smoke"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes {float4 pos:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
            struct Varyings {float4 pos:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
            Varyings Vert(Attributes v){Varyings o;o.pos=TransformObjectToHClip(v.pos.xyz);o.color=v.color;o.uv=v.uv;return o;}
            half4 Frag(Varyings i):SV_Target{
                float2 q=i.uv*2.-1.;float a=atan2(q.y,q.x);
                float edge=length(q)+.065*sin(a*3.+.7)+.048*cos(a*5.);
                return half4(i.color.rgb,i.color.a*(1.-smoothstep(.39,.96,edge)));
            }
            ENDHLSL
        }
    }
}
