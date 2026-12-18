Shader "Darklight/PixelSprite"
{
    Properties { [PerRendererData] _IdleBreath ("Idle breath", Vector) = (0,0,0,0) [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) _AlphaClip ("Edge threshold", Range(0,1)) = 0.65 _VampireMask ("Original selectors", 2D) = "black" {} _VampireForm ("Vampire palette", Float) = 0 _WholeSprite ("Complete supplied character", Float) = 0 _WholeFrameId ("Whole figure identity", Float) = 0 _EraseHead ("Legacy attachment", Float) = 0 _DarkForm ("Form", Float) = 0 _HeadThreshold ("Hair height", Float) = 1.5 _WingOnly ("Spectral overlay", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Includes/PlayerIrisPalette.hlsl"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float height:TEXCOORD1; float side:TEXCOORD2; float2 sourceUV:TEXCOORD3; float2 world:TEXCOORD4; };
            sampler2D _VampireMask; float _VampireForm,_EraseHead,_WholeSprite,_WholeFrameId,_RuinFists; sampler2D _MainTex; fixed4 _Color; float _AlphaClip,_DarkForm,_HeadThreshold,_WingOnly,_ResonanceTint;float4 _CanonicalSkinShift; float4 _IdleBreath;
            sampler2D _OcclusionTex;float _LayerOcclusion,_OcclusionChin,_Physique;float4 _OcclusionScale,_OcclusionOffset,_OcclusionRect,_OcclusionStep;
            float _BridgeForeground,_BridgeActorVisible;float4 _BridgeActorBounds;
            v2f vert(appdata v) { v2f o; float4 idleVertex=v.vertex;
                idleVertex.xy+=max(0,v.vertex.y)*_IdleBreath.xy;
                o.vertex=UnityObjectToClipPos(idleVertex); o.uv=v.uv; o.color=v.color*_Color; o.height=v.vertex.y;o.side=v.vertex.x;o.sourceUV=v.vertex.xy*_OcclusionScale.xy+_OcclusionOffset.xy;o.world=mul(unity_ObjectToWorld,v.vertex).xy; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c=tex2D(_MainTex,i.uv);float3 sourcePigment=c.rgb; clip(c.a-_AlphaClip);
                if(_BridgeForeground>.5&&_BridgeActorVisible>.5&&i.world.x>=_BridgeActorBounds.x&&i.world.x<=_BridgeActorBounds.z&&i.world.y>=_BridgeActorBounds.y&&i.world.y<=_BridgeActorBounds.w)discard;
                if(_CanonicalSkinShift.w>.5&&(_RuinFists<.5||tex2D(_VampireMask,i.uv).b>.5))
                {
                    float3 pigment=c.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    pigment=LinearToGammaSpace(pigment);
                    #endif
                    // Warm flesh only. Dark hair/clothes, silver and red/purple
                    // blade/energy do not enter this reference-color interval.
                    if(pigment.r>200.0/255 && pigment.g>75.0/255 && pigment.g<205.0/255 && pigment.b>35.0/255 && pigment.b<165.0/255 && pigment.r>pigment.g*1.25 && pigment.g>pigment.b*1.2)
                    {
                        pigment=saturate(pigment+_CanonicalSkinShift.rgb);
                        #ifndef UNITY_COLORSPACE_GAMMA
                        pigment=GammaToLinearSpace(pigment);
                        #endif
                        c.rgb=pigment;
                    }
                }
                if(_LayerOcclusion>.5)
                {
                    bool inside=i.sourceUV.x>=_OcclusionRect.x&&i.sourceUV.y>=_OcclusionRect.y&&i.sourceUV.x<=_OcclusionRect.z&&i.sourceUV.y<=_OcclusionRect.w;
                    fixed4 base=inside?tex2D(_OcclusionTex,i.sourceUV):fixed4(0,0,0,0);
                    if(_LayerOcclusion>1.5)
                    {
                        float nearby=0;
                        for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)nearby=max(nearby,tex2D(_OcclusionTex,i.sourceUV+float2(x,y)*_OcclusionStep.xy).a);
                        if(nearby<.65||base.a>=.65)discard;
                    }
                    else if(base.a>=.65)
                    {
                        bool steel=base.r>.4&&abs(base.r-base.g)<.07&&abs(base.r-base.b)<.12;
                        bool skin=base.r>.6&&base.g>.25&&base.g<.78&&base.b<.65&&base.r>base.g;
                        bool blade=base.r>.5&&base.g<.18&&base.b<.25;
                        if(blade||skin||i.sourceUV.y<_OcclusionChin&&steel)discard;
                    }
                }
                if(_WingOnly>.5) { if(!(c.b>c.r*1.15 && c.r>c.g*1.2))discard; }
                if(_DarkForm>2.5 && i.height>_HeadThreshold && c.r>.1 && c.r<.58 && c.r>c.g*1.16 && c.g>c.b*1.08)
                    c.rgb=lerp(float3(.35,.37,.42),float3(.92,.94,1),saturate(c.r*1.6));
                if(_DarkForm>1.5 && c.r>.5 && c.g<.3 && c.b<.3)
                    c.rgb=_DarkForm>2.5?float3(.9,.92,1):float3(.65,.15,1);
                // Retain the Rock skin's bare arms during every animated action.
                if(_DarkForm>.5 && i.height>.45 && i.height<_HeadThreshold-.2 && abs(i.side)>.16 && c.r>.65 && c.g>.25 && c.g<.72 && c.b<.6)
                    c.rgb=lerp(c.rgb,_DarkForm>2.5?float3(.95,.96,1):_DarkForm>1.5?float3(.65,.2,1):float3(1,.12,.18),.24);
                if(_ResonanceTint>.5)c.rgb=max(c.r,max(c.g,c.b));
                if(_Physique>.5&&i.height>.6&&i.height<_HeadThreshold-.2&&abs(i.side)>.16&&c.r>.65&&c.g>.25&&c.g<.72&&c.b<.6)
                    c.rgb*=1-(_Physique>1.5?.07:.035);
                fixed4 selectors=tex2D(_VampireMask,i.uv); if(_WholeFrameId>.5)clip(.49-abs(round(selectors.a*255)-_WholeFrameId));
                if(_VampireForm>.5)
                {
                    fixed3 palette=_VampireForm>2.5?fixed3(.95,.96,1):_VampireForm>1.5?fixed3(.62,.16,.96):fixed3(.86,.035,.08);
                    if(_WholeSprite>.5&&_VampireForm>2.5&&selectors.b>.1)
                        c.rgb=lerp(float3(.12,.14,.18),float3(.97,.98,1),saturate((c.r-.08)*1.7));
                    if(selectors.r<.5&&selectors.g>.1)c.rgb=lerp(c.rgb,palette*max(.3,max(c.r,max(c.g,c.b))*1.3),selectors.g*.85);
                }
                if(selectors.r>.5)
                {
                    #ifndef UNITY_COLORSPACE_GAMMA
                    sourcePigment=float3(LinearToGammaSpaceExact(sourcePigment.r),LinearToGammaSpaceExact(sourcePigment.g),LinearToGammaSpaceExact(sourcePigment.b));
                    #endif
                    c.rgb=DarklightPlayerIris(sourcePigment);
                    #ifndef UNITY_COLORSPACE_GAMMA
                    c.rgb=float3(GammaToLinearSpaceExact(c.r),GammaToLinearSpaceExact(c.g),GammaToLinearSpaceExact(c.b));
                    #endif
                }
                if(_ResonanceTint>.5)c.rgb=max(c.r,max(c.g,c.b));
                return c*i.color;
            }
            ENDCG
        }
    }
}

