Shader "OpenWorld/WorldColor"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; half3 shade : TEXCOORD0; };
            fixed4 _Color;
            half _TintVertices;
            v2f vert(appdata v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                float3 n=UnityObjectToWorldNormal(v.normal);
                o.shade=0.64h+0.36h*max(0,dot(n,normalize(float3(-0.45,0.8,-0.35))));
                o.shade*=lerp(half3(1,1,1),v.color.rgb,_TintVertices);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target { return fixed4(_Color.rgb*i.shade,1); }
            ENDCG
        }
    }
    FallBack Off
}
