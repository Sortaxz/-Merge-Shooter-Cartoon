Shader "Custom/BulletStream"
{
    Properties
    {
        _MainTex ("Bullet Texture", 2D) = "white" {}
        [HDR] _Color ("Tint Color", Color) = (0.2, 1.0, 0.35, 1.0)
        _ScrollSpeed ("Scroll Speed", Float) = 3.5
        _Tiling ("Tiling", Float) = 7.0
        _UvOffset ("Manual UV Offset", Float) = 0.0
    }

    SubShader
    {
        Tags 
        { 
            "Queue"="Transparent+100" 
            "RenderType"="Transparent" 
            "IgnoreProjector"="True" 
            "PreviewType"="Plane"
        }

        LOD 100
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

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 texcoord : TEXCOORD0;
                half4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 texcoord : TEXCOORD0;
                half4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Color;
            float _ScrollSpeed;
            float _Tiling;
            float _UvOffset;

            v2f vert (appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;

                // Color doğrudan materyalin _Color parametresinden alınır (LineRenderer vertex tint renkleri kirletmesin)
                o.color.rgb = _Color.rgb;
                float vAlpha = (v.color.a <= 0.01) ? 1.0 : v.color.a;
                o.color.a = _Color.a * vAlpha;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                // LineRenderer geometrisinde:
                // i.texcoord.x: hat boyunca (0: namlu başlangıcı, 1: bitiş/hedef)
                // i.texcoord.y: hat genişliği boyunca (0..1)
                // 2.png damla mermisi dikey eksendedir (X: en, Y: boy ucu yukarı)
                float2 uv;
                uv.x = saturate(i.texcoord.y);
                uv.y = (i.texcoord.x * _Tiling) - (_Time.y * _ScrollSpeed + _UvOffset);

                half4 tex = tex2D(_MainTex, uv);
                
                // Tam şeffaf alanları atlayarak temiz kenarlar oluştur
                if (tex.a <= 0.02) discard;

                half4 col;
                // Canlı çizgi film neon ışıması (Vibrant HDR neon glow)
                col.rgb = tex.rgb * i.color.rgb * 1.35;
                col.a = tex.a * i.color.a;
                return col;
            }
            ENDCG
        }
    }
    FallBack "Sprites/Default"
}
