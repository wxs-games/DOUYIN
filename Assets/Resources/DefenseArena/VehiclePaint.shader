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
        _Armor ("Armor", Color) = (1,1,1,1)
        _Frame ("Frame", Color) = (1,1,1,1)
        [NoScaleOffset] _RingGlow ("Ring Glow Mask", 2D) = "black" {}
        _RingColor ("Ring Light", Color) = (0,0,0,0)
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

            fixed4 PaintedSprite(v2f input) : SV_Target
            {
                fixed4 source = SampleSpriteTexture(input.texcoord);
                source.rgb = Paint(source.rgb);
                if (_RingColor.a > 0)
                {
                    fixed2 glow = tex2D(_RingGlow, input.texcoord).rg;
                    half pulse = 0.88 + 0.12 * cos(_Time.y * 3.6);
                    source.rgb = lerp(source.rgb, 1, saturate(glow.r * pulse * _RingColor.rgb));
                    source.rgb = lerp(source.rgb, lerp(_RingColor.rgb, 1, 0.76), glow.g * 0.85);
                }
                source *= input.color;
                source.rgb *= source.a;
                return source;
            }
            ENDCG
        }

    }
}
