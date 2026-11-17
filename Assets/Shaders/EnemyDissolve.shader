Shader "Custom/EnemyDissolve"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        [Header(Dissolve Settings)]
        _DissolveAmount ("Dissolve Progress", Range(0.0, 1.0)) = 0.0
        _NoiseScale ("Noise Density / Scale", Float) = 25.0
        
        [Header(Burn Glow Edge)]
        [HDR] _EdgeColor ("Burn Edge Color", Color) = (2.5, 0.7, 0.1, 1.0)
        _EdgeWidth ("Burn Edge Width", Range(0.01, 0.25)) = 0.08
        _EdgeGlow ("Edge Glow Multiplier", Range(1.0, 5.0)) = 2.5

        // Canvas / UI Masking Support
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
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
            Name "DissolvePass"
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
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            float _DissolveAmount;
            float _NoiseScale;
            float4 _EdgeColor;
            float _EdgeWidth;
            float _EdgeGlow;

            // Procedural Gradient / Value Noise (Harici texture gerektirmez!)
            float hash21(float2 p)
            {
                p = frac(p * float2(234.34, 435.345));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float smoothNoise(float2 uv)
            {
                float2 id = floor(uv);
                float2 lv = frac(uv);
                lv = lv * lv * (3.0 - 2.0 * lv); // Hermite interpolation

                float bl = hash21(id);
                float br = hash21(id + float2(1, 0));
                float tl = hash21(id + float2(0, 1));
                float tr = hash21(id + float2(1, 1));

                float b = lerp(bl, br, lv.x);
                float t = lerp(tl, tr, lv.x);
                return lerp(b, t, lv.y);
            }

            float fbmNoise(float2 uv)
            {
                float val = 0.0;
                float amp = 0.55;
                for (int i = 0; i < 3; i++)
                {
                    val += amp * smoothNoise(uv);
                    uv *= 2.02;
                    amp *= 0.48;
                }
                return val;
            }

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip (color.a - 0.001);
                #endif

                // Eğer dissolve başlamadıysa standart render
                if (_DissolveAmount <= 0.0001)
                {
                    return color;
                }

                // Noise değeri hesaplama (0..1)
                float noiseVal = fbmNoise(IN.texcoord * _NoiseScale);

                // Eşik değeri kontrolü
                float clipVal = noiseVal - _DissolveAmount;
                clip(clipVal); // Değer negatifse pikseli doğrudan yok et (dissolve)

                // Kenar Kor Parlaması (Glowing Burn Edge)
                float edgeFactor = 1.0 - saturate(clipVal / max(0.001, _EdgeWidth));
                if (edgeFactor > 0.0)
                {
                    float3 glow = _EdgeColor.rgb * (_EdgeGlow * edgeFactor * edgeFactor);
                    color.rgb = lerp(color.rgb, glow, edgeFactor);
                }

                return color;
            }
            ENDCG
        }
    }
}
