using System.Collections;
using UnityEngine;

public enum SkillPhase
{
    Idle,
    Windup,
    Active,
    Recover
}

public abstract class Skill : MonoBehaviour
{
    [SerializeField] protected float windup = 0.2f;
    [SerializeField] protected float active = 0.2f;
    [SerializeField] protected float recover = 0.2f;
    [SerializeField] protected float cooldown = 6f;

    private float cooldownTimer;
    private bool running;
    private SkillManager manager;
    private bool movementLocked;

    public float Cooldown => cooldown;
    public float CooldownRemaining => Mathf.Max(0f, cooldownTimer);
    public float CooldownNormalized =>
        cooldown > 0f ? Mathf.Clamp01(cooldownTimer / cooldown) : 0f;
    public bool IsReady => !running && cooldownTimer <= 0f;
    public bool IsRunning => running;
    public SkillPhase Phase { get; protected set; }
    public bool IsCancellable => running && Phase == SkillPhase.Recover;

    protected PlayerController Controller { get; private set; }
    protected PlayerHealth Health { get; private set; }
    protected CharacterController Cc { get; private set; }
    protected PlayerAnimator Animator { get; private set; }

    protected virtual void Awake()
    {
        Controller = GetComponent<PlayerController>();
        Health = GetComponent<PlayerHealth>();
        Cc = GetComponent<CharacterController>();
        manager = GetComponent<SkillManager>();
        Animator = GetComponent<PlayerAnimator>();
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
    }

    public bool TryActivate(bool isUltimate = false)
    {
        if (!IsReady)
            return false;

        if (Health != null && Health.IsDead)
            return false;

        BossAI.Core.EventBus.Publish(new BossAI.Core.PlayerSkillEvent
        {
            time = Time.time,
            isUltimate = isUltimate
        });
        StartCoroutine(Run());
        return true;
    }

    public void Cancel()
    {
        StopAllCoroutines();

        if (running)
            cooldownTimer = cooldown;

        running = false;
        Phase = SkillPhase.Idle;
        UnlockMovement();
    }

    protected void LockMovement()
    {
        if (movementLocked)
            return;

        movementLocked = true;

        if (manager != null)
            manager.AcquireMovementLock();
    }

    protected void UnlockMovement()
    {
        if (!movementLocked)
            return;

        movementLocked = false;

        if (manager != null)
            manager.ReleaseMovementLock();
    }

    private IEnumerator Run()
    {
        running = true;
        Phase = SkillPhase.Idle;
        yield return Execute();
        cooldownTimer = cooldown;
        running = false;
        Phase = SkillPhase.Idle;
    }

    protected abstract IEnumerator Execute();

    protected void FaceToward(Transform target)
    {
        if (target == null)
            return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }
}
