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
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float4 joints : TEXCOORD0;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float2 world : TEXCOORD1;
                half4 tint : COLOR;
            };
            fixed4 _Color;
            half _TintVertices;
            half _Surface;
            float4 _BodyPose; // lift, stretch, forward lean, lunge
            float4 _LimbPose; // wing, stride, tail, hit flash
            v2f vert(appdata v)
            {
                v2f o;
                float body=v.joints.x;
                float wing=v.joints.y*_LimbPose.x;
                float stepOffset=v.joints.z*_LimbPose.y;
                float lean=_BodyPose.z*body;
                v.vertex.x+=v.joints.w*_LimbPose.z-sign(v.vertex.x)*wing*_LimbPose.x*.45;
                v.vertex.x*=1-body*_BodyPose.y*.4;
                v.vertex.z+=stepOffset-body*_BodyPose.w-v.vertex.y*lean;
                v.vertex.y+=body*(_BodyPose.x+v.vertex.y*_BodyPose.y)+wing+max(0,stepOffset)*.52;
                v.normal.x-=sign(v.vertex.x)*saturate(v.joints.y*4)*_LimbPose.x*v.normal.y;
                v.normal.y+=lean*v.normal.z;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.tint=half4(lerp(half3(1,1,1),v.color.rgb,_TintVertices),_Surface>2.5?v.color.a:body*_LimbPose.w);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                half3 n=normalize(i.normal);
                half key=saturate(dot(n,normalize(float3(-0.45,0.8,-0.35))));
                half edge=1-saturate(dot(n,normalize(float3(-.485,.728,-.485))));
                half3 shade=half3(.54,.60,.74)+key*half3(.58,.48,.31);
                half3 color=_Color.rgb*i.tint.rgb*shade;
                color+=_TintVertices*(edge*edge*edge*.085+smoothstep(.94,1,key)*.048);
                float2 p=i.world;
                if(_Surface>1.5)
                {
                    float t=_Time.y;
                    float wave=sin(p.x*3+p.y*4+t*1.5+sin(p.x*2-t));
                    float glint=wave+sin(p.y*6-p.x*1.7-t);
                    half water=_Surface>2.5?i.tint.a:1;
                    color+=water*(half3(.04,.09,.09)*wave*.55+half3(.43,.38,.31)*smoothstep(1.82,1.96,glint));
                    color+=water*(1-water)*(.35+.22*wave);
                    color*=1+(1-water)*.028*(sin(p.x+sin(p.y))+sin(p.y*.53+p.x*.27));
                }
                else if(_Surface>.5)
                {
                    float bands=sin(p.x*.83+sin(p.y*1.1))+sin(p.y*.57+p.x*.26)+.45*sin(p.x*2-p.y);
                    color*=.97+.042*bands;
                }
                if(_Surface<2.5) color=lerp(color,half3(1,.86,.68),i.tint.a);
                return fixed4(color,1);
            }
            ENDCG
        }
    }
    FallBack Off
}
