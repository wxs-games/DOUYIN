Shader "Hidden/Douyin/Vehicle Paint Preview"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Shadow ("Armor Shadow", Color) = (1,1,1,1)
        _Armor ("Armor", Color) = (1,1,1,1)
        _Highlight ("Armor Highlight", Color) = (1,1,1,1)
        _Frame ("Frame", Color) = (1,1,1,1)
        _Costume ("Preserve skin and hair", Float) = 0
    }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment PaintedPreview
            #include "UnityCG.cginc"
            #include "VehiclePaintColors.cginc"
            sampler2D _MainTex;
            fixed4 PaintedPreview(v2f_img input) : SV_Target
            {
                fixed4 source = tex2D(_MainTex, input.uv);
                return fixed4(Paint(source.rgb), source.a);
            }
            ENDCG
        }
    }
}
