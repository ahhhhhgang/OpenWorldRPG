using UnityEngine;

public partial class WorldGame
{
    static readonly string[] GatherVerbs={"砍伐中","采矿中","采药中","垂钓中"};
    readonly Transform[] toolModels=new Transform[4];
    ToolType workingTool;
    Transform workArm,workGrip,fishingLine,floatBob;
    float hand;
    Vector3 nodeRest;
    Quaternion nodeRotation;

    static void SculptTool(Sculpture m,ToolType tool)
    {
        m.BeginBody();
        m.Part(0x93462d,0,0,0,.178f,.178f,.207f);
        m.Part(Gold,0,-.088f,0,.166f,.075f,.183f);
        float length=tool==ToolType.Rod?2.4f:tool==ToolType.Sickle?.79f:1.22f;
        m.Part(0x945332,0,length*.5f-.11f,0,.076f,length*.5f+.21f,.076f,0,.97f);
        m.Part(Gold,0,length-.1f,0,.106f,.12f,.106f);
        if(tool==ToolType.Axe)
        {
            m.Part(0x455581,0,1.23f,.11f,.145f,.228f,.379f,0,.91f);
            m.Part(0xb2eaff,0,1.23f,.424f,.099f,.373f,.145f,0,.97f);
            m.Part(Ivory,0,1.23f,.522f,.064f,.308f,.065f);
        }
        else if(tool==ToolType.Pickaxe)
        {
            m.Part(0x486689,0,1.25f,0,.153f,.158f,.419f);
            for(int s=-1;s<=1;s+=2)
                m.Part(0xb2eaff,0,1.16f,s*.38f,.119f,.38f,.135f,0,0,6,s*112);
        }
        else if(tool==ToolType.Sickle)
        {
            for(int i=0;i<8;i++)
            {
                float a=i*.339f;
                m.Part(i<2?0x6577a2:0xc3f6fa,0,.7f+.374f*Mathf.Sin(a),.359f*(1-Mathf.Cos(a)),
                    .078f,.139f,.104f-i*.009f,0,.72f,6,a*Mathf.Rad2Deg);
            }
        }
        else
        {
            m.Part(0xe65745,0,.36f,.108f,.137f,.123f,.105f);
            for(int i=1;i<=3;i++) m.Part(Gold,0,.8f*i,0,.083f,.057f,.083f);
        }
    }

    void StartToolPose()
    {
        workingTool=ToolForResource(gatherTarget.type);
        nodeRest=gatherTarget.obj.transform.position;
        nodeRotation=gatherTarget.obj.transform.rotation;
        Vector3 facing=nodeRest-player.position;
        facing.y=0;
        if(facing.sqrMagnitude>.0001f) player.rotation=Quaternion.LookRotation(facing);
        if(!workArm)
        {
            workArm=new GameObject("Gather sleeve").transform;
            workArm.SetParent(ranger,false);
            Model(workArm,"Gather sleeve",m=>{
                m.BeginBody();
                m.Part(0xffdb9c,0,.5f,0,.175f,.57f,.17f);
                m.Part(0x823d28,0,.78f,0,.171f,.25f,.176f);
                m.Part(Gold,0,.68f,0,.183f,.058f,.182f);
            });
        }
        int index=(int)workingTool;
        if(!toolModels[index])
        {
            var held=new GameObject(workingTool.ToString()).transform;
            held.SetParent(ranger,false);
            Model(held,"Gather "+workingTool,m=>SculptTool(m,workingTool));
            toolModels[index]=held;
        }
        if(workingTool==ToolType.Rod && !fishingLine)
        {
            fishingLine=Shape("Line",PrimitiveType.Cylinder,Vector3.zero,Vector3.one,
                new Color(.95f,1,.92f)).transform;
            floatBob=Shape("Bobber",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.18f,
                new Color(1,.18f,.22f)).transform;
        }
        workGrip=toolModels[index];
        workGrip.gameObject.SetActive(true);
        workArm.gameObject.SetActive(true);
        hand=Vector3.Dot(player.right,ViewRotation*Vector3.forward)>0?-1:1;
        freeRenderer.transform.localRotation=hand<0?Quaternion.identity:Quaternion.Euler(0,180,0);
        swordRenderer.enabled=false;
        rangerSwing=0;
        PoseGathering();
    }

    void PoseGathering()
    {
        float t=Mathf.Clamp01(gatherElapsed/gatherDuration);
        bool rod=workingTool==ToolType.Rod;
        bool herbs=workingTool==ToolType.Sickle;
        bool mining=workingTool==ToolType.Pickaxe;
        float cycle=Mathf.Repeat(t*(herbs?2:3),1);
        float hit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.29f,.6f,cycle))*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.66f,1,cycle)));
        float lift=Mathf.Sin(Mathf.Min(1,cycle/.48f)*Mathf.PI);
        float pitch,yaw,lean;
        if(rod)
        {
            float cast=Mathf.SmoothStep(0,1,t/.23f)*(1-Mathf.SmoothStep(0,1,(t-.84f)/.16f));
            pitch=-24+cast*92+3*Mathf.Sin(t*30);
            yaw=8;
            lean=cast*.087f;
            workGrip.localPosition=new Vector3(hand*.62f,1.12f+.3f*(1-cast),.49f);
        }
        else
        {
            pitch=herbs?103:31-lift*55+hit*(mining?60:36);
            yaw=herbs?Mathf.Lerp(-31,57,hit):mining?12:Mathf.Lerp(-17,18,hit);
            lean=herbs?.24f+.11f*hit:.18f*hit-.07f*lift;
            workGrip.localPosition=new Vector3(hand*(.76f-.37f*hit),
                herbs?.66f:1.15f+.51f*lift-.09f*hit,.23f+.54f*hit);
            float impact=Mathf.Clamp01(1-Mathf.Abs(cycle-.63f)/.094f);
            var target=gatherTarget.obj.transform;
            target.position=nodeRest+Vector3.up*(impact*(mining?.089f:.032f));
            target.rotation=Quaternion.AngleAxis((herbs?9:mining?2.2f:4)*impact,ViewRotation*Vector3.forward)*nodeRotation;
        }
        workGrip.localRotation=Quaternion.Euler(0,-hand*yaw,0)*Quaternion.Euler(pitch,0,herbs?0:-hand*17*(1-hit));
        Vector3 shoulder=new Vector3(hand*.43f,1.13f,.05f+lean*1.13f);
        Vector3 reach=workGrip.localPosition-shoulder;
        workArm.localPosition=shoulder;
        workArm.localRotation=Quaternion.FromToRotation(Vector3.up,reach);
        workArm.localScale=new Vector3(1,reach.magnitude,1);
        if(rod)
        {
            Vector3 tip=workGrip.TransformPoint(Vector3.up*2.4f);
            float cast=Mathf.SmoothStep(0,1,t/.25f)*(1-Mathf.SmoothStep(0,1,(t-.86f)/.14f));
            Vector3 bob=Vector3.Lerp(tip-Vector3.up*.33f,nodeRest+Vector3.up*(.29f+.06f*Mathf.Sin(t*38)),cast);
            fishingLine.gameObject.SetActive(true);
            floatBob.gameObject.SetActive(true);
            floatBob.position=bob;
            fishingLine.position=(tip+bob)*.5f;
            fishingLine.rotation=Quaternion.FromToRotation(Vector3.up,bob-tip);
            fishingLine.localScale=new Vector3(.021f,(tip-bob).magnitude*.5f,.021f);
        }
        colorBlock.Clear();
        colorBlock.SetVector(BodyPose,new Vector4(0,herbs?-.125f:-lean*.23f,-lean,0));
        rangerRenderer.SetPropertyBlock(colorBlock);
        freeRenderer.SetPropertyBlock(colorBlock);
        colorBlock.Clear();
    }

    void EndToolPose()
    {
        if(gatherTarget.obj) gatherTarget.obj.transform.SetPositionAndRotation(nodeRest,nodeRotation);
        workArm.gameObject.SetActive(false);
        workGrip.gameObject.SetActive(false);
        if(fishingLine)
        {
            fishingLine.gameObject.SetActive(false);
            floatBob.gameObject.SetActive(false);
        }
        swordRenderer.enabled=true;
        freeRenderer.transform.localRotation=Quaternion.identity;
        freeRenderer.SetPropertyBlock(null);
        rangerRenderer.SetPropertyBlock(null);
        rangerSwing=0;
    }
}
