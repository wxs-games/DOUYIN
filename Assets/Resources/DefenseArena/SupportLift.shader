Shader "Douyin/Support Lift"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [NoScaleOffset] _LiftTex ("Platform Texture", 2D) = "white" {}
        _Lift ("Lift", Range(0, 1)) = 0
        _LockFlash ("Lock Flash", Range(0, 1)) = 0
        _GroundSocket ("Ground Socket", Float) = 0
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
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment LiftSprite
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            half _Lift;
            half _LockFlash;
            half _GroundSocket;
            sampler2D _LiftTex;

            fixed4 GroundSocket(float2 uv)
            {
                float2 edge = abs(uv * 2 - 1);
                float boundary = max(max(edge.x, edge.y), (edge.x + edge.y) * 0.68);
                float alpha = 1 - smoothstep(0.97, 1.0, boundary);
                half3 color = half3(0.18, 0.28, 0.42);
                color = lerp(color, half3(0.12, 0.20, 0.32), smoothstep(0.74, 0.80, boundary));
                half rim = smoothstep(0.80, 0.85, boundary) * (1 - smoothstep(0.91, 0.95, boundary));
                color = lerp(color, half3(0.36, 0.47, 0.58), rim * (0.7 + 0.3 * uv.y));
                half seam = 1 - smoothstep(0.013, 0.032, edge.x);
                color *= 1 - seam * 0.28 * (1 - smoothstep(0.64, 0.74, boundary));
                half latch = 1 - smoothstep(0.04, 0.07, length((edge - float2(0.70, 0.25)) * float2(1, 0.45)));
                color = lerp(color, half3(0.54, 0.40, 0.25), latch * 0.72);
                return fixed4(color * alpha, alpha);
            }

            fixed4 LiftSprite(v2f input) : SV_Target
            {
                if (_GroundSocket > 0.5)
                    return GroundSocket(input.texcoord) * (1 - smoothstep(0.06, 0.42, _Lift));

                fixed4 source = tex2D(_LiftTex, input.texcoord) * input.color;
                source.a *= smoothstep(0.025, 0.24, _Lift);
                half lamp = saturate((source.r - source.g) * 5) * saturate((source.g - source.b + 0.1) * 4);
                source.rgb = lerp(source.rgb, half3(1, 0.84, 0.43), lamp * (0.18 * _Lift + 0.72 * _LockFlash));
                source.rgb *= source.a;
                return source;
            }
            ENDCG
        }
    }
}
