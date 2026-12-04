Shader "Douyin/Magnetic Hover"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        _FieldColor ("Magnetic field color", Color) = (0.2,0.85,1,1)
        _Thrust ("Thrust", Range(0,1)) = 0
        _Phase ("Pulse phase", Float) = 0
        _EmitterHeight ("Chassis emitter height in sprite UV", Range(0,1)) = 0
        _EmitterThickness ("Chassis emitter thickness", Float) = 1
        _FieldAnchor ("Field center, top and hull span", Vector) = (0,0.57,0.76,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment HoverField
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            half4 _FieldColor;
            half _Thrust;
            float _Phase;
            float _EmitterHeight;
            float _EmitterThickness;
            float4 _FieldAnchor;
            static const float ContactUv = 0.32;

            half3 ChassisGlow(float2 uv, half strength)
            {
                float x = abs(uv.x - 0.5);
                float y = (uv.y - _EmitterHeight) / _EmitterThickness;

                float lip = (1 - smoothstep(0.008, 0.021, abs(y))) * (1 - smoothstep(0.20, 0.29, x));
                float cells = 1 - smoothstep(0.26, 0.44, abs(frac(uv.x * 26 + 0.5) - 0.5));
                float lipSpill = (1 - smoothstep(0.012, 0.049, abs(y))) * (1 - smoothstep(0.25, 0.37, x));
                float source = 1 - smoothstep(0.034, 0.085, length(float2(x, y * 2.5)));

                half tint = 0.43 * lipSpill + 0.56 * lip + 0.29 * source;
                half core = (0.60 * lip + 0.32 * source) * (0.34 + 0.66 * cells);
                return (tint * _FieldColor.rgb + core * lerp(_FieldColor.rgb, 1.0, 0.71)) * strength;
            }

            float PressureWave(float x, float y, float radius, float thickness)
            {
                float2 scale = float2(radius, thickness);
                float2 p = float2(x, y) / scale;
                float distance = abs(length(p) - 1) / max(1, length(p / scale));
                return 1 - smoothstep(0.003, 0.011, distance);
            }

            fixed4 HoverField(v2f input) : SV_Target
            {
                float2 uv = input.texcoord;
                half strength = 0.82 + 0.30 * _Thrust + 0.07 * sin(_Phase);
                if (_EmitterHeight > 0)
                {
                    half coverage = SampleSpriteTexture(uv).a * input.color.a;
                    return fixed4(ChassisGlow(uv, strength) * coverage, 0);
                }
                float x = uv.x * 2 - 1 - _FieldAnchor.x;
                float y = uv.y - ContactUv;
                float gap = max(0.09, _FieldAnchor.y - ContactUv);
                float rise = saturate(y / gap);
                float gripRadius = min(_FieldAnchor.z, 0.77) * (1.01 + 0.025 * _Thrust);
                float gripX = abs(x) / gripRadius;
                float arc = sqrt(saturate(1 - gripX * gripX));
                float shoulder = 1 - smoothstep(0.88, 1.025, gripX);
                // The foremost arc hugs the underside and its center receives the returning flux.
                float gripY = gap * (0.97 - 0.26 * arc);
                float gripDistance = abs(y - gripY);
                float grip = (1 - smoothstep(0.009, 0.020, gripDistance)) * shoulder;
                float gripHalo = (1 - smoothstep(0.012, 0.046, gripDistance)) * shoulder;

                float ripple = 0.014 * sin(_Phase * 0.95);
                float middle = PressureWave(x, y - gap * (0.47 + ripple), 0.86, gap * 0.25);
                float lower = PressureWave(x, y - gap * (0.11 + ripple), 0.965, gap * 0.30);
                float streamWidth = lerp(0.83, 0.12, rise * rise);
                float streamX = abs(x) / streamWidth;
                float strands = 1 - smoothstep(0.075, 0.22, abs(frac(streamX * 3.4 + 0.5) - 0.5));
                float streamEnds = smoothstep(0.02, 0.27, rise) * (1 - smoothstep(0.77, 0.99, rise));
                float circulation = (0.56 + 0.44 * cos(rise * 12 - _Phase * 2.1));
                float flux = strands * streamEnds * (1 - smoothstep(0.81, 1.0, streamX)) * circulation;
                float cushion = (1 - smoothstep(0.04, 0.94, abs(x))) * streamEnds;

                half tint = (0.45 * gripHalo + 0.59 * grip + 0.34 * middle + 0.20 * lower
                    + 0.22 * flux + 0.095 * cushion) * strength;
                half core = (0.58 * grip + 0.12 * middle + 0.10 * flux) * strength;
                half haze = saturate((0.20 * gripHalo + 0.12 * middle + 0.15 * cushion) * strength);
                return fixed4(_FieldColor.rgb * tint + core * lerp(_FieldColor.rgb, 1.0, 0.38), haze);
            }
            ENDCG
        }
    }
}
