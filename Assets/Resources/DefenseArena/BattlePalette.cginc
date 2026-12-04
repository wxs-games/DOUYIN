#ifndef DOUYIN_BATTLE_PALETTE_INCLUDED
#define DOUYIN_BATTLE_PALETTE_INCLUDED

float4 _PaletteSource;
float4 _PaletteSourceExtra;
float4 _PaletteBands;
float4 _PaletteDark;
float4 _PaletteMiddle;
float4 _PaletteLight;

float3 ApplyBattlePalette(float3 color)
{
    if (_PaletteBands.z <= 0)
        return color;

    float3 source = color;
#ifndef UNITY_COLORSPACE_GAMMA
    source = LinearToGammaSpace(source);
#endif

    float blue = smoothstep(0.08, 0.20, source.b - source.r) *
        smoothstep(0.025, 0.12, source.b - source.g);
    float red = smoothstep(0.065, 0.23, source.r - max(source.g, source.b)) *
        smoothstep(0.02, 0.12, source.g - source.b);
    float green = smoothstep(0.025, 0.16, source.g - max(source.r, source.b));
    float violet = smoothstep(0.045, 0.17, min(source.r, source.b) - source.g) *
        smoothstep(0.025, 0.13, source.b - source.r);
    float teal = smoothstep(0.045, 0.19, min(source.g, source.b) - source.r) *
        smoothstep(-0.13, 0.02, source.g - source.b);
    float plum = smoothstep(0.025, 0.14, min(source.r, source.b) - source.g);
    float cream = smoothstep(0.06, 0.17, source.r - source.b) * smoothstep(0.38, 0.68, source.g) *
        (1 - smoothstep(0.16, 0.28, source.r - source.g));
    float mask = max(dot(float4(blue, red, green, violet), _PaletteSource),
        dot(float3(teal, plum, cream), _PaletteSourceExtra.xyz));

    float value = max(source.r, max(source.g, source.b));
    float middle = smoothstep(_PaletteBands.x - 0.025, _PaletteBands.x + 0.025, value);
    float light = smoothstep(_PaletteBands.y - 0.025, _PaletteBands.y + 0.025, value);
    float3 mapped = lerp(_PaletteDark.rgb, _PaletteMiddle.rgb, middle);
    mapped = lerp(mapped, _PaletteLight.rgb, light);
    return lerp(color, mapped, saturate(mask * _PaletteBands.z));
}
#endif
