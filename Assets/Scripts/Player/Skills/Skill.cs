using System.Collections;
using UnityEngine;

public abstract class Skill : MonoBehaviour
{
    [SerializeField] protected float windup = 0.2f;
    [SerializeField] protected float active = 0.2f;
    [SerializeField] protected float recover = 0.2f;
    [SerializeField] protected float cooldown = 6f;

    private float cooldownTimer;
    private bool running;

    public float Cooldown => cooldown;
    public float CooldownRemaining => Mathf.Max(0f, cooldownTimer);
    public float CooldownNormalized =>
        cooldown > 0f ? Mathf.Clamp01(cooldownTimer / cooldown) : 0f;
    public bool IsReady => !running && cooldownTimer <= 0f;
    public bool IsRunning => running;

    protected PlayerController Controller { get; private set; }
    protected PlayerHealth Health { get; private set; }
    protected CharacterController Cc { get; private set; }

    protected virtual void Awake()
    {
        Controller = GetComponent<PlayerController>();
        Health = GetComponent<PlayerHealth>();
        Cc = GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
    }

    public bool TryActivate()
    {
        if (!IsReady)
            return false;

        if (Health != null && Health.IsDead)
            return false;

        StartCoroutine(Run());
        return true;
    }

    public void Cancel()
    {
        StopAllCoroutines();
        running = false;
    }

    private IEnumerator Run()
    {
        running = true;
        yield return Execute();
        cooldownTimer = cooldown;
        running = false;
    }

    protected abstract IEnumerator Execute();
}
