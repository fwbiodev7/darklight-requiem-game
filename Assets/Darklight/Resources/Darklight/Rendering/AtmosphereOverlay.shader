Shader "Darklight/AtmosphereOverlay"
{
    Properties {
        [PerRendererData] _MainTex ("Soft sprite", 2D) = "white" {}
        _Mirror ("Reflection",Float)=0
        _FootY ("Contact",Float)=0
        _GroundFilter ("Ground filter only", Float) = 0
        _FilterColor ("Cold mineral palette", Color) = (.76,.85,.91,1)
        _Strength ("Filter opacity", Range(0,1)) = .6
        _Wetness ("Wet stone", Range(0,1)) = 0
        _LampReflection ("Amber reflection", Float) = 0
        _SurfaceClock ("Campaign time", Float) = 0
        _ClimatePalette ("Regional palette", Float) = 0
        _LutTexA ("LUT A", 2D) = "black" {}
        _LutTexB ("LUT B", 2D) = "black" {}
        _LutContribA ("LUT Contribution A", Range(0,1)) = 0
        _LutContribB ("LUT Contribution B", Range(0,1)) = 0
        _LutTransition ("LUT Transition", Range(0,1)) = 0
        _LutSaturation ("LUT Saturation", Range(0,2)) = 1
        _LutContrast ("LUT Contrast", Range(0.5,2)) = 1
        _LutExposureEV ("LUT Exposure EV", Range(-2,2)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
        struct V { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; fixed4 color:COLOR; };
        sampler2D _MainTex,_LutTexA,_LutTexB; float4 _MainTex_TexelSize;
        float _Mirror,_FootY,_DLSurfaceLevel; float4 _DLWetLamp, _DLWetTint, _DLWetLamp2, _DLWetTint2;
        float _GroundFilter,_Strength,_Wetness,_LampReflection,_SurfaceClock,_ClimatePalette; fixed4 _FilterColor;
        float _LutContribA,_LutContribB,_LutTransition,_LutSaturation,_LutContrast,_LutExposureEV;
        float3 SampleLutStrip(sampler2D lut, float3 c) {
            c = saturate(c);
            const float n = 32.0;
            float3 q = c * (n - 1.0);
            float lo = floor(q.b);
            float hi = min(lo + 1.0, n - 1.0);
            float2 uv0 = float2((lo * n + q.r + 0.5) / (n * n), (q.g + 0.5) / n);
            float2 uv1 = float2((hi * n + q.r + 0.5) / (n * n), uv0.y);
            return lerp(tex2D(lut, uv0).rgb, tex2D(lut, uv1).rgb, frac(q.b));
        }
        V vert(A a) { V v; v.vertex=UnityObjectToClipPos(a.vertex); v.world=mul(unity_ObjectToWorld,a.vertex).xy; v.uv=a.uv; v.color=a.color; return v; }
        fixed4 frag(V v):SV_Target {
            if(_Mirror>.5) {
                float row=floor(v.world.y*36);
                float ripple=sin(row*.91+_SurfaceClock*2.8+sin(row*.33));
                float depth=saturate((_FootY-v.world.y)*.85);
                float2 uv=v.uv+float2(floor(ripple*(2+depth*6))*_MainTex_TexelSize.x,0);
                float4 image=tex2D(_MainTex,uv);
                image.rgb=image.rgb*float3(.53,.69,.92)+float3(.012,.022,.043);
                image.a*=.59*(1-depth)*(.66+.34*ripple)*_DLSurfaceLevel;
                return image;
            }
            fixed4 c=tex2D(_MainTex,v.uv)*v.color;
            if(_GroundFilter>.5) {
                float luma=dot(c.rgb,float3(.2126,.7152,.0722));
                float3 desaturated=lerp(luma.xxx,c.rgb,.80);
                // Selective map-only contrast, green-gray shadows and pale cold highlights.
                float3 cold=desaturated*_FilterColor.rgb;
                cold=lerp(cold,cold*float3(.82,.94,1.02),saturate(1-luma)*.25);
                float warm=saturate((c.r-max(c.g,c.b)) * 4);
                float emissive=warm*smoothstep(.24,.68,luma);
                if (_ClimatePalette > 2.5) {
                    float violet=smoothstep(.13,.52,c.b-c.g)*smoothstep(.14,.52,c.r-c.g);
                    float3 ice=float3(luma*.52+c.b*.16,luma*1.11+c.b*.17,luma*1.52+c.b*.27);
                    cold=lerp(ice,desaturated,float3(.28,.15,.13));
                    emissive=max(emissive,violet);
                    // Crystallize lit top edges in pixel-sized patches. Stay inside each floor module.
                    float2 upperUv=clamp(v.uv+float2(0,abs(_MainTex_TexelSize.y)),.5*_MainTex_TexelSize.xy,1-.5*_MainTex_TexelSize.xy);
                    float3 above=tex2D(_MainTex,upperUv).rgb*v.color.rgb;
                    float rim=smoothstep(.026,.13,luma-dot(above,float3(.2126,.7152,.0722)));
                    float2 cell=floor(v.world*24);
                    float patch=frac(dot(cell,float2(.618,.371)));
                    float frost=rim*smoothstep(.26,.68,patch)*smoothstep(.09,.31,luma)*(1-emissive);
                    cold=lerp(cold,float3(.65,.79,.98),frost*.34);
                } else if (_ClimatePalette > 1.5) {
                    float3 cloudy=c.rgb*float3(1.12,1.15,1.18)+float3(.058,.069,.083)*(1-luma);
                    cold=lerp(cloudy,c.rgb,.18);
                } else if (_ClimatePalette > .5) {
                    float3 wetStone=desaturated*float3(.64,.78,1.00)+float3(.003,.013,.034);
                    cold=lerp(wetStone,c.rgb,.16);
                }
                if (_LutContribA > .001 || _LutContribB > .001) {
                    // Balanced selective LUT: avoid double-darkening stone textures; lift shadows slightly and keep edges crisp.
                    float3 exposed = saturate(c.rgb * exp2(_LutExposureEV + 0.08));
                    float gLuma = dot(exposed, float3(.2126,.7152,.0722));
                    float3 sat = lerp(gLuma.xxx, exposed, lerp(1.0, _LutSaturation, 0.85));
                    float3 con = saturate((sat - 0.5) * lerp(1.0, _LutContrast, 0.72) + 0.5);
                    float3 ca = lerp(con, SampleLutStrip(_LutTexA, con), saturate(_LutContribA * 0.85));
                    float3 cb = lerp(con, SampleLutStrip(_LutTexB, con), saturate(_LutContribB * 0.85));
                    float3 graded = lerp(ca, cb, saturate(_LutTransition));
                    float highlightPreserve = smoothstep(.22, .78, luma) * .28;
                    c.rgb = lerp(c.rgb, graded, (1 - warm) * (1 - highlightPreserve));
                } else {
                    c.rgb=lerp(saturate(cold),c.rgb,warm);
                }
                if (_Wetness>0) {
                    // Elongated glints in the stone, stable while the camera pans.
                    float2 pixel=floor(v.world*48);
                    float2 basinCell=floor(pixel/float2(27,16));
                    float basin=smoothstep(.62,.95,frac(dot(basinCell,float2(.618,.472))));
                    float glint=frac((pixel.y+floor(pixel.x/6)+floor(_SurfaceClock*3))*.173);
                    float streak=smoothstep(.81,.98,glint);
                    c.rgb+=float3(.025,.04,.055)*basin*streak*_Wetness*(1-warm);
                }
                if (_DLSurfaceLevel>.01 && _Wetness>0) {
                    // Stable world pixels. Height comes from the painted stone, never the HUD.
                    float2 p=floor(v.world*32)/32;
                    float2 t=abs(_MainTex_TexelSize.xy);
                    float2 uv=clamp(v.uv,t,1-t);
                    float2 slope=float2(tex2D(_MainTex,uv+float2(t.x,0)).g,tex2D(_MainTex,uv+float2(0,t.y)).g)-tex2D(_MainTex,uv).gg;
                    float3 n=normalize(float3(-slope*4,1));
                    float pools=saturate(1-length(slope)*18);
                    float water=.16*pools*smoothstep(.01,.06,luma);
                    float wave=sin(p.y*38+sin(p.x*3.2+_SurfaceClock*.73)*1.9+_SurfaceClock*1.2);
                    float ridge=smoothstep(.30,.94,wave);
                    float stone=smoothstep(.002,.031,luma)*(1-smoothstep(.12,.25,luma))*(1-warm);
                    float2 d=p-_DLWetLamp.xy;
                    d.x+=wave*.052;
                    float trace=saturate(1-abs(d.x)*1.58)*saturate(1-abs(d.y+1.1)*.72);
                    float cool=saturate(dot(n,normalize(float3(.28,.46,.85))));
                    float3 sky=float3(.052,.125,.224)*(.07+water*(.28+1.28*ridge))*cool*cool;
                    float2 d2=p-_DLWetLamp2.xy;
                    d2.x+=wave*.052;
                    float trace2=saturate(1-abs(d2.x)*1.58)*saturate(1-abs(d2.y+1.1)*.72);
                    float3 lamp=(_DLWetTint.rgb*trace*trace*_DLWetLamp.z+_DLWetTint2.rgb*trace2*trace2*_DLWetLamp2.z)*(.22+1.15*ridge);
                    float2 q=p*float2(1.1,2.1);
                    float age=frac(_SurfaceClock*.84+dot(floor(q),float2(.312,.723)));
                    float ring=(1-smoothstep(.012,.067,abs(length(frac(q)-.5)-age*.43)))*(1-age);
                    float shafts=pow(saturate(.5+.5*sin(p.x*3.3-p.y*1.1+sin(p.x*.9))),8);
                    float cavity=saturate((slope.x+slope.y)*6);
                    c.rgb*=1-.40*cavity*_DLSurfaceLevel;
                    c.rgb+=floor((sky*.7+lamp*2+float3(.1,.2,.35)*(water*ring+.23*shafts))*48+.5)/48*stone*_Wetness*_DLSurfaceLevel;
                }
                c.a*=_Strength*(1-emissive*.88);
            } else if (_LampReflection>.5) {
                float2 pixel=floor(v.world*48)/48;
                float stripe=sin(pixel.y*43+1.9*sin(pixel.x*4+_SurfaceClock*.6));
                c.a*=lerp(.09,.95,smoothstep(.38,.98,stripe));
            }
            return c;
        }
        ENDCG
        Pass { Tags { "LightMode"="Universal2D" } CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
        ENDCG }
        Pass { Tags { "LightMode"="SRPDefaultUnlit" } CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
        ENDCG }
    }
}
