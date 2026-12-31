Shader "OpenWorld/PaintedProps"
{
    Properties { _MainTex ("Paint", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float3 _RangerFocus;
            float4 _JourneySky;
            float4 _MainTex_TexelSize;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 offset:TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                float3 foot=mul(unity_ObjectToWorld,v.vertex).xyz;
                float wind=sin(_Time.y*1.7+foot.z+foot.x*.68);
                float brush=1-smoothstep(.25,1.35,length(foot.xz-_RangerFocus.xz));
                v.vertex.x+=saturate(v.vertex.y)*(.06*wind+.16*brush*sin(_Time.y*10));
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                float3 delta=mul(unity_ObjectToWorld,v.vertex).xyz-_RangerFocus;
                o.offset=mul((float3x3)UNITY_MATRIX_V,delta);
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                if(i.uv.x<0)
                {
                    float d=length(i.uv+float2(2,2));
                    clip(1-d);
                    return fixed4(.038,.085,.092,.27*(1-smoothstep(.76,.95,d)));
                }
                fixed4 c=tex2D(_MainTex,i.uv);
                clip(c.a-.55);
                // Lighten only the dark ink next to a brighter fill. Keep broad shadows.
                if(max(c.r,max(c.g,c.b))<.34)
                {
                    float2 stepUV=_MainTex_TexelSize.xy*1.35;
                    fixed4 l=tex2D(_MainTex,i.uv-float2(stepUV.x,0));
                    fixed4 r=tex2D(_MainTex,i.uv+float2(stepUV.x,0));
                    fixed4 u=tex2D(_MainTex,i.uv+float2(0,stepUV.y));
                    fixed4 d=tex2D(_MainTex,i.uv-float2(0,stepUV.y));
                    fixed3 fill=max(max(l.rgb*l.a,r.rgb*r.a),max(u.rgb*u.a,d.rgb*d.a));
                    c.rgb=lerp(c.rgb,max(c.rgb,fill),.46);
                }
                c.rgb=lerp(c.rgb,fixed3(1,.91,.85),.047);
                // Only cut back foliage that lies in front of the hero.
                float cover=step(.1,i.offset.z)*(1-smoothstep(.62,1.12,length(i.offset.xy)));
                c.rgb*=lerp(half3(1,1,1),half3(.42,.52,.78),_JourneySky.x)*(1-_JourneySky.z);
                c.rgb=lerp(c.rgb,half3(.78,.84,.89),_JourneySky.y*.36);
                return fixed4(c.rgb,1-cover*.82);
            }
            ENDCG
        }
    }
}
