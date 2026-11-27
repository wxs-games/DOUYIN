fixed4 _Armor;
fixed4 _Frame;

fixed3 Paint(fixed3 rgb)
{
    float light = dot(rgb, float3(0.29, 0.58, 0.13));
    float cream = smoothstep(0.28, 0.52, light) * smoothstep(0.012, 0.10, rgb.r - rgb.b) *
        (1.0 - smoothstep(0.12, 0.26, rgb.r - rgb.g));
    float navy = smoothstep(0.024, 0.10, rgb.b - rgb.r) * (1.0 - smoothstep(0.42, 0.69, light)) *
        (1.0 - smoothstep(0.17, 0.38, rgb.g - rgb.r));
    fixed3 surface = lerp(rgb, _Frame.rgb * (0.55 + light * 1.6), navy);
    return lerp(surface, _Armor.rgb * (0.32 + light * 0.86), cream);
}
