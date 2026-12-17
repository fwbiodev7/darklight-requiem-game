Shader "Darklight/TimeBranches"
{
    Properties
    {
        [PerRendererData] _MainTex ("Timeline", 2D) = "white" {}
        _Release ("Release", Range(0,1)) = 0
        _Scatter ("Scatter", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Varyings { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex;
            float _Release, _Scatter;
            Varyings vert(Input i)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(i.vertex);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }
            fixed4 frag(Varyings i):SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                clip(c.a - .005);
                // Stable two-texel clusters break away from the trunk toward the tips.
                float2 cell = frac(i.uv * 2);
                float2 p = floor(cell * 72);
                float seed = frac(52.982 * frac(dot(p, float2(.06711, .00584))));
                float remaining = .53 * seed + .47 * cell.y - _Scatter;
                clip(remaining);
                c.rgb += _Release * float3(.06,.54,.28);
                float gold = smoothstep(.01, .19, _Scatter) * (1 - smoothstep(0, .30, remaining));
                c.rgb = lerp(c.rgb, float3(1,.78,.18), gold);
                return c;
            }
            ENDCG
        }
    }
}
