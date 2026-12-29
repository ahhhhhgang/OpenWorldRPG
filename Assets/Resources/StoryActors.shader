Shader "OpenWorld/StoryActors"
{
    Properties
    {
        _Color ("Color",Color) = (1,1,1,1)
        _TintVertices ("Palette",Float) = 1
        _Surface ("Surface",Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma vertex outline
            #pragma fragment ink
            #include "UnityCG.cginc"
            #include "../Shaders/WorldPose.cginc"
            float4 outline(appdata v):SV_POSITION
            {
                v2f p=vert(v);
                float3 n=mul((float3x3)UNITY_MATRIX_V,p.normal);
                p.pos.xy+=n.xy*float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11)*.014*v.joints.x;
                return p.pos;
            }
            fixed4 ink():SV_Target { return fixed4(.135,.113,.215,1); }
            ENDCG
        }
        UsePass "OpenWorld/WorldColor/BASE"
    }
}
