Shader "WaveMode/Player Vignette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Center ("Center", Vector) = (0.5,0.5,0,0)
        _Aspect ("Aspect", Float) = 1.7778
        _Radius ("Radius", Float) = 0.42
        _Strength ("Strength", Float) = 0.75
        _Softness ("Softness", Float) = 0.18
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _Center;
            float _Aspect, _Radius, _Strength, _Softness;

            struct appdata_t { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 delta = (i.uv - _Center.xy) * float2(_Aspect, 1);
                float edge = smoothstep(_Radius, _Radius + _Softness, length(delta));
                return fixed4(0, 0, 0, edge * _Strength * i.color.a);
            }
            ENDCG
        }
    }
}
