Shader "OpenWorld/WorldColor"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        [HideInInspector] _Surface ("Surface", Float) = 0
        [HideInInspector] _TintVertices ("Use vertex color", Float) = 0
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
            struct v2f { float4 pos : SV_POSITION; half3 shade : TEXCOORD0; float2 world : TEXCOORD1; };
            fixed4 _Color;
            half _TintVertices;
            half _Surface;
            v2f vert(appdata v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xz;
                float3 n=UnityObjectToWorldNormal(v.normal);
                half key=saturate(dot(n,normalize(float3(-0.45,0.8,-0.35))));
                half edge=1-saturate(dot(n,normalize(float3(-.485,.728,-.485))));
                o.shade=half3(.53,.59,.74)+key*half3(.62,.50,.32)+edge*edge*edge*.13;
                o.shade*=lerp(half3(1,1,1),v.color.rgb,_TintVertices);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                half3 color=_Color.rgb*i.shade;
                float2 p=i.world;
                if(_Surface>1.5)
                {
                    float t=_Time.y;
                    float wave=sin(p.x*3+p.y*4+t*1.5+sin(p.x*2-t));
                    float glint=wave+sin(p.y*6-p.x*1.7-t);
                    color+=half3(.04,.09,.09)*wave*.55+half3(.43,.38,.31)*smoothstep(1.82,1.96,glint);
                }
                else if(_Surface>.5)
                {
                    float bands=sin(p.x*.83+sin(p.y*1.1))+sin(p.y*.57+p.x*.26)+.45*sin(p.x*2-p.y);
                    color*=.98+.021*floor(bands*2);
                }
                return fixed4(color,1);
            }
            ENDCG
        }
    }
    FallBack Off
}
