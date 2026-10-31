Shader "UI/WavePixelDissolve"
{
    Properties
    {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _Reveal ("Reveal", Range(0,1)) = 0
        _Grid ("Pixel Grid", Vector) = (200,60,0,0)
        _Seed ("Random Seed", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            float _Reveal;
            float4 _Grid;
            float _Seed;
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 cell = floor(i.uv * _Grid.xy);
                float random = frac(sin(dot(cell + _Seed, float2(12.9898,78.233))) * 43758.5453);
                fixed4 color = tex2D(_MainTex, i.uv) * i.color;
                color.a *= step(random + 0.00001, _Reveal);
                return color;
            }
            ENDCG
        }
    }
}
