Shader "Darklight/AtmosphereOverlay"
{
    Properties {
        [PerRendererData] _MainTex ("Soft sprite", 2D) = "white" {}
        _AshProp ("Ash Street material", Float)=0
        _RainVeil ("Lunar rain",Float)=0
        _DropDensity ("Rain density",Float)=1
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
        float4 _Relief; float _DropDensity; float _AshProp; float4 _SkyView; float _RainVeil; float _Mirror,_FootY,_DLSurfaceLevel; float4 _DLWetLamp, _DLWetTint, _DLWetLamp2, _DLWetTint2;
        float _DLVideoFogOff,_DLVideoShaftsOff,_DLVideoReflectionsOff;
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
        float rainLine(float2 p,float time,float seed)
        {
            float2 g=float2((p.x-p.y*.27)*6.8+seed,(p.y+time*5.9)*.82);
            float2 id=floor(g);
            float rnd=frac(52.982*frac(dot(id,float2(.06711,.005837))));
            float2 local=frac(g);
            float dx=abs(local.x-(.09+.82*frac(rnd*19.73)));
            float dy=abs(local.y-(.19+.62*frac(rnd*5.29)));
            return (1-smoothstep(.01,.061,dx))*(1-smoothstep(.012,.145,dy))*smoothstep(.45,1,rnd);
        }
        fixed4 frag(V v):SV_Target {
            if(_AshProp>.5) {
                float2 local=frac(v.uv*2);
                float2 uv=v.uv;
                if(_AshProp>1.5 && uv.x<.5)
                    uv.x+=floor(sin(_SurfaceClock*1.32+local.y*3)*local.y*local.y*5)*_MainTex_TexelSize.x;
                float4 paint=tex2D(_MainTex,uv);
                clip(paint.a-.52);
                float3 pigment=paint.rgb;
                float top=smoothstep(.37,.98,local.y);
                float2 texel=abs(_MainTex_TexelSize.xy)*3;
                float height=paint.g;
                float2 normal=float2(height-tex2D(_MainTex,uv+float2(texel.x,0)).g,
                                     height-tex2D(_MainTex,uv+float2(0,texel.y)).g);
                float gold=saturate((pigment.r-pigment.b)*4)*smoothstep(.04,.25,pigment.g);
                float sheen=saturate(dot(normal,float2(1.8,3.5)));
                float jade=smoothstep(.21,.61,pigment.g-pigment.r);
                float3 stone=pigment*float3(.40,.49,.70);
                if(_AshProp<1.5) {
                    float torch=top*top*(.55+.45*_DLSurfaceLevel);
                    stone+=pigment*float3(1.5,.69,.16)*torch;
                    stone+=float3(1,.53,.13)*gold*(.16+.29*top);
                    stone+=sheen*(.24+gold)*lerp(float3(.22,.33,.49),float3(1,.53,.18),top);
                } else {
                    float pulse=.8+.2*sin(_SurfaceClock*2);
                    stone+=float3(.1,.77,.47)*jade*pulse;
                    stone+=sheen*float3(.09,.19,.23)*top;
                    stone+=pigment*top*float3(.36,.28,.18);
                }
                return float4(stone,1);
            }
            if(_RainVeil>.5) {
                float2 uv=(v.world-_SkyView.xy)*_SkyView.zw+.5;
                float2 p=floor(v.world*64)/64;
                float time=_SurfaceClock;
                float h=1-uv.y;
                float wisps=.5+.24*sin(p.x*2.1+p.y*3.4+time*.31)+.16*sin(p.x*.8-p.y*5.6+time*.19)+.10*sin(p.y*8.7+sin(p.x*3.2));
                float mist=saturate(.37+wisps);
                float beam=uv.x-.49*h-.082;
                float width=.033+.083*h+.008*sin(beam*57+h*4+time*.15);
                float stria=.62+.2*sin(beam*99+sin(beam*73))+.18*sin(beam*181+time*.15);
                float shafts=(1-smoothstep(.002,width,abs(beam)))*stria;
                shafts+=.48*(1-smoothstep(.001,width*.42,abs(beam-.103)));
                shafts+=.35*(1-smoothstep(.001,width*.31,abs(beam+.082)));
                shafts*=saturate(1-h*1.58)*.38*mist;
                float drift=p.x*.92-time*.21;
                float veil=.075*(1-smoothstep(.01,.105,abs(uv.y-.25-.044*sin(drift)-.012*sin(drift*3))))*smoothstep(.08,.42,abs(uv.x-.5));
                veil+=.044*(1-smoothstep(.01,.084,abs(uv.y-.66-.047*sin(drift*.72+time*.34))));
                float rain=rainLine(v.world,time,3.14)*.42+rainLine(v.world*1.48,time*1.22,9.8)*.21;
                float focus=smoothstep(.06,.27,length((uv-.5)*float2(1.6,1)));
                float amount=(shafts*.76*(1-_DLVideoShaftsOff)+veil*mist*mist*.28*(1-_DLVideoFogOff)+rain*_DropDensity*(.5+.72*focus))*_DLSurfaceLevel;
                return float4(.31,.54,.87,saturate(amount));
            }
            if(_Mirror>.5) {
                if(_DLVideoReflectionsOff>.5) return 0;
                // The south stair flight breaks the wet surface of the landing.
                float2 steps=abs(v.world-float2(0,-23.48));
                float risers=(1-smoothstep(3.86,4.12,steps.x))*(1-smoothstep(1.10,1.22,steps.y));
                float row=floor(v.world.y*36);
                float ripple=sin(row*.91+_SurfaceClock*2.8+sin(row*.33));
                float depth=saturate((_FootY-v.world.y)*.57);
                float2 uv=v.uv+float2(floor(ripple*(2+depth*6))*_MainTex_TexelSize.x,0);
                float4 image=tex2D(_MainTex,uv);
                image.rgb=image.rgb*float3(.72,.73,.92)+float3(.002,.004,.009);
                image.a*=(1-risers)*.90*(1-depth)*(.82+.18*ripple)*_DLSurfaceLevel;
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
                if(_Relief.w>0) {
                    // Preserve authored hues. Pick up bevels on the north face, shadow the lower joint.
                    float2 edge=abs(_MainTex_TexelSize.xy);
                    float2 tap=clamp(v.uv,edge,1-edge);
                    float3 top=tex2D(_MainTex,tap+float2(0,edge.y)).rgb;
                    float3 west=tex2D(_MainTex,tap-float2(edge.x,0)).rgb;
                    float contrast=luma-dot(top*.72+west*.28,float3(.2126,.7152,.0722));
                    float facing=saturate(contrast*6);
                    float crack=saturate(-contrast*8);
                    float2 block=floor(v.world*24);
                    float rough=frac(dot(block,float2(.219,.773))+dot(floor(block/7),float2(.31,.53)));
                    float granite=_Relief.w*(1-warm)*smoothstep(.025,.14,luma);
                    c.rgb*=1-granite*crack*.39;
                    c.rgb+=granite*facing*(.044+.121*rough)*lerp(float3(.79,.84,.97),_Relief.rgb,.48);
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
                    float water=.11*pools*smoothstep(.01,.06,luma);
                    float wave=sin(p.y*38+sin(p.x*3.2+_SurfaceClock*.73)*1.9+_SurfaceClock*1.2);
                    float ridge=smoothstep(.30,.94,wave);
                    float stone=smoothstep(.002,.031,luma)*(1-smoothstep(.12,.25,luma))*(1-warm);
                    float2 d=p-_DLWetLamp.xy;
                    d.x+=wave*.052;
                    float trace=saturate(1-abs(d.x)*1.58)*saturate(1-abs(d.y+1.1)*.72);
                    float cool=saturate(dot(n,normalize(float3(.28,.46,.85))));
                    float3 sky=float3(.055,.138,.245)*(.07+water*(.28+1.28*ridge))*cool*cool;
                    float2 d2=p-_DLWetLamp2.xy;
                    d2.x+=wave*.052;
                    float trace2=saturate(1-abs(d2.x)*1.58)*saturate(1-abs(d2.y+1.1)*.72);
                    float3 lamp=(_DLWetTint.rgb*trace*trace*_DLWetLamp.z+_DLWetTint2.rgb*trace2*trace2*_DLWetLamp2.z)*(.22+1.15*ridge);
                    float2 q=p*float2(1.1,2.1);
                    float age=frac(_SurfaceClock*.84+dot(floor(q),float2(.312,.723)));
                    float ring=(1-smoothstep(.012,.067,abs(length(frac(q)-.5)-age*.43)))*(1-age);
                    float shafts=pow(saturate(.5+.5*sin(p.x*3.3-p.y*1.1+sin(p.x*.9))),8);
                    float cavity=saturate((slope.x+slope.y)*8);
                    float chip=smoothstep(.018,.115,-slope.y-.38*slope.x);
                    float tear=frac(dot(floor(p*float2(12,26)),float2(.389,.723)));
                    sky+=float3(.09,.18,.31)*chip*smoothstep(.38,.88,tear);
                    float2 dl=float2(min(abs(p.x+4.86),abs(p.x-5.94)),p.y+19.4);
                    float amber=saturate(1-length(dl*float2(.43,.36)));
                    lamp+=float3(.9,.31,.045)*amber*amber*(.08+.42*chip+.1*ridge);
                    c.rgb*=1-.40*cavity*_DLSurfaceLevel;
                    c.rgb+=floor((sky*.57+lamp*2.5+float3(.1,.2,.35)*(water*ring*_DropDensity+.035*shafts*(1-_DLVideoShaftsOff)))*48+.5)/48*stone*_Wetness*_DLSurfaceLevel;
                }
                c.a*=_Strength*(1-emissive*.88);
            } else if (_LampReflection>.5) {
                if(_DLVideoReflectionsOff>.5) return 0;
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
