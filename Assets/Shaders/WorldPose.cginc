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
    float altitude : TEXCOORD2;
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
    if(_Surface>5.5)
    {
        float3 grassPos=mul(unity_ObjectToWorld,v.vertex).xyz;
        v.vertex.x+=max(0,grassPos.y)*.27*sin(_Time.y*2.1+grassPos.x*1.6+grassPos.z*.8);
    }
    o.pos=UnityObjectToClipPos(v.vertex);
    float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.world=world.xz;
    o.altitude=world.y;
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.tint=half4(lerp(half3(1,1,1),v.color.rgb,_TintVertices),_Surface>2.5?v.color.a:body*_LimbPose.w);
    return o;
}
