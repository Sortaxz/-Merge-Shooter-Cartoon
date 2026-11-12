Shader "Custom/EnergyProjectile"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HDR] _Color ("Tint Color", Color) = (0.2, 1.0, 0.35, 1.0)
        [HDR] _CoreColor ("Inner Core Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _GlowIntensity ("Glow Intensity", Range(1.0, 4.0)) = 2.0
        _PulseSpeed ("Pulse Speed", Float) = 6.0
        _EnergySpeed ("Energy Wave Speed", Float) = 8.0
        _CoreSharpness ("Core Sharpness", Range(1.0, 10.0)) = 3.5

        // Canvas/UI Maskeleme desteği
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent+50"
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
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _CoreColor;
            float _GlowIntensity;
            float _PulseSpeed;
            float _EnergySpeed;
            float _CoreSharpness;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 texColor = tex2D(_MainTex, IN.texcoord);

                if (texColor.a < 0.01)
                    discard;

                // Nabız gibi atan enerji dalgası (Pulse glow)
                float pulse = 0.85 + 0.15 * sin(_Time.y * _PulseSpeed);
                float wave = 0.5 + 0.5 * sin((IN.texcoord.y * 12.0) - (_Time.y * _EnergySpeed));

                // Merminin iç çekirdeği (Merkezde parlak beyaz/neon çekirdek)
                float coreMask = pow(texColor.r * texColor.g * texColor.b, _CoreSharpness * 0.25);
                coreMask = saturate(coreMask * (1.0 + wave * 0.35));

                // Dış plazma/neon ışıma ve iç çekirdek harmanlama
                half3 outerGlow = texColor.rgb * IN.color.rgb * _GlowIntensity * pulse;
                half3 innerCore = _CoreColor.rgb * coreMask * 1.5;

                half4 finalColor;
                finalColor.rgb = lerp(outerGlow, innerCore, coreMask * 0.7);
                finalColor.a = texColor.a * IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                finalColor.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                return finalColor;
            }
            ENDCG
        }
    }
    FallBack "UI/Default"
}
