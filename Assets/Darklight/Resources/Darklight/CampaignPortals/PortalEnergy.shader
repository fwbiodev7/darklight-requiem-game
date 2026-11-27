Shader "Darklight/Campaign/PortalEnergy"
{
    Properties
    {
        [PerRendererData] _MainTex ("Architecture", 2D) = "white" {}
        _FrameUV ("Frame rectangle", Vector) = (0,0,1,1)
        _DoorUV ("Doorway rectangle", Vector) = (.3,.18,.4,.5)
        _Energy ("Energy", Color) = (1,.15,.22,1)
        _Highlight ("Highlight", Color) = (1,.8,.5,1)
        _Glyphs ("Runes, arms, seed, ground", Vector) = (7,2,1,.06)
        _Layer ("Effect component", Float) = 1
        _Phase ("Clock, reveal, entry, detail", Vector) = (0,1,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _FrameUV, _DoorUV, _Glyphs, _Phase;
        float4 _Energy, _Highlight; float _Layer;
        struct Attributes { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
        Varyings vert(Attributes v)
        {
            Varyings o;
            o.position = UnityObjectToClipPos(v.vertex);
            o.uv = v.uv;
            return o;
        }
        float hash(float2 p)
        {
            return frac(sin(dot(p, float2(41.33, 95.17))) * 1834.37);
        }
        void paint(inout float4 surface, float3 color, float alpha)
        {
            alpha = saturate(alpha);
            surface = float4(color * alpha + surface.rgb * (1-alpha), alpha + surface.a * (1-alpha));
        }
        float sparks(float2 uv, float clock)
        {
            float2 grid = uv * float2(16, 13);
            grid.y -= clock * .46;
            float2 cell = floor(grid);
            float seed = hash(cell + _Glyphs.z);
            float2 offset = float2(.2 + .6 * seed, .25 + .5 * hash(cell.yx + 18));
            float2 fleck = abs(frac(grid) - offset);
            float glint = 1 - smoothstep(.045,.14,max(fleck.x, fleck.y * .75));
            return glint * smoothstep(.57,.93,seed);
        }
        float4 frag(Varyings i) : SV_Target
        {
            float2 f = (i.uv - _FrameUV.xy) / _FrameUV.zw;
            float2 d = (i.uv - _DoorUV.xy) / _DoorUV.zw;
            float clock = _Phase.x, reveal = _Phase.y, entry = _Phase.z, detail = _Phase.w;
            float4 source = tex2D(_MainTex, i.uv);
            float3 pigment = source.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
            pigment = LinearToGammaSpace(pigment);
            #endif
            float brightest = max(pigment.r, max(pigment.g, pigment.b));
            float4 outColor = 0;

            // Contact shadow extends beyond the masonry onto the street.
            float2 ground = float2((f.x-.5)/.48,(f.y-_Glyphs.w-.025)/.073);
            float groundRadius = length(ground);
            if (_Layer < .5) paint(outColor, float3(.021,.012,.034), (1-smoothstep(.49,1.0,groundRadius))*.51*(1-source.a));

            // The color key is sampled only within the measured doorway, to retain stained glass and keystones.
            if (_Layer > .5 && _Layer < 1.5 && all(d >= 0) && all(d <= 1))
            {
                float aperture = (1-smoothstep(.092,.145,brightest))*source.a;
                float2 pixel = floor(d * float2(64,94)) / float2(64,94);
                float2 p = (pixel - float2(.5,.45))*2;
                p.y *= 1.16;
                p *= 1 + entry * .4;
                float radius = max(length(p), .001);
                float angle = atan2(p.y,p.x+.00001);
                float phase = angle*_Glyphs.y + radius*8.3 - clock*(1+entry*.55) - entry*2;
                float crest = .5+.5*cos(phase + .32*sin(radius*15-clock*.65));
                float filament = pow(crest,10) * (1-smoothstep(.36,1.12,radius));
                float fine = pow(.5+.5*cos(phase*2.0-.55),18) * .25;
                float core = 1-smoothstep(.04,.25,radius);
                float aura = (1-smoothstep(.17,1.29,radius))*(.17+.24*crest);
                float dust = sparks(pixel,clock) * detail;
                float strength = saturate(.10+aura+filament*.63+core*.70+dust*.65);
                float heat = saturate(filament*.79 + core*.77 + fine + dust*.65);
                float3 color = lerp(_Energy.rgb*.68,_Highlight.rgb,heat);
                paint(outColor, color, aperture*strength*smoothstep(.14,.91,reveal));
            }

            // Etched angular marks around the threshold, energy spilling onto the stair treads.
            float2 ring = float2((f.x-.5)/.31,(f.y-_Glyphs.w-.033)/.040);
            float radius = length(ring);
            if (_Layer > 1.5 && _Layer < 2.5 && radius < 1.2)
            {
                float sector = atan2(ring.y,ring.x+.00001)*.15915494*_Glyphs.x + .5;
                float stroke = abs(frac(sector)-.5);
                float chevrons = abs(abs(radius-.89)*1.45 - stroke);
                float rune = (1-smoothstep(.022,.060,chevrons))*(1-smoothstep(.09,.14,abs(radius-.89)));
                float ringLine = 1-smoothstep(.012,.041,abs(radius-.70));
                float spill = (1-smoothstep(.06,1.10,radius))*.20;
                paint(outColor,lerp(_Energy.rgb,_Highlight.rgb,rune*.60),
                    (spill + detail*(rune*.63+ringLine*.34))*(.75+entry*.25));
            }
            float saturation = brightest-min(pigment.r,min(pigment.g,pigment.b));
            float trim = smoothstep(.70,.98,brightest)*smoothstep(.19,.50,saturation);
            if (_Layer > 1.5 && _Layer < 2.5) paint(outColor,lerp(source.rgb,_Highlight.rgb,.20),trim*detail*.41*source.a);
            float drift = sparks(f,clock*.68)*detail*(1-smoothstep(.21,.49,abs(f.x-.5)))
                * smoothstep(.09,.28,f.y)*(1-smoothstep(.72,.96,f.y));
            if (_Layer > 2.5) paint(outColor,_Highlight.rgb,drift*.71);
            return outColor * reveal;
        }
        ENDCG
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            ENDCG
        }
    }
}
