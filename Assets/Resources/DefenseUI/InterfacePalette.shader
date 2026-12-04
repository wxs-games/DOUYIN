Shader "Hidden/Douyin/Interface Palette"
{
    Properties
    {
        _MainTex ("Source art", 2D) = "white" {}
        _SourceRect ("UV scale and offset", Vector) = (1,1,0,0)
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment PaletteFragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _SourceRect;
            float4 _Swatches[15];

            fixed4 PaletteFragment(v2f_img input) : SV_Target
            {
                float4 pixel = tex2D(_MainTex, input.uv * _SourceRect.xy + _SourceRect.zw);
                float3 srgb = pixel.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                srgb = LinearToGammaSpace(srgb);
                #endif
                float value = max(srgb.r, max(srgb.g, srgb.b));
                float luminance = dot(srgb, float3(0.23, 0.64, 0.13));
                float warm = smoothstep(0.045, 0.10, srgb.r - srgb.b);
                float saturated = smoothstep(0.27, 0.55, (srgb.r - srgb.b) / max(value, 0.01));
                float blue = smoothstep(0.10, 0.22, srgb.b - srgb.r);
                float green = smoothstep(0.10, 0.22, min(srgb.g, srgb.b) - srgb.r) *
                    smoothstep(-0.08, 0.12, srgb.g - srgb.b);

                // Treat sky and cool metal as separate ramps so the signal tower stays readable.
                float3 metal = lerp(_Swatches[0].rgb, _Swatches[1].rgb, smoothstep(0.20, 0.25, value));
                metal = lerp(metal, _Swatches[2].rgb, smoothstep(0.42, 0.51, value));
                metal = lerp(metal, _Swatches[3].rgb, smoothstep(0.64, 0.73, value));
                metal = lerp(metal, _Swatches[11].rgb, smoothstep(0.89, 0.97, value));
                float3 sky = lerp(_Swatches[0].rgb, _Swatches[4].rgb, smoothstep(0.34, 0.53, value));
                sky = lerp(sky, _Swatches[2].rgb, smoothstep(0.61, 0.76, value) * smoothstep(0.19, 0.34, luminance));
                sky = lerp(sky, _Swatches[5].rgb, smoothstep(0.53, 0.70, luminance));

                float3 casing = lerp(_Swatches[0].rgb, _Swatches[7].rgb, smoothstep(0.23, 0.33, luminance));
                casing = lerp(casing, _Swatches[10].rgb, smoothstep(0.48, 0.60, luminance));
                casing = lerp(casing, _Swatches[11].rgb, smoothstep(0.82, 0.94, luminance));
                float3 accent = lerp(_Swatches[6].rgb, _Swatches[7].rgb, smoothstep(0.42, 0.51, value));
                accent = lerp(accent, _Swatches[8].rgb, smoothstep(0.69, 0.81, value));
                accent = lerp(accent, _Swatches[9].rgb, smoothstep(0.51, 0.66, luminance));
                accent = lerp(accent, _Swatches[12].rgb, smoothstep(0.74, 0.83, luminance));

                float3 result = lerp(lerp(metal, sky, blue), lerp(casing, accent, saturated), warm);
                float3 signal = lerp(_Swatches[0].rgb, _Swatches[13].rgb, smoothstep(0.22, 0.36, luminance));
                signal = lerp(signal, _Swatches[14].rgb, smoothstep(0.50, 0.73, luminance));
                result = lerp(result, signal, green);
                return fixed4(result, pixel.a);
            }
            ENDCG
        }
    }
}
