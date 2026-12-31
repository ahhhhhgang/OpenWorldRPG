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
            float3 _RangerFocus;
            fixed4 frag(v2f i) : SV_Target
            {
                half3 n=normalize(i.normal);
                half key=saturate(dot(n,normalize(float3(-0.45,0.8,-0.35))));
                half lit=smoothstep(.35,.41,key);
                half sun=smoothstep(.79,.86,key);
                half3 shade=lerp(half3(.52,.59,.74),half3(.92,.94,.97),lit)+sun*half3(.16,.12,.035);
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
                    half3 detail=tex2D(_Noise,p*.093+i.altitude*.037).rgb;
                    half coarse=tex2D(_Noise,p*.027).g;
                    half grain=detail.g*.28+detail.b*.18+coarse*.54;
                    half leaf=step(i.tint.r*1.09,i.tint.g);
                    color=i.tint.rgb*(half3(.39,.47,.55)+half3(.72,.62,.52)*key)*(.67+.64*grain);
                    color+=leaf*half3(.16,.18,.048)*smoothstep(.54,.82,grain)*key;
                    color*=.68+.32*smoothstep(.02,.64,i.altitude);
                    float2 delta=p-_RangerFocus.xz;
                    float front=-dot(delta,float2(.707,.707));
                    if(front>.18 && front<3.8 && abs(delta.x-delta.y)<1.48 && abs(i.altitude-front-1.05)<1.44)
                        clip(frac(dot(floor(i.pos.xy),float2(.5,.25)))-.42);
                }
                else if(_Surface>1.5)
                {
                    half water=_Surface>2.5?i.tint.a:1;
                    half brush=tex2D(_Meadow,p*.085).g;
                    half fine=tex2D(_Meadow,p*.54).g;
                    half3 field=tex2D(_Noise,p*.007).rgb;
                    half rough=tex2D(_Noise,p*.19).r;
                    half patch=smoothstep(.14,.89,.45*field.g+.24*fine+.31*brush);
                    color*=.75+.30*field.r+.14*rough;
                    color*=lerp(half3(.56,.71,.72),half3(1.05,1.01,.94),patch)*(.82+.29*fine);
                    if(water<.01)color=lerp(color,half3(.25,.46,.28),.15);
                    else color=lerp(color,i.tint.rgb*.94,water);
                    if(water>.01)
                    {
                        float t=_Time.y;
                        float2 q=float2(p.x-p.y,p.x+p.y);
                        half2 ripples=tex2D(_Noise,q*float2(.018,.104)+t*float2(.006,-.017)).rg;
                        half2 glints=tex2D(_Noise,q*float2(.023,.16)-t*float2(.009,.021)+ripples*.006).gb;
                        half wave=ripples.x+glints.y;
                        color+=water*(half3(.038,.096,.104)*(wave-.85)+half3(.38,.49,.43)*smoothstep(1.52,1.89,wave));
                        color+=water*(1-water)*(.42+.18*wave);
                    }
                }
                else if(_Surface>.5)
                    color*=half3(.87,.86,.84)*(.62+.21*tex2D(_Meadow,p*.18).g+.29*tex2D(_Noise,p*.018).g+.14*tex2D(_Noise,p*.19).r);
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
