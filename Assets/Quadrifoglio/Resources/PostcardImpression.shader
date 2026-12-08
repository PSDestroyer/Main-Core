Shader "Quadrifoglio/Key impression"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 Vert(uint vertexID:SV_VertexID):SV_POSITION{return GetFullScreenTriangleVertexPosition(vertexID);}
            float Depth(float2 uv){return LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);}
            half4 Frag(float4 position:SV_POSITION):SV_Target{
                float2 uv=GetNormalizedScreenSpaceUV(position);
                float2 stepUV=rcp(_ScaledScreenParams.xy)*clamp(_ScaledScreenParams.y/660.,.90,1.8);
                float d=Depth(uv);
                float2 dx=float2(stepUV.x,0),dy=float2(0,stepUV.y);
                float west=Depth(uv-dx),east=Depth(uv+dx),north=Depth(uv+dy),south=Depth(uv-dy);
                // The second difference rejects a continuous sloping surface, including the near road.
                float edge=max((east+west-2*d),(north+south-2*d))/max(.45,d);
                float hatch=smoothstep(.025,.14,edge)*(1.-smoothstep(14.,65.,d));
                float tooth=frac(52.9829189*frac(dot(floor(position.xy),float2(.06711056,.00583715))));
                float alpha=hatch*(.27+.18*tooth)+tooth*.024;
                return half4(.066,.073,.056,alpha);
            }
            ENDHLSL
        }
    }
}
