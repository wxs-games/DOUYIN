Shader "Douyin/Beast Stride"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [NoScaleOffset] _BeastTex ("Beast Art", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _StridePhase ("Stride Phase", Float) = 0
        _FrontLeg ("Front Foot XY and Hip XY", Vector) = (0.225,0.105,0.320,0.31)
        _RearLeg ("Rear Foot XY and Hip XY", Vector) = (0.170,0.390,0.270,0.59)
        _Winged ("Use Wingbeat", Float) = 0
        _Biped ("Use Upright Stride", Float) = 0
        _PaletteSource ("Source Colors", Vector) = (0,0,0,0)
        _PaletteSourceExtra ("Teal, Plum, Cream", Vector) = (0,0,0,0)
        _PaletteBands ("Shadow, Highlight and Strength", Vector) = (0,0,0,0)
        _PaletteDark ("Dark", Vector) = (0,0,0,1)
        _PaletteMiddle ("Middle", Vector) = (0,0,0,1)
        _PaletteLight ("Light", Vector) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment BeastFragment
            #include "UnitySprites.cginc"
            #include "../DefenseArena/BattlePalette.cginc"

            sampler2D _BeastTex;
            float _StridePhase;
            float4 _FrontLeg;
            float4 _RearLeg;
            float _Winged;
            float _Biped;

            float LegWeight(float2 uv, float4 anchor)
            {
                float2 shaft = anchor.zw - anchor.xy;
                float along = saturate(dot(uv - anchor.xy, shaft) / max(dot(shaft, shaft), 0.0001));
                float distanceToLeg = length(uv - (anchor.xy + along * shaft));
                return (1 - smoothstep(0.044, 0.10, distanceToLeg)) * (1 - smoothstep(0.06, 0.82, along));
            }

            fixed4 BeastFragment(v2f input) : SV_Target
            {
                float swing = sin(_StridePhase);
                float lift = cos(_StridePhase);
                float2 uv = input.texcoord - float2(swing * 0.009, (lift * lift - 0.5) * 0.025);
                float wing = smoothstep(0.11, 0.44, abs(uv.x - 0.5));
                if (_Winged > 0.5)
                {
                    // Wingtip folds and the membrane bends further away from the torso.
                    uv.x += (uv.x - 0.5) * wing * (0.18 + 0.18 * swing);
                    uv.y -= wing * lift * 0.095;
                }
                else
                {
                    // Leave room for the forward foot in the upright pose.
                    uv.y = 0.5 + (uv.y - 0.5) * (1 + _Biped * 0.09);
                    float side = uv.x < 0.5 ? -1 : 1;
                    float2 legUv = float2(min(uv.x, 1 - uv.x), uv.y);
                    float2 poseOffset = float2(0.033, 0.105) * _Biped * step(0.5, uv.x);
                    float front = LegWeight(legUv - poseOffset, _FrontLeg);
                    float rear = LegWeight(legUv, _RearLeg);
                    float stride = side * swing;
                    uv -= float2(side * (front * saturate(side * lift) + rear * saturate(-side * lift)) * 0.022,
                        (front - rear) * stride * 0.037);
                }
                fixed4 color = tex2D(_BeastTex, uv);
                color.rgb = ApplyBattlePalette(color.rgb);
                if (_Winged > 0.5)
                {
                    half veins = saturate((color.g - color.r) * 2.5) * smoothstep(0.39, 0.67, color.g);
                    color.rgb += half3(0.025, 0.18, 0.19) * veins * wing * (0.57 + 0.43 * lift);
                }
                color *= input.color;
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
