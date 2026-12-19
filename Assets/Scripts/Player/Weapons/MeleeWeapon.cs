using System.Collections;
using BossAI.Boss;
using BossAI.Core;
using UnityEngine;

public class MeleeWeapon : MonoBehaviour, IWeapon
{
    private const int MAX_HITS = 16;
    private const float HIT_HEIGHT = 1f;

    [SerializeField] private LayerMask hitMask;

    private float windup;
    private float active;
    private float recover;
    private float cooldown;
    private float range;
    private float damage;

    private readonly Collider[] hits = new Collider[MAX_HITS];
    private float cooldownTimer;
    private bool attacking;
    private bool telegraphing;

    public float Windup => windup;
    public float Active => active;
    public float Recover => recover;
    public float Cooldown => cooldown;
    public float Range => range;
    public float Damage => damage;
    public bool IsReady => !attacking && cooldownTimer <= 0f;

    private void Awake()
    {
        ClassStats stats = CharacterClassTable.Melee;

        windup = stats.WeaponWindup;
        active = stats.WeaponActive;
        recover = stats.WeaponRecover;
        cooldown = stats.WeaponCooldown;
        range = stats.WeaponRange;
        damage = stats.WeaponDamage;

        if (hitMask == 0)
            hitMask = LayerConfig.EnemyMask;
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
    }

    public void StartAttack()
    {
        if (!IsReady)
            return;

        EventBus.Publish(new AttackAttemptEvent { time = Time.time });
        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        attacking = true;
        telegraphing = true;

        yield return new WaitForSeconds(windup);

        telegraphing = false;
        ApplyHit();

        yield return new WaitForSeconds(active);
        yield return new WaitForSeconds(recover);

        cooldownTimer = cooldown;
        attacking = false;
    }

    private void ApplyHit()
    {
        Vector3 center = transform.position
            + Vector3.up * HIT_HEIGHT
            + transform.forward * (range * 0.5f);

        int count = Physics.OverlapSphereNonAlloc(
            center,
            range * 0.5f,
            hits,
            hitMask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider hit = hits[i];

            if (hit == null)
                continue;

            IDamageable target = hit.GetComponentInParent<IDamageable>();

            if (target == null)
                continue;

            BossController boss = hit.GetComponentInParent<BossController>();

            if (boss != null &&
                !boss.IsDormant &&
                !boss.IsDead &&
                !boss.IsInvulnerable)
            {
                EventBus.Publish(new AttackHitEvent { time = Time.time });
            }

            target.TakeDamage(damage);
        }
    }

    private void OnDrawGizmos()
    {
        if (!telegraphing)
            return;

        Gizmos.color = Color.red;

        Vector3 center = transform.position
            + Vector3.up * HIT_HEIGHT
            + transform.forward * (range * 0.5f);

        Gizmos.DrawWireSphere(center, range * 0.5f);
    }
}
