Shader "OpenWorld/WorldColor"
{
    Properties
    {
        _Noise ("Detail", 2D) = "gray" {}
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
            sampler2D _Meadow, _Noise;
            float4 _JourneySky;
            fixed4 frag(v2f i) : SV_Target
            {
                half3 n=normalize(i.normal);
                half key=saturate(dot(n,normalize(float3(-0.45,0.8,-0.35))));
                half lit=smoothstep(.35,.41,key);
                half sun=smoothstep(.79,.86,key);
                half3 shade=lerp(half3(.76,.68,.76),half3(.99,.97,.99),lit)+sun*half3(.075,.055,.028);
                half3 color=_Color.rgb*i.tint.rgb*shade;
                float2 p=i.world;
                // Ground cover, cascade and solid scenery use distinct surface IDs.
                if(_Surface>5.5)
                {
                    color=i.tint.rgb*lerp(half3(.52,.66,.46),half3(1.42,1.28,.96),saturate(i.altitude*4));
                }
                else if(_Surface>4.5)
                {
                    half2 streams=tex2D(_Noise,float2((p.x-p.y)*.14,i.altitude*.025+_Time.y*.12)).rg;
                    color=lerp(i.tint.rgb,half3(.95,1,1),streams.x*streams.y);
                    color+=.078*sin(i.altitude*12+_Time.y*23+streams.x*3);
                }
                else if(_Surface>3.5)
                {
                    half shadow=smoothstep(.19,.245,key);
                    half highlight=smoothstep(.82,.86,key);
                    half3 baseColor=i.tint.rgb;
                    color=lerp(baseColor*half3(.72,.66,.70)+half3(.075,.048,.052),
                               baseColor*half3(1,.97,.90),shadow);
                    color+=highlight*half3(.091,.075,.036);
                    revealHero(i);
                }
                else if(_Surface>1.5)
                {
                    half water=_Surface>2.5?i.tint.a:1;
                    half broad=tex2D(_Noise,p*.003).g;
                    half patch=smoothstep(.37,.43,broad);
                    half3 field=i.tint.rgb*lerp(half3(.93,.95,.94),half3(1.015,1,.99),patch);
                    field=lerp(field,half3(.95,.89,.62),.073);
                    color=lerp(field,i.tint.rgb,water);
                    if(water>.01)
                    {
                        float t=_Time.y;
                        float2 q=float2(p.x-p.y,p.x+p.y);
                        half ripples=tex2D(_Noise,q*float2(.016,.117)+t*float2(.012,-.011)).r;
                        half shine=smoothstep(.84,.88,ripples);
                        color+=water*shine*half3(.31,.22,.16);
                    }
                }
                else if(_Surface>.5)
                    color=i.tint.rgb;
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
