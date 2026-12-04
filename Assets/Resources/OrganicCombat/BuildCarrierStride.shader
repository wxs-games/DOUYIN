Shader "Douyin/Build Carrier Stride"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [NoScaleOffset] _CarrierTex ("Carrier Art", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _StridePhase ("Stride Phase", Float) = 0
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
            #pragma fragment CarrierFragment
            #include "UnitySprites.cginc"
            #include "../DefenseArena/BattlePalette.cginc"

            sampler2D _CarrierTex;
            float _StridePhase;

            // The three masks follow the shafts of the legs in the source sprite.
            // Each fades toward the hip so the moving feet remain attached to the armor.
            float FootWeight(float2 uv, float2 foot, float2 hip)
            {
                float2 leg = hip - foot;
                float along = saturate(dot(uv - foot, leg) / dot(leg, leg));
                float distanceToLeg = length(uv - (foot + along * leg));
                return (1 - smoothstep(0.047, 0.097, distanceToLeg)) * (1 - smoothstep(0.07, 0.83, along));
            }

            float2 StepOffset(float weight, float swing, float lift, float side)
            {
                float raised = saturate(lift);
                return weight * float2(side * (raised * 0.019 + swing * 0.009), swing * 0.043 + raised * 0.018);
            }

            fixed4 CarrierFragment(v2f input) : SV_Target
            {
                float2 uv = input.texcoord;
                float swing = sin(_StridePhase);
                float lift = cos(_StridePhase);
                // The back and its cargo share the same weight shift.
                uv -= float2(swing * 0.009, (1 - swing * swing * 2) * 0.008);
                float side = uv.x < 0.5 ? -1 : 1;
                float2 legUv = float2(min(uv.x, 1 - uv.x), uv.y);
                float front = FootWeight(legUv, float2(0.294, 0.101), float2(0.369, 0.325));
                float middle = FootWeight(legUv, float2(0.181, 0.249), float2(0.263, 0.405));
                float rear = FootWeight(legUv, float2(0.132, 0.423), float2(0.263, 0.535));
                // The outer pair on one side plant with the middle leg on the other side.
                uv -= StepOffset(front + rear, -side * swing, -side * lift, side);
                uv -= StepOffset(middle, side * swing, side * lift, side);

                fixed4 color = tex2D(_CarrierTex, uv);
                float cargo = (1 - smoothstep(0.11, 0.17, abs(uv.x - 0.5))) *
                    smoothstep(0.47, 0.53, uv.y) * (1 - smoothstep(0.85, 0.89, uv.y));
                float gold = saturate((color.r - color.b) * 2) * saturate((color.g - color.b) * 2);
                color.rgb = ApplyBattlePalette(color.rgb);
                color.rgb += float3(0.14, 0.065, 0.008) * gold * cargo * (0.5 + 0.5 * swing);
                color *= input.color;
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
