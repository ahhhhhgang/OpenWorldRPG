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
            v2f outline(appdata v)
            {
                v2f p=vert(v);
                float3 n=mul((float3x3)UNITY_MATRIX_V,p.normal);
                // Keep the ink readable in portrait view without filling in small faces.
                float width=_Surface>3.5?.027:.035*v.joints.x*v.color.a;
                p.pos.xy+=n.xy*float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11)*width;
                return p;
            }
            fixed4 ink(v2f i):SV_Target
            {
                if(_Surface>3.5)revealHero(i);
                return fixed4(.226,.154,.195,1);
            }
            ENDCG
        }
        UsePass "OpenWorld/WorldColor/BASE"
    }
}
