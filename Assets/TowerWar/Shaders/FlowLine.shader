// Hat boyunca (uv.x 0 -> 1) ok desenini tekrarlar ve akis yonunde kaydirir.
// LightMode etiketsiz tek pass: URP 2D Renderer ve Universal Renderer'da calisir.
Shader "TowerWar/FlowLine"
{
    Properties
    {
        _MainTex ("Desen", 2D) = "white" {}
        _Repeat ("Tekrar", Float) = 4
        _Speed ("Akis hizi (desen/sn)", Float) = 1.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Repeat;
            float _Speed;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = float2(v.uv.x * _Repeat - frac(_Time.y * _Speed), v.uv.y);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv) * i.color;
            }
            ENDCG
        }
    }
}
