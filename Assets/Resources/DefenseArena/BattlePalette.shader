Shader "Douyin/Battle Palette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        _PaletteSource ("Source Colors", Vector) = (0,0,0,0)
        _PaletteSourceExtra ("Teal, Plum, Cream", Vector) = (0,0,0,0)
        _PaletteBands ("Shadow, Highlight and Strength", Vector) = (0,0,0,0)
        _PaletteDark ("Dark", Vector) = (0,0,0,1)
        _PaletteMiddle ("Middle", Vector) = (0,0,0,1)
        _PaletteLight ("Light", Vector) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment PaletteFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            #include "BattlePalette.cginc"

            fixed4 PaletteFragment(v2f input) : SV_Target
            {
                fixed4 color = SampleSpriteTexture(input.texcoord);
                color.rgb = ApplyBattlePalette(color.rgb);
                color *= input.color;
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
