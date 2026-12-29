using UnityEngine;

public partial class WorldGame
{
    sealed class BossAttack
    {
        public Den den;
        public Transform warning;
        public float delay=3,remaining;
    }

    static void ClearWarning(BossAttack attack)
    {
        if(attack.warning!=null) attack.warning.gameObject.SetActive(false);
        attack.remaining=0;
        attack.delay=5;
    }

    // The warning stays where the strike was aimed so movement can dodge it.
    bool TickBossAttack(Enemy enemy,float dt,bool chasing,float distance)
    {
        var attack=enemy.special;
        var den=attack.den;
        if(attack.remaining>0)
        {
            attack.remaining-=dt;
            var target=attack.warning.position;
            if(attack.remaining>0) return true;
            ClearWarning(attack);
            enemy.motion.attack=1;
            Color color=new Color32((byte)(den.color>>16),(byte)(den.color>>8),(byte)den.color,255);
            for(int i=0;i<10;i++)
            {
                float angle=i*Mathf.PI*.2f;
                ShowHitEffect(target+new Vector3(Mathf.Cos(angle)*den.radius,.45f,Mathf.Sin(angle)*den.radius),color);
            }
            if(roll<=0&&PlanarDistance(player.position,target)<=den.radius)
            {
                int damage=Mathf.Max(6,Mathf.RoundToInt(Stats(enemy).damage*3.3f)-TotalDefense());
                health-=damage;
                AddDamageText(player.position,"-"+damage,new Color(1,.3f,.18f));
                ShowHitEffect(player.position,color);
            }
            return true;
        }
        if(!chasing) return false;
        attack.delay-=dt;
        if(attack.delay>0 || !CanStrike(enemy.obj.transform.position,player.position)) return false;
        if(enemy.kind==EnemyKind.Phoenix && distance>den.radius) return false;
        if(attack.warning==null)
        {
            attack.warning=new GameObject("Strike zone").transform;
            if(enemy.region==3)cave.Add(attack.warning.gameObject);
            Model(attack.warning,"Strike zone",m=>{
                m.Ring(0xff3824,1,.065f,.19f);
                m.Ring(0xffba45,.92f,.022f,.19f);
                m.Ring(0xff3824,.16f,.04f,.19f);
            });
            attack.warning.localScale=new Vector3(den.radius,1,den.radius);
        }
        Vector3 aim=player.position;
        if(enemy.kind==EnemyKind.Phoenix) aim=enemy.obj.transform.position;
        if(enemy.kind==EnemyKind.Leviathan) aim=Vector3.Lerp(aim,enemy.obj.transform.position,.25f);
        aim.y=0;
        attack.warning.position=aim;
        attack.warning.gameObject.SetActive(true);
        attack.remaining=den.windup;
        Tell(EnemyName(enemy)+"蓄力，离开红圈！");
        return true;
    }
}
