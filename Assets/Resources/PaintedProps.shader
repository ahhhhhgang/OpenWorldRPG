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
            float4 _MainTex_TexelSize;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 offset:TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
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
                    return fixed4(.045,.115,.16,.34-.14*step(.76,d));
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
                return fixed4(c.rgb,1-cover*.82);
            }
            ENDCG
        }
    }
}
