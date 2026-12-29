using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    static bool IsShooter(EnemyKind kind) =>
        kind==EnemyKind.Seedling || kind==EnemyKind.IceWisp || kind==EnemyKind.Thorn;

    static void SculptShooter(Sculpture m,EnemyKind kind)
    {
        bool ice=kind==EnemyKind.IceWisp, thorn=kind==EnemyKind.Thorn;
        int body=ice?0x489ee9:thorn?0x299686:0x79c643;
        int accent=ice?0x9bffff:thorn?0xfa579f:0xffad32;
        m.Part(body,0,.78f,0,.52f,thorn?.77f:.55f,.46f,0,.84f);
        for(int side=-1;side<=1;side+=2)
        {
            m.Part(Ink,.2f*side,.91f,-.42f,.08f,.13f,.055f);
            m.Part(Ivory,.2f*side,.96f,-.465f,.03f,.04f,.025f);
            if(ice)
                m.Part(accent,.64f*side,.93f,0,.21f,.62f,.17f,-42*side,0,5,0,Joint.Wing);
            else
                m.Part(body,.48f*side,thorn?.66f:.24f,0,.23f,.42f,.22f,-side*(thorn?24:65),.5f);
        }
        if(!ice && !thorn)
        {
            for(int i=0;i<9;i++)
            {
                float a=i*2*Mathf.PI/9;
                m.Part(accent,.58f*Mathf.Sin(a),.86f+.58f*Mathf.Cos(a),.12f,.21f,.32f,.14f,-i*40);
            }
        }
        else for(int i=-1;i<=1;i++)
            m.Part(accent,i*.24f,1.45f-.12f*Mathf.Abs(i),0,.14f,.36f,.14f,-i*26,0,5);
        m.Part(accent,0,.64f,-.49f,.21f,.19f,.19f);
        m.Part(Ink,0,.64f,-.65f,.115f,.105f,.05f);
    }

    sealed class Shot
    {
        public GameObject obj;
        public EnemyKind kind;
        public Vector3 velocity;
        public float remaining;
        public int damage;
    }
    readonly List<Shot> shots=new List<Shot>();

    void FireShot(EnemyKind kind,Vector3 origin,Vector3 aim,int damage)
    {
        Vector3 dir=aim-origin;
        dir.y=0;
        Shot shot=null;
        foreach(var candidate in shots)
            if(candidate.kind==kind && !candidate.obj.activeSelf){shot=candidate;break;}
        if(shot==null)
        {
            Color color=kind==EnemyKind.IceWisp?Color.cyan:kind==EnemyKind.Thorn?
                new Color(1,.12f,.55f):new Color(1,.62f,.05f);
            shot=new Shot{kind=kind,obj=Shape("Bolt "+kind,PrimitiveType.Sphere,origin,
                new Vector3(.36f,.36f,.62f),color)};
            Shape("Spark",PrimitiveType.Sphere,new Vector3(0,0,-.54f),Vector3.one*.56f,Color.white,shot.obj.transform);
            shots.Add(shot);
        }
        shot.damage=damage;
        shot.remaining=1.65f;
        shot.velocity=(dir.sqrMagnitude<.0001f?Vector3.forward:dir.normalized)*(kind==EnemyKind.Seedling?5:6);
        shot.obj.transform.SetPositionAndRotation(origin+Vector3.up*.75f,Quaternion.LookRotation(shot.velocity));
        shot.obj.SetActive(true);
    }

    void TickShots(float dt)
    {
        foreach(var shot in shots)
        {
            if(!shot.obj.activeSelf) continue;
            Vector3 start=shot.obj.transform.position;
            float step=Mathf.Min(dt,shot.remaining);
            Vector3 offset=player.position-start;
            offset.y=0;
            // Check the entire travelled segment, including slow frames.
            float closest=Mathf.Clamp(Vector3.Dot(offset,shot.velocity)/shot.velocity.sqrMagnitude,0,step);
            bool hit=(offset-shot.velocity*closest).sqrMagnitude<=.54f*.54f;
            Vector3 end=start+shot.velocity*(hit?closest:step);
            shot.remaining-=step;
            if(!SegmentClear(start,end)) shot.obj.SetActive(false);
            else if(hit)
            {
                if(roll>0){shot.obj.SetActive(false);continue;}
                health-=shot.damage;
                AddDamageText(player.position,"-"+shot.damage,new Color(1,.42f,.3f));
                ShowHitEffect(player.position,new Color(1,.25f,.16f));
                shot.obj.SetActive(false);
            }
            else if(shot.remaining<=0) shot.obj.SetActive(false);
            else shot.obj.transform.position=end;
        }
    }
}
