Shader "Darklight/Remaster/WholeShadow"
{
    Properties { _ProjectionMode("Projection mode", Float)=2  [PerRendererData] _MainTex("Whole sprite",2D)="white"{} _VampireMask("Owner selectors",2D)="black"{} _WholeFrameId("Whole identity",Float)=0 _ShadowColor("Shadow",Color)=(.02,.03,.04,.4) }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags {"LightMode"="Universal2D"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float _DLSurfaceLevel;
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A{float3 positionOS:POSITION;float2 uv:TEXCOORD0;};struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);TEXTURE2D(_VampireMask);SAMPLER(sampler_VampireMask);
            CBUFFER_START(UnityPerMaterial)
            float4 _ShadowColor;float _WholeFrameId;float _ProjectionMode;
            CBUFFER_END
            V vert(A a){V v;v.positionCS=TransformObjectToHClip(a.positionOS);v.uv=a.uv;return v;}
            half4 frag(V v):SV_Target
            {
                // One sample per virtual pixel, centred on a 360-line grid. The
                // projection follows the actor; do not round separate mesh vertices.
                float pitch = max(1.0, round(_ScaledScreenParams.y / (_ProjectionMode > 2.5 ? 540.0 : 360.0)));
                float2 sampleOffset = (floor(v.positionCS.xy / pitch) + .5) * pitch - v.positionCS.xy;
                float2 cell = v.uv + ddx(v.uv) * sampleOffset.x + ddy(v.uv) * sampleOffset.y;
                if(v.uv.x < -.5)
                {
                    float2 p = cell + float2(2,0);
                    float opacity = saturate(1-dot(p,p));
                    opacity=saturate(opacity+_DLSurfaceLevel*.12*opacity*(1-abs(p.x)));
                    return half4(_ShadowColor.rgb,floor(opacity * opacity * 4 + .5) * .27 * _ShadowColor.a);
                }
                clip(_ProjectionMode - 1.5); float alpha=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,cell).a;clip(alpha-.65);
                float owner=round(SAMPLE_TEXTURE2D(_VampireMask,sampler_VampireMask,cell).a*255);if(_WholeFrameId>.5)clip(.49-abs(owner-_WholeFrameId));
                return half4(_ShadowColor.rgb,_ShadowColor.a);
            }
            ENDHLSL
        }
    }
}
