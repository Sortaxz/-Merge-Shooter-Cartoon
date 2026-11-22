#ifndef TOWER_SELECTION_EFFECT_INCLUDED
#define TOWER_SELECTION_EFFECT_INCLUDED

void TowerSelectionRing_float(
    UnityTexture2D MainTex,
    float2 UV,
    float Time,
    float4 BaseColor,
    float4 RimColor,
    float4 CoreColor,
    float PulseSpeed,
    float PulseIntensity,
    float RotationSpeed,
    float RingRadius,
    float RingThickness,
    float Softness,
    out float3 OutColor,
    out float OutAlpha)
{
    // 1. Gözü yormayan yumuşak ve pürüzsüz nabız animasyonu
    float pulse = 1.0 + sin(Time * PulseSpeed) * PulseIntensity;

    // 2. Kule görselinin merkez pikselini örnekle
    float4 centerCol = MainTex.Sample(MainTex.samplerstate, UV);
    float centerAlpha = centerCol.a;

    // 3. Piksel ölçekli çoklu yön örneklemesi (texel size)
    float2 texel = MainTex.texelSize.xy;
    if (texel.x <= 0.0 || texel.y <= 0.0)
    {
        texel = float2(1.0 / 130.0, 1.0 / 163.0);
    }
    float2 offset = texel * max(1.5, RingThickness * 120.0) * pulse;

    // 4. Kule silüetinin kenarını tespit etmek için 16 radyal yönde örnekleme
    float maxNeighborAlpha = 0.0;
    const int SAMPLES = 16;
    const float TWO_PI = 6.28318530718;

    [unroll]
    for (int i = 0; i < SAMPLES; i++)
    {
        float angle = float(i) * (TWO_PI / 16.0);
        float2 dir = float2(cos(angle), sin(angle)) * offset;
        float sampleAlpha = MainTex.Sample(MainTex.samplerstate, UV + dir).a;
        maxNeighborAlpha = max(maxNeighborAlpha, sampleAlpha);
    }

    // 5. Silüet Dış Hat (Outline Border) Hesaplaması:
    // - Kulenin dış kenarı (komşularda kule pikseli var, merkezde yok/az): border = 1.0
    // - Kulenin gövdesi içi: KESİNLİKLE BOŞ (alpha = 0). Kulenin görselini ASLA kapatmaz.
    // - Kulenin dışı (uzak alan): ŞEFFAF (alpha = 0). Asla kare/kutu arka plan oluşturmaz.
    float border = saturate(maxNeighborAlpha - centerAlpha * 1.5);

    // Kule içi maskesi: merkez piksel doluysa iç kısmı tamamen boşalt (hollow interior)
    float interiorFade = 1.0 - smoothstep(0.12, 0.45, centerAlpha);
    float outlineAlpha = border * interiorFade;

    // Kenar yumuşatma (antialiasing)
    float softEdge = smoothstep(0.01, max(0.03, Softness * 2.0), outlineAlpha);

    // Renk ve opaklık ScriptableObject verisinden gelir:
    // BaseColor.rgb = ScriptableObject kule seçim rengi
    // BaseColor.a = ScriptableObject kule seçim opaklığı (outlineOpacity)
    float3 finalColor = lerp(BaseColor.rgb, RimColor.rgb, border * 0.4);
    float finalAlpha = softEdge * BaseColor.a;

    OutColor = finalColor;
    OutAlpha = finalAlpha;
}

#endif
