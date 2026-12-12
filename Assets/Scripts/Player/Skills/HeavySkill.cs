using System.Collections;
using BossAI.Boss;
using UnityEngine;

public class HeavySkill : Skill
{
    [SerializeField] private float damage = 42f;
    [SerializeField] private float range = 3f;
    [SerializeField] private float frontDot = 0.2f;
    [SerializeField] private float vulnerableBonus = 1.4f;

    private BossController boss;

    protected override void Awake()
    {
        base.Awake();
        boss = FindFirstObjectByType<BossController>();
    }

    private void Reset()
    {
        windup = 0.7f;
        active = 0.2f;
        recover = 0.4f;
        cooldown = 13f;
    }

    protected override IEnumerator Execute()
    {
        LockMovement();

        if (boss == null)
            boss = FindFirstObjectByType<BossController>();

        FaceToward(boss != null ? boss.transform : null);

        if (windup > 0f)
        {
            Phase = SkillPhase.Windup;
            yield return new WaitForSeconds(windup);
        }

        Phase = SkillPhase.Active;

        TryHit();

        if (active > 0f)
            yield return new WaitForSeconds(active);

        if (recover > 0f)
        {
            Phase = SkillPhase.Recover;
            yield return new WaitForSeconds(recover);
        }

        UnlockMovement();
    }

    private void TryHit()
    {
        if (boss == null)
            return;

        Vector3 to = boss.transform.position - transform.position;
        to.y = 0f;

        if (to.sqrMagnitude > range * range)
            return;

        if (to.sqrMagnitude > 0.0001f &&
            Vector3.Dot(transform.forward, to.normalized) < frontDot)
            return;

        float amount = damage;

        if (boss.IsVulnerable)
            amount *= vulnerableBonus;

        boss.TakeDamage(amount);
    }
}
