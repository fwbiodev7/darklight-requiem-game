Shader "Darklight/Remaster/SpriteLit"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite",2D)="white"{}
        _MaskTex("Lighting mask",2D)="white"{}
        _NormalMap("Normal",2D)="bump"{}
        [PerRendererData] _DLNormalMap("Sprite Fusion Normal",2D)="bump"{}
        _UseNormalMap("Use Normal Map",Float)=0
        _NormalStrength("Normal Strength",Range(0,2))=1.0
        _VampireMask("Original palette selectors",2D)="black"{}
        _Color("Tint",Color)=(1,1,1,1)
        _VampireForm("Form",Float)=0
        _WholeSprite("Whole character",Float)=0
        _AlphaClip("Pixel alpha",Range(0,1))=.65
        _WholeFrameId("Complete figure identity",Float)=0
        _ResonanceTint("Spectral echo",Float)=0
        [PerRendererData] _UnarmedResponse("Fist stance", Vector)=(0,0,0,0)
        [PerRendererData] _IdleBreath("Idle breath", Vector)=(0,0,0,0)
        [PerRendererData] _MantleMotion("Mantle", Vector)=(0,0,0,0)
        [PerRendererData] _MantleOrigin("Mantle anchor", Vector)=(0,0,0,0)
        _ActorLightStrength("Local actor edge light",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            Tags {"LightMode"="Universal2D"}
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../Includes/PlayerIrisPalette.hlsl"
            #pragma vertex LitVertex
            #pragma fragment LitFragment
            float _DLSurfaceLevel;
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            struct Attributes {COMMON_2D_INPUTS half4 color:COLOR; UNITY_SKINNED_VERTEX_INPUTS};
            struct Varyings {COMMON_2D_LIT_OUTPUTS half4 color:COLOR;float2 bridgeWorld:TEXCOORD7;};
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            TEXTURE2D(_VampireMask);SAMPLER(sampler_VampireMask);
            TEXTURE2D(_DLNormalMap);SAMPLER(sampler_DLNormalMap);
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;float _VampireForm,_WholeSprite,_AlphaClip,_WholeFrameId,_ResonanceTint,_BridgeForeground,_RuinFists;
            float4 _CanonicalSkinShift,_MantleMotion,_MantleOrigin,_UnarmedResponse,_IdleBreath;
            float _ActorLightStrength,_UseNormalMap,_NormalStrength;float4 _ActorLightDirection,_ActorLightColor,_ActorLightBounds,_ActorTexel;
            CBUFFER_END
            float _BridgeActorVisible;float4 _BridgeActorBounds;
            Varyings LitVertex(Attributes input)
            {
                if (_UnarmedResponse.w != 0)
                {
                    float2 p = (input.uv - _MantleOrigin.xy) * _MantleOrigin.zw;
                    float hips = smoothstep(.04, .85, p.y);
                    float hinge = smoothstep(.52, 1.06, p.y);
                    float2 axis = float2(p.x, p.y - .86);
                    float s, c;
                    sincos(_UnarmedResponse.z * _UnarmedResponse.w, s, c);
                    float2 turned = float2(axis.x*c + axis.y*s, axis.y*c - axis.x*s);
                    input.positionOS.xy += (turned-axis)*hinge + float2(_UnarmedResponse.x,-_UnarmedResponse.y)*hips;
                }
                if (any(_MantleMotion.xyz != 0))
                {
                    float2 local = (input.uv - _MantleOrigin.xy) * _MantleOrigin.zw;
                    float side = _MantleMotion.w == 0 ? abs(local.x) : local.x * _MantleMotion.w;
                    float hem = smoothstep(.18,.51,side) * smoothstep(.015,.26,local.y) * (1 - smoothstep(.45,1.38,local.y));
                    float hair = smoothstep(.14,.34,abs(local.x)) * smoothstep(1.32,1.56,local.y) * (1 - smoothstep(1.66,1.94,local.y));
                    float chest = smoothstep(.66,1.34,local.y);
                    input.positionOS.y += chest * _MantleMotion.x + hem * abs(_MantleMotion.z) * .36;
                    input.positionOS.x += hair * _MantleMotion.y + hem * _MantleMotion.z;
                }
                input.positionOS.xy += input.positionOS.y * _IdleBreath.xy;
                SetUpSpriteInstanceProperties();input.positionOS=UnityFlipSprite(input.positionOS,unity_SpriteProps.xy);
                Varyings o=CommonLitVertex(input);o.color=input.color*_Color*unity_SpriteColor;
                o.bridgeWorld=TransformObjectToWorld(input.positionOS).xy;return o;
            }
            half4 LitFragment(Varyings input):SV_Target
            {
                half4 main=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv);half3 sourcePigment=main.rgb;clip(main.a-_AlphaClip);
                if(_BridgeForeground>.5&&_BridgeActorVisible>.5&&input.bridgeWorld.x>=_BridgeActorBounds.x&&input.bridgeWorld.x<=_BridgeActorBounds.z&&input.bridgeWorld.y>=_BridgeActorBounds.y&&input.bridgeWorld.y<=_BridgeActorBounds.w)discard;
                if(_CanonicalSkinShift.w>.5&&(_RuinFists<.5||SAMPLE_TEXTURE2D(_VampireMask,sampler_VampireMask,input.uv).b>.5))
                {
                    float3 pigment=main.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    pigment=LinearToSRGB(pigment);
                    #endif
                    if(pigment.r>200.0/255&&pigment.g>75.0/255&&pigment.g<205.0/255&&pigment.b>35.0/255&&pigment.b<165.0/255&&pigment.r>pigment.g*1.25&&pigment.g>pigment.b*1.2)
                    {
                        pigment=saturate(pigment+_CanonicalSkinShift.rgb);
                        #ifndef UNITY_COLORSPACE_GAMMA
                        pigment=SRGBToLinear(pigment);
                        #endif
                        main.rgb=pigment;
                    }
                }
                half4 selectors=SAMPLE_TEXTURE2D(_VampireMask,sampler_VampireMask,input.uv);
                if(_WholeFrameId>.5)clip(.49-abs(round(selectors.a*255)-_WholeFrameId));
                if(_VampireForm>.5)
                {
                    half3 palette=_VampireForm>2.5?half3(.95,.96,1):_VampireForm>1.5?half3(.62,.16,.96):half3(.86,.035,.08);
                    if(_WholeSprite>.5&&_VampireForm>2.5&&selectors.b>.1)
                        main.rgb=lerp(half3(.12,.14,.18),half3(.97,.98,1),saturate((main.r-.08)*1.7));
                    if(selectors.r<.5&&selectors.g>.1)main.rgb=lerp(main.rgb,palette*max(.3,max(main.r,max(main.g,main.b))*1.3),selectors.g*.85);
                }
                if(selectors.r>.5)
                {
                    #ifndef UNITY_COLORSPACE_GAMMA
                    sourcePigment=LinearToSRGB(sourcePigment);
                    #endif
                    main.rgb=DarklightPlayerIris(sourcePigment);
                    #ifndef UNITY_COLORSPACE_GAMMA
                    main.rgb=SRGBToLinear(main.rgb);
                    #endif
                }
                if(_ResonanceTint>.5)main.rgb=max(main.r,max(main.g,main.b));
                if(_ActorLightStrength>0)
                {
                    float2 toward=_ActorLightDirection.zw;
                    float2 texel=_ActorTexel.xy;
                    float neighbor=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv+toward*texel*1.5).a;
                    float edge=1-smoothstep(.05,.65,neighbor);
                    float2 relative=(input.bridgeWorld-_ActorLightBounds.xy)/_ActorLightBounds.zw;
                    float facing=saturate(dot(relative,_ActorLightDirection.xy));
                    float amount=(edge*.48+facing*facing*.12)*_ActorLightStrength;
                    if (_DLSurfaceLevel>.01) {
                        // Narrow neutral glints on polished edges, broader dimmer response on cloth.
                        float chroma=max(main.r,max(main.g,main.b))-min(main.r,min(main.g,main.b));
                        float metal=smoothstep(.23,.72,main.g)*(1-smoothstep(.08,.28,chroma));
                        amount*=lerp(1,.82+metal*(.45+.7*edge),_DLSurfaceLevel);
                    }
                    main.rgb+=_ActorLightColor.rgb*amount;
                }
                main*=input.color;
                half3 normalTS=half3(0,0,1);
                if(_UseNormalMap>.5)
                {
                    half4 rawN=SAMPLE_TEXTURE2D(_DLNormalMap,sampler_DLNormalMap,input.uv);
                    half2 nxy=(rawN.xy*2.0-1.0)*_NormalStrength;
                    nxy.x*=unity_SpriteProps.x<0?-1.0:1.0;
                    nxy.y*=unity_SpriteProps.y<0?-1.0:1.0;
                    half nz=max(0.05,rawN.z*2.0-1.0);
                    normalTS=normalize(half3(nxy,nz));
                }
                SurfaceData2D surfaceData;InputData2D inputData;
                InitializeSurfaceData(main.rgb,main.a,half4(1,1,1,1),normalTS,surfaceData);
                InitializeInputData(input.uv,input.lightingUV,inputData);
                return CombinedShapeLightShared(surfaceData,inputData);
            }
            ENDHLSL
        }
    }
}
