Shader "Custom/TowerSelectionEffect"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.22, 0.95, 0.75, 0.9)
        _RimColor ("Rim Color", Color) = (0.7, 0.98, 1.0, 0.95)
        _CoreColor ("Core Color", Color) = (0.08, 0.45, 0.6, 0.35)
        _PulseSpeed ("Pulse Speed", Float) = 1.5
        _PulseIntensity ("Pulse Intensity", Float) = 0.15
        _RotationSpeed ("Rotation Speed", Float) = 0.6
        _RingRadius ("Ring Radius", Float) = 0.42
        _RingThickness ("Ring Thickness", Float) = 0.04
        _Softness ("Softness", Float) = 0.03

        // UGUI / CanvasRenderer Zorunlu Parametreleri
        _Stencil ("Stencil ID", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord  : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _BaseColor;
            fixed4 _RimColor;
            fixed4 _CoreColor;
            float _PulseSpeed;
            float _PulseIntensity;
            float _RingThickness;
            float _Softness;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                float time = _Time.y;
                float pulse = 1.0 + sin(time * _PulseSpeed) * _PulseIntensity;

                // Merkez piksel
                fixed4 centerCol = tex2D(_MainTex, uv);
                float centerAlpha = centerCol.a;

                // Texel size
                float2 texel = _MainTex_TexelSize.xy;
                if (texel.x <= 0.0 || texel.y <= 0.0)
                {
                    texel = float2(1.0 / 130.0, 1.0 / 163.0);
                }

                // Outline örnekleme mesafesi (piksel cinsinden)
                float2 offset = texel * max(1.5, _RingThickness * 130.0) * pulse;

                // 16 yönde komşu örnekleme
                float maxNeighborAlpha = 0.0;
                const float TWO_PI = 6.28318530718;
                for (int i = 0; i < 16; i++)
                {
                    float angle = float(i) * (TWO_PI / 16.0);
                    float2 dir = float2(cos(angle), sin(angle)) * offset;
                    float sa = tex2D(_MainTex, uv + dir).a;
                    maxNeighborAlpha = max(maxNeighborAlpha, sa);
                }

                // SİLÜET OUTLINE HESAPLAMASI:
                // Sadece kule sınırının dış çeperinde parlar
                float border = saturate(maxNeighborAlpha - centerAlpha * 1.5);

                // Kulenin gövdesi (centerAlpha > 0.12): İÇİ KESİNLİKLE BOŞ (alfa = 0).
                // Kule görselini asla örtmez veya kapatmaz!
                float interiorFade = 1.0 - smoothstep(0.10, 0.38, centerAlpha);
                float outlineAlpha = border * interiorFade;

                // Yumuşak kenar
                float softEdge = smoothstep(0.015, max(0.035, _Softness * 2.0), outlineAlpha);

                // Boş alanda veya kulenin gövdesi içinde pikseli KESİNLİKLE ÇİZME (discard)
                if (softEdge <= 0.001)
                {
                    discard;
                }

                fixed4 color;
                color.rgb = lerp(_BaseColor.rgb, _RimColor.rgb, border * 0.4);
                // Opaklık ScriptableObject verisinden gelen BaseColor.a ve IN.color.a ile kontrol edilir:
                color.a = softEdge * _BaseColor.a * IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip (color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
