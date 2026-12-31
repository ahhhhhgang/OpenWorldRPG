using UnityEngine;

public partial class WorldGame
{
    MeshRenderer rangerRenderer,swordRenderer,freeRenderer;
    Vector3 lastRangerPosition;
    float rangerStride,rangerSpeed,rangerSwing;

    bool spinning;
    void BeginStrike(Vector3 target,bool area)
    {
        if(gathering)CancelMovement();
        Vector3 direction=target-player.position;
        direction.y=0;
        if(direction.sqrMagnitude>.001f)player.rotation=Quaternion.LookRotation(direction);
        spinning=area;
        rangerSwing=1;
        if(!area)return;
        attackTimer=Mathf.Max(attackTimer,.54f);
        var wave=new GameObject("Sweeping slash");
        var origin=player.position-Vector3.up*.76f;
        wave.transform.position=origin;
        Model(wave.transform,"Sweeping slash",m=>{
            m.Ring(0xffaa38,1,.065f,0);
            m.Ring(0xfff4ac,.935f,.026f,.01f);
        });
        combatEffects.Add(new CombatEffect{obj=wave,from=origin,to=origin,duration=.48f,growth=4});
    }

    void PoseRanger(float dt)
    {
        FacePose();
        float distance=PlanarDistance(player.position,lastRangerPosition);
        lastRangerPosition=player.position;
        rangerSpeed=Mathf.MoveTowards(rangerSpeed,Mathf.Clamp01(distance/Mathf.Max(.001f,dt*4)),dt*9);
        rangerStride+=Mathf.Min(distance,.4f)*4;
        float step=Mathf.Sin(rangerStride)*rangerSpeed;
        rangerSwing=Mathf.Max(0,rangerSwing-dt/(spinning?.54f:.37f));
        float phase=1-rangerSwing;
        float force=Mathf.Sin(phase*Mathf.PI);
        if(rangerSwing<=0 || gathering)force=0;
        float sweep=Mathf.SmoothStep(0,1,phase);
        if(roll<=0)ranger.localRotation=Quaternion.Euler(0,spinning&&force>0?360*sweep:force*32,0);
        // Rotate around the shoulder, keeping the hilt attached through the follow-through.
        var arm=swordRenderer.transform;
        var pivot=new Vector3(-.49f,1.23f,.05f);
        arm.localRotation=Quaternion.Euler(force*(spinning?84:105),force*(sweep*125-53),force*20);
        arm.localPosition=pivot-arm.localRotation*pivot;
        float strike=force;
        if(gathering)
        {
            PoseGathering();
            return;
        }
        colorBlock.Clear();
        float stretch=(1-rangerSpeed)*Mathf.Max(0,Mathf.Sin(J.clock*.72f)-.92f);
        colorBlock.SetVector(BodyPose,new Vector4(.11f*step*step,.014f*Mathf.Sin(Time.time*3)+stretch,
            -.06f*rangerSpeed-.087f*strike,-.19f*strike));
        colorBlock.SetVector(LimbPose,new Vector4(0,.185f*step+.19f*strike,0,0));
        rangerRenderer.SetPropertyBlock(colorBlock);
        swordRenderer.SetPropertyBlock(colorBlock);
        freeRenderer.SetPropertyBlock(colorBlock);
        colorBlock.Clear();
    }

    sealed class MonsterMotion
    {
        public MeshRenderer renderer;
        public Vector3 patrolPoint,previous;
        public float phase,stride,pace,patrolDelay,attack,hit;
        public bool patrolling,aiming;
    }

    static readonly int BodyPose=Shader.PropertyToID("_BodyPose");
    static readonly int LimbPose=Shader.PropertyToID("_LimbPose");
    readonly System.Random patrolRandom=new System.Random(936);

    void ResetMotion(Enemy enemy,Vector3 position)
    {
        var motion=enemy.motion;
        motion.previous=position;
        motion.patrolPoint=position;
        motion.patrolling=motion.aiming=false;
        motion.attack=motion.hit=motion.pace=motion.stride=0;
        motion.phase=(float)patrolRandom.NextDouble()*Mathf.PI*2;
        motion.patrolDelay=.6f+motion.phase*.5f;
        enemy.obj.transform.rotation=Quaternion.Euler(0,motion.phase*Mathf.Rad2Deg,0);
        PoseMonster(enemy,0);
    }

    // A short, clear walk from home avoids running a second path search for patrols.
    void Patrol(Enemy enemy,float dt)
    {
        var motion=enemy.motion;
        var position=enemy.obj.transform.position;
        if(!motion.patrolling)
        {
            if(PlanarDistance(position,enemy.home)>.3f)
            {
                MoveEnemy(enemy,enemy.home,Stats(enemy).speed,dt);
                return;
            }
            motion.patrolDelay-=dt;
            if(motion.patrolDelay>0) return;
            motion.patrolDelay=1.3f+2.5f*(float)patrolRandom.NextDouble();
            float angle=(float)patrolRandom.NextDouble()*Mathf.PI*2;
            float radius=1.6f+1.9f*(float)patrolRandom.NextDouble();
            var point=enemy.home+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius;
            if(CurrentRegion(point)!=enemy.region || !SegmentClear(position,point)) return;
            if(enemy.region==0 && PlanarDistance(point,Vector3.zero)<7) return;
            motion.patrolPoint=point;
            motion.patrolling=true;
        }
        if(PlanarDistance(position,motion.patrolPoint)<.2f || !SegmentClear(position,motion.patrolPoint))
        {
            motion.patrolling=false;
            return;
        }
        MoveEnemy(enemy,motion.patrolPoint,Stats(enemy).speed*.52f,dt);
    }

    static void FaceEnemyTarget(Enemy enemy,Vector3 direction,float dt)
    {
        direction.y=0;
        if(direction.sqrMagnitude<.000001f) return;
        var root=enemy.obj.transform;
        root.rotation=Quaternion.Slerp(root.rotation,Quaternion.LookRotation(-direction),1-Mathf.Exp(-14*dt));
    }

    void PoseMonster(Enemy enemy,float dt)
    {
        var motion=enemy.motion;
        var position=enemy.obj.transform.position;
        float travel=PlanarDistance(position,motion.previous);
        motion.previous=position;
        float pace=dt>0?Mathf.Clamp01(travel/(dt*Stats(enemy).speed)):0;
        motion.pace=Mathf.MoveTowards(motion.pace,pace,dt*7);
        motion.phase+=dt;
        motion.stride+=travel*(enemy.boss?2.5f:4.8f);
        float step=Mathf.Sin(motion.stride)*motion.pace;
        float breath=Mathf.Sin(motion.phase*3.2f);
        float lift=.085f*step*step;
        float stretch=.031f*breath;
        float wing=0;
        float tail=.27f*Mathf.Sin(motion.phase*4+motion.stride*.4f);
        switch(enemy.kind)
        {
            case EnemyKind.Slime:
            case EnemyKind.Seedling:
            case EnemyKind.Thorn:
            case EnemyKind.Sprout:
                float hop=Mathf.Sin(motion.phase*4.7f+motion.stride);
                lift=Mathf.Max(0,hop)*(.09f+.37f*motion.pace);
                stretch+=hop*(enemy.kind==EnemyKind.Slime?.16f:.075f);
                break;
            case EnemyKind.Phoenix:
            case EnemyKind.IceWisp:
            case EnemyKind.Moth:
            case EnemyKind.Ray:
                float rate=enemy.kind==EnemyKind.Moth?13:enemy.kind==EnemyKind.Ray?4.3f:6;
                wing=Mathf.Sin(motion.phase*rate)*.52f;
                lift=.34f+.18f*Mathf.Sin(motion.phase*3.7f)-wing*.21f;
                if(enemy.kind==EnemyKind.Ray) wing*=.62f;
                break;
            case EnemyKind.Leviathan:
                tail*=2;
                stretch+=.045f*breath;
                break;
            case EnemyKind.Crab:
            case EnemyKind.Scorpion:
                step+=.24f*Mathf.Sin(motion.phase*5);
                break;
        }

        float charge=motion.aiming?Mathf.SmoothStep(0,.5f,1-enemy.cooldown/.22f):0;
        if(enemy.special!=null && enemy.special.remaining>0)
            charge=1-enemy.special.remaining/ enemy.special.den.windup;
        float strike=motion.attack*motion.attack;
        float recoil=motion.hit*motion.hit;
        float lean=.06f*motion.pace+.12f*strike-.13f*recoil-.14f*charge;
        float lunge=.42f*strike-.18f*recoil-.17f*charge;
        stretch-=.13f*charge+.11f*recoil;
        // One shared mesh per species. Only the visible pose moves, never the hit position.
        colorBlock.Clear();
        Color tint=enemy.variant==2?new Color(1.6f,1.42f,.48f):enemy.variant==3?new Color(.65f,.42f,1.4f):Color.white;
        if(enemy.statusTime>0)tint=Color.Lerp(tint,ElementColors[enemy.ailment],.54f);
        else if(enemy.furious)tint=new Color(1.5f,.65f,.53f);
        colorBlock.SetColor("_Color",tint);
        colorBlock.SetFloat("_TintVertices",1);
        colorBlock.SetVector(BodyPose,new Vector4(lift,stretch,lean,lunge));
        colorBlock.SetVector(LimbPose,new Vector4(wing,step*.28f,tail,recoil*.8f));
        motion.renderer.SetPropertyBlock(colorBlock);
        colorBlock.Clear();
        motion.attack=Mathf.Max(0,motion.attack-dt*3.6f);
        motion.hit=Mathf.Max(0,motion.hit-dt*5);
    }
}
