Shader "Darklight/DynamicSilhouette"
{
    Properties
    {
        [PerRendererData] _MainTex("Current whole actor frame",2D)="white"{}
        _AlphaClip("Actor edge threshold",Range(0,1))=.65
        _SilhouetteColor("Dark translucent silhouette",Color)=(.16,.18,.2,.48)
    }
    SubShader
    {
        Tags{"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True"}
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags{"LightMode"="Universal2D"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes {float3 positionOS:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            TEXTURE2D(_Mask0);SAMPLER(sampler_Mask0);
            TEXTURE2D(_Mask1);SAMPLER(sampler_Mask1);
            TEXTURE2D(_Mask2);SAMPLER(sampler_Mask2);
            TEXTURE2D(_Mask3);SAMPLER(sampler_Mask3);
            float4x4 _Mask0WorldToLocal,_Mask1WorldToLocal,_Mask2WorldToLocal,_Mask3WorldToLocal;
            float4 _Mask0Bounds,_Mask1Bounds,_Mask2Bounds,_Mask3Bounds;
            float4 _Mask0Rect,_Mask1Rect,_Mask2Rect,_Mask3Rect;
            float4 _Mask0Flip,_Mask1Flip,_Mask2Flip,_Mask3Flip;
            float4 _SilhouetteColor,_IdleBreath;
            float _SilhouetteFade,_MaskCount,_AlphaClip;
            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 p=i.positionOS;p.xy+=p.y*_IdleBreath.xy;
                o.world=TransformObjectToWorld(p);o.positionCS=TransformWorldToHClip(o.world);o.uv=i.uv;
                return o;
            }
            float2 MaskUV(float3 world,float4x4 inverse,float4 bounds,float4 rect,float4 flip,out float inside)
            {
                float2 p=mul(inverse,float4(world,1)).xy;
                p*=flip.xy;
                float2 q=(p-bounds.xy)/bounds.zw;
                inside=step(0,q.x)*step(0,q.y)*step(q.x,1)*step(q.y,1);
                return rect.xy+q*rect.zw;
            }
            half4 frag(Varyings i):SV_Target
            {
                half a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a;
                clip(a-_AlphaClip);
                float inside;
                float2 uv=MaskUV(i.world,_Mask0WorldToLocal,_Mask0Bounds,_Mask0Rect,_Mask0Flip,inside);
                float cover=step(.6,SAMPLE_TEXTURE2D(_Mask0,sampler_Mask0,uv).a)*inside;
                if(_MaskCount>1.5){
                    uv=MaskUV(i.world,_Mask1WorldToLocal,_Mask1Bounds,_Mask1Rect,_Mask1Flip,inside);
                    cover=max(cover,step(.6,SAMPLE_TEXTURE2D(_Mask1,sampler_Mask1,uv).a)*inside);
                }
                if(_MaskCount>2.5){
                    uv=MaskUV(i.world,_Mask2WorldToLocal,_Mask2Bounds,_Mask2Rect,_Mask2Flip,inside);
                    cover=max(cover,step(.6,SAMPLE_TEXTURE2D(_Mask2,sampler_Mask2,uv).a)*inside);
                }
                if(_MaskCount>3.5){
                    uv=MaskUV(i.world,_Mask3WorldToLocal,_Mask3Bounds,_Mask3Rect,_Mask3Flip,inside);
                    cover=max(cover,step(.6,SAMPLE_TEXTURE2D(_Mask3,sampler_Mask3,uv).a)*inside);
                }
                clip(cover-.5);
                return half4(_SilhouetteColor.rgb,a*_SilhouetteColor.a*_SilhouetteFade);
            }
            ENDHLSL
        }
    }
}
