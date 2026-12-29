Shader "OpenWorld/WorldColor"
{
    Properties
    {
        _Meadow ("Terrain strokes", 2D) = "gray" {}
        _Color ("Color", Color) = (1,1,1,1)
        [HideInInspector] _Surface ("Surface", Float) = 0
        [HideInInspector] _TintVertices ("Use vertex color", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "BASE"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "WorldPose.cginc"
            sampler2D _Meadow;
            float4 _JourneySky;
            fixed4 frag(v2f i) : SV_Target
            {
                half3 n=normalize(i.normal);
                half key=saturate(dot(n,normalize(float3(-0.45,0.8,-0.35))));
                half lit=smoothstep(.35,.41,key);
                half sun=smoothstep(.79,.86,key);
                half3 shade=lerp(half3(.52,.59,.74),half3(.92,.94,.97),lit)+sun*half3(.16,.12,.035);
                half3 color=_Color.rgb*i.tint.rgb*shade;
                float2 p=i.world;
                if(_Surface>1.5)
                {
                    half water=_Surface>2.5?i.tint.a:1;
                    half brush=tex2D(_Meadow,p*.085).g;
                    half moss=smoothstep(.48,.52,brush);
                    color*=.93+.085*moss+.058*smoothstep(.59,.61,brush);
                    if(water>.01)
                    {
                        float t=_Time.y;
                        float2 q=float2(p.x-p.y,p.x+p.y);
                        float wave=sin(q.y*8+sin(q.x*1.9+t)+t*.95)+sin(q.x*2.1-q.y*1.7-t*.7)
                            +.5*sin(q.y*3.76+q.x*2.7+t);
                        half3 glint=half3(.51,.65,.53)*smoothstep(2.16,2.28,wave);
                        color+=water*(glint+half3(.02,.07,.06)*step(1.31,wave));
                        color+=water*(1-water)*(.42+.18*wave);
                    }
                }
                else if(_Surface>.5)
                    color*=.94+.085*step(.51,tex2D(_Meadow,p*.14).g);
                if(_Surface<2.5) color=lerp(color,half3(1,.86,.68),i.tint.a);
                color*=lerp(half3(1,1,1),half3(.42,.52,.78),_JourneySky.x)*(1-_JourneySky.z);
                color=lerp(color,half3(.78,.84,.89),_JourneySky.y*.36);
                return fixed4(color,1);
            }
            ENDCG
        }
    }
    FallBack Off
}
