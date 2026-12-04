Shader "Douyin/Vehicle Paint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        _Shadow ("Armor Shadow", Color) = (1,1,1,1)
        _Armor ("Armor", Color) = (1,1,1,1)
        _Highlight ("Armor Highlight", Color) = (1,1,1,1)
        _Frame ("Frame", Color) = (1,1,1,1)
        _Costume ("Preserve skin and hair", Float) = 0
        [NoScaleOffset] _RingGlow ("Ring Glow Mask", 2D) = "black" {}
        _RingColor ("Ring Light", Color) = (0,0,0,0)
        [PerRendererData] _MortarWork ("Mortar charge, heat and time", Vector) = (0,0,0,0)
        [PerRendererData] _CannonBarrelPose ("Cannon barrel pose", Vector) = (0,1,1,0.71)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment PaintedSprite
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            #include "VehiclePaintColors.cginc"
            sampler2D _RingGlow;
            fixed4 _RingColor;
            half4 _MortarWork;
            float4 _CannonBarrelPose;

            fixed4 SampleRotatedBarrel(float2 uv, fixed4 hull)
            {
                float2 pivot = float2(0.5, _CannonBarrelPose.w);
                float aspect = _CannonBarrelPose.z;
                float2 offset = (uv - pivot) * float2(aspect, 1);
                float sine = _CannonBarrelPose.x;
                float cosine = _CannonBarrelPose.y;
                float2 barrelUV = pivot + float2(cosine * offset.x - sine * offset.y,
                    sine * offset.x + cosine * offset.y) / float2(aspect, 1);
                fixed4 barrel = SampleSpriteTexture(saturate(barrelUV));
                barrel.a *= step(pivot.y, barrelUV.y) * step(barrelUV.y, 1) *
                    step(0, barrelUV.x) * step(barrelUV.x, 1);
                hull.a *= 1 - step(pivot.y, uv.y);
                half alpha = barrel.a + hull.a * (1 - barrel.a);
                half3 rgb = barrel.rgb * barrel.a + hull.rgb * hull.a * (1 - barrel.a);
                return fixed4(rgb / max(alpha, 0.001), alpha);
            }

            half3 LightMortarBarrel(half3 paint, float2 uv)
            {
                half x = abs(uv.x - 0.495);
                half y = uv.y;
                half body = (1 - smoothstep(0.073, 0.103, x)) * smoothstep(0.700, 0.723, y);
                half chamber = 1 - smoothstep(0.003, 0.008, abs(y - 0.735));
                half cuffs = 1 - smoothstep(0.006, 0.012, abs(y - 0.752 - 0.065 * floor((y - 0.752) / 0.065 + 0.5)));
                cuffs *= step(0.752, y) * (1 - step(0.91, y));
                half rim = 1 - smoothstep(0.004, 0.022, abs(y - 0.961 + 0.70 * x * x));
                half front = lerp(0.720, 0.972, _MortarWork.x);
                half filled = 1 - smoothstep(front, front + 0.020, y);
                half wave = 1 - smoothstep(0.007, 0.043, abs(y - front));
                half ready = smoothstep(0.94, 1.0, _MortarWork.x);
                half pulse = 0.91 + 0.09 * sin(_MortarWork.z * 16);
                half charge = body * saturate((chamber + cuffs) * filled + wave * 0.69 + rim * ready * pulse);
                charge *= smoothstep(0.0, 0.16, _MortarWork.x);
                paint = lerp(paint, half3(0.04, 0.68, 0.94), charge * 0.92);
                paint = lerp(paint, half3(0.83, 0.99, 1.0), body * rim * ready * 0.48);

                half heat = _MortarWork.y * body;
                half shoulder = smoothstep(0.78, 0.95, y);
                paint = lerp(paint, half3(1.0, 0.24, 0.07), heat * shoulder * 0.84);
                return lerp(paint, half3(1.0, 0.86, 0.43), heat * rim * 0.92);
            }

            fixed4 PaintedSprite(v2f input) : SV_Target
            {
                fixed4 source = SampleSpriteTexture(input.texcoord);
                if (abs(_CannonBarrelPose.x) > 0.0001)
                    source = SampleRotatedBarrel(input.texcoord, source);
                source.rgb = Paint(source.rgb);
                if (_RingColor.a > 0)
                {
                    fixed2 glow = tex2D(_RingGlow, input.texcoord).rg;
                    half pulse = 0.88 + 0.12 * cos(_Time.y * 3.6);
                    source.rgb = lerp(source.rgb, 1, saturate(glow.r * pulse * _RingColor.rgb));
                    source.rgb = lerp(source.rgb, lerp(_RingColor.rgb, 1, 0.76), glow.g * 0.85);
                }
                if (_MortarWork.x > 0 || _MortarWork.y > 0)
                    source.rgb = LightMortarBarrel(source.rgb, input.texcoord);
                source *= input.color;
                source.rgb *= source.a;
                return source;
            }
            ENDCG
        }

    }
}
