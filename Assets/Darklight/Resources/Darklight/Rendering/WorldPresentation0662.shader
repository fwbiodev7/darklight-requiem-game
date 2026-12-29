Shader "Darklight/WorldPresentation0662"
{
    Properties
    {
        [PerRendererData] _MainTex ("World target",2D) = "white" {}
        _Brightness ("Brightness",Range(.6,1.4)) = 1
        _Color ("Tint",Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison",Float) = 8
        _Stencil ("Stencil ID",Float) = 0
        _StencilOp ("Stencil Operation",Float) = 0
        _StencilWriteMask ("Stencil Write Mask",Float) = 255
        _StencilReadMask ("Stencil Read Mask",Float) = 255
        _ColorMask ("Color Mask",Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex; fixed4 _Color; float _Brightness;
            Output vert(Input v) { Output o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color*_Color; return o; }
            fixed4 frag(Output i):SV_Target { fixed4 c=tex2D(_MainTex,i.uv)*i.color; c.rgb=saturate(c.rgb*_Brightness); return c; }
            ENDCG
        }
    }
}
