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
        _MaterialSpecular("Specular Strength",Range(0,1))=0.35
        _MaterialRoughness("Roughness",Range(0.05,1))=0.55
        _MaterialWetness("Wetness",Range(0,1))=0.0
        _MaterialEmissive("Emissive Strength",Range(0,2))=0.0
        _MaterialRim("Rim Strength",Range(0,1))=0.30
        _WindSway("Wind Sway",Range(0,1))=0.0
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
            float _MaterialSpecular,_MaterialRoughness,_MaterialWetness,_MaterialEmissive,_MaterialRim,_WindSway;
            CBUFFER_END
            float _BridgeActorVisible;float4 _BridgeActorBounds;
            float4 _DLGlobalWind,_DLImpactPulse,_DLLokiEmerald;
            float _DLBandSteps,_DLRegionWetness,_DLHd25Intensity;

            // Decodes both standard RGB tangent-space normals and 2-channel BC5 (RG + reconstructed Z).
            half3 DecodeSpriteNormal(half4 rawN, float strength)
            {
                half2 nxy=(rawN.xy*2.0-1.0)*strength;
                nxy.x*=unity_SpriteProps.x<0?-1.0:1.0;
                nxy.y*=unity_SpriteProps.y<0?-1.0:1.0;
                half zFromTex=rawN.z*2.0-1.0;
                half zRecon=sqrt(max(0.01h,1.0h-saturate(dot(nxy,nxy))));
                half nz=rawN.z<0.02h?zRecon:max(0.05h,zFromTex);
                return normalize(half3(nxy,nz));
            }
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
                if (_WindSway > 0.001)
                {
                    float tip = saturate(input.positionOS.y * 0.65);
                    float wPhase = _DLGlobalWind.z * (1.8 + _DLGlobalWind.w * 0.7) + input.positionOS.x * 2.1;
                    float sway = sin(wPhase) * 0.045 * _DLGlobalWind.x * tip * _WindSway;
                    input.positionOS.x += sway;
                }
                SetUpSpriteInstanceProperties();input.positionOS=UnityFlipSprite(input.positionOS,unity_SpriteProps.xy);
                Varyings o=CommonLitVertex(input);o.color=input.color*_Color*unity_SpriteColor;
                o.bridgeWorld=TransformObjectToWorld(input.positionOS).xy;
                if (_WindSway > 0.001 && _DLImpactPulse.z > 0.01)
                {
                    float2 delta = o.bridgeWorld - _DLImpactPulse.xy;
                    float dist = max(0.35, length(delta));
                    float push = saturate(1.0 - dist / 3.2) * _DLImpactPulse.z * 0.09 * _WindSway;
                    o.positionCS.xy += (delta / dist) * push * 0.04;
                }
                return o;
            }
            half4 LitFragment(Varyings input):SV_Target
            {
                half4 main=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv);half3 sourcePigment=main.rgb;clip(main.a-_AlphaClip);
                if(_BridgeForeground>.5&&_BridgeActorVisible>.5&&input.bridgeWorld.x>=_BridgeActorBounds.x&&input.bridgeWorld.x<=_BridgeActorBounds.z&&input.bridgeWorld.y>=_BridgeActorBounds.y&&input.bridgeWorld.y<=_BridgeActorBounds.w)discard;
                half4 selectors=SAMPLE_TEXTURE2D(_VampireMask,sampler_VampireMask,input.uv);
                if(_CanonicalSkinShift.w>.5&&(_RuinFists<.5||selectors.b>.5))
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
                // Gothic Eclipse HD 2.5.2: clearly visible quantized directional rim + warm/cool side wrap (scaled by video setting).
                half hd25=saturate(_DLHd25Intensity*0.5h)*2.0h;
                half lumaPre=dot(main.rgb,half3(0.2126h,0.7152h,0.0722h));
                if(_ActorLightStrength>0)
                {
                    float2 toward=_ActorLightDirection.zw;
                    float2 texel=_ActorTexel.xy;
                    float neighborNear=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv+toward*texel*2.0).a;
                    float neighborWide=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv+toward*texel*4.2).a;
                    float edge=max(1-smoothstep(.08,.72,neighborNear),(1-smoothstep(.08,.72,neighborWide))*.65);
                    float rimStep=_DLBandSteps>1.5 ? floor(edge*_DLBandSteps+0.5h)/_DLBandSteps : edge;
                    float2 relative=(input.bridgeWorld-_ActorLightBounds.xy)/_ActorLightBounds.zw;
                    float facing=saturate(dot(relative,_ActorLightDirection.xy)*1.15+0.12);
                    float sideWrap=facing*facing*0.28;
                    float amount=(rimStep*.88+sideWrap)*_ActorLightStrength*lerp(0.25h,1.25h,hd25*0.5h);
                    if (_DLSurfaceLevel>.01) {
                        float chromaPre=max(main.r,max(main.g,main.b))-min(main.r,min(main.g,main.b));
                        float metal=smoothstep(.20,.70,lumaPre)*(1-smoothstep(.08,.28,chromaPre));
                        amount*=lerp(1,.82+metal*(.65+.75*rimStep),_DLSurfaceLevel);
                    }
                    half3 rimTint=lerp(_ActorLightColor.rgb,half3(0.95h,0.95h,0.98h),0.18h);
                    main.rgb+=rimTint*amount;
                }
                main*=input.color;
                half3 normalTS=half3(0,0,1);
                if(_UseNormalMap>.5)
                {
                    half4 rawN=SAMPLE_TEXTURE2D(_DLNormalMap,sampler_DLNormalMap,input.uv);
                    normalTS=DecodeSpriteNormal(rawN,_NormalStrength);
                }
                // Material Evolution 2.5.2: metal, gold filigree (Ultimate Loki), wet stone, and cloth/foliage wrap.
                half luma=dot(main.rgb,half3(0.2126h,0.7152h,0.0722h));
                half chroma=max(main.r,max(main.g,main.b))-min(main.r,min(main.g,main.b));
                half metalMask=smoothstep(0.22h,0.68h,luma)*(1.0h-smoothstep(0.08h,0.28h,chroma));
                half goldMask=smoothstep(0.20h,0.52h,main.r)*smoothstep(0.12h,0.40h,main.g)*(1.0h-smoothstep(0.24h,0.50h,main.b))*step(main.g*0.92h,main.r);
                half wetEff=max(_MaterialWetness,_DLRegionWetness*0.55h);
                if(hd25>0.01 && _UseNormalMap>.5 && (_MaterialSpecular>0.01 || wetEff>0.05 || _MaterialRoughness>=0.70 || goldMask>0.05))
                {
                    half3 lightDir=normalize(half3(_ActorLightDirection.xy,0.62h));
                    half3 halfVec=normalize(lightDir+half3(0.0h,0.0h,1.0h));
                    half ndl=saturate(dot(normalTS,lightDir));
                    half ndh=saturate(dot(normalTS,halfVec));
                    if(_DLBandSteps>1.5)
                    {
                        ndl=floor(ndl*_DLBandSteps+0.5h)/_DLBandSteps;
                        ndh=floor(ndh*_DLBandSteps+0.5h)/_DLBandSteps;
                    }
                    half specPow=lerp(18.0h,5.0h,saturate(_MaterialRoughness));
                    half baseSpec=pow(max(0.0h,ndh),specPow);
                    half spec=baseSpec*(_MaterialSpecular*metalMask*0.95h+wetEff*0.52h*(1.0h-metalMask))*hd25;
                    half3 specTint=lerp(main.rgb,lerp(half3(0.86h,0.90h,0.98h),_ActorLightColor.rgb,0.52h),1.0h-metalMask*0.35h);
                    main.rgb+=specTint*spec;
                    // Distinct directional sheen on gold trim/filigree (Ultimate Loki horns, cuffs, cloak).
                    if(goldMask>0.05)
                    {
                        half goldGlint=(0.24h+baseSpec*1.25h)*(0.45h+ndl*0.55h)*goldMask*0.72h*hd25;
                        main.rgb+=lerp(half3(1.0h,0.85h,0.46h),_ActorLightColor.rgb,0.22h)*goldGlint;
                    }
                    // Noticeable backlight / subsurface wrap for cloth, cloaks, and foliage.
                    if(_MaterialRoughness>=0.70)
                    {
                        half wrap=saturate((-dot(normalTS.xy,lightDir.xy))*0.65h+0.20h)*(1.0h-abs(normalTS.z))*_MaterialRim;
                        main.rgb+=main.rgb*_ActorLightColor.rgb*(wrap*0.58h*hd25);
                    }
                }
                // Reactive combat impact edge catch on nearby geometry & props.
                if(_DLImpactPulse.z>0.02 && hd25>0.01)
                {
                    float dImp=length(input.bridgeWorld-_DLImpactPulse.xy);
                    float impFall=saturate(1.0-dImp/4.2)*_DLImpactPulse.z;
                    float edgeCatch=saturate(1.0-abs(normalTS.z))*0.75+0.25;
                    main.rgb+=half3(0.96h,0.92h,0.84h)*(impFall*edgeCatch*0.30h*hd25);
                }
                if(_MaterialEmissive>0.001)
                {
                    half emMask=smoothstep(0.52h,0.90h,luma);
                    main.rgb+=main.rgb*emMask*_MaterialEmissive*0.24h;
                }
                // Reactive World: subtle emerald rim when Ultimate Loki resonates nearby.
                if(_DLLokiEmerald.w>0.01)
                {
                    float dLoki=length(input.bridgeWorld-_DLLokiEmerald.xy);
                    float fall=saturate(1.0-dLoki/5.4)*_DLLokiEmerald.w;
                    float edge=saturate(1.0-abs(normalTS.z))*0.65+0.35;
                    main.rgb+=half3(0.14h,0.96h,0.56h)*(fall*edge*0.18h);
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
