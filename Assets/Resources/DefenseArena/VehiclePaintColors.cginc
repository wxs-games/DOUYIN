fixed4 _Shadow;
fixed4 _Armor;
fixed4 _Highlight;
fixed4 _Frame;
float _Costume;

fixed3 ArmorRamp(float light, float middle, float highlight)
{
    fixed3 color = lerp(_Shadow.rgb, _Armor.rgb, smoothstep(middle - 0.025, middle + 0.025, light));
    return lerp(color, _Highlight.rgb, smoothstep(highlight - 0.025, highlight + 0.025, light));
}

fixed3 Paint(fixed3 rgb)
{
    float light = dot(rgb, float3(0.29, 0.58, 0.13));
    if (_Costume > 0)
    {
        float plum = smoothstep(0.013, 0.065, min(rgb.r, rgb.b) - rgb.g) *
            smoothstep(0.008, 0.06, rgb.b - rgb.r);
        fixed3 fabric = ArmorRamp(max(rgb.r, rgb.b), 0.16, 0.68);
        return lerp(rgb, fabric, plum);
    }
    float cream = smoothstep(0.28, 0.52, light) * smoothstep(0.012, 0.10, rgb.r - rgb.b) *
        (1.0 - smoothstep(0.12, 0.26, rgb.r - rgb.g));
    float navy = smoothstep(0.024, 0.10, rgb.b - rgb.r) * (1.0 - smoothstep(0.42, 0.69, light)) *
        (1.0 - smoothstep(0.17, 0.38, rgb.g - rgb.r));
    fixed3 surface = lerp(rgb, _Frame.rgb, navy * smoothstep(0.035, 0.17, light));
    return lerp(surface, ArmorRamp(light, 0.47, 0.81), cream);
}
