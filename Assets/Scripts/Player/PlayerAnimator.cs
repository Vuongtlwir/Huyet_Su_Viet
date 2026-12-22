using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAnimator : MonoBehaviour
{
    private static readonly int IS_MOVING = Animator.StringToHash("IsMoving");
    private static readonly int MOVE_X = Animator.StringToHash("MoveX");
    private static readonly int MOVE_Y = Animator.StringToHash("MoveY");
    private static readonly int IS_SPRINTING = Animator.StringToHash("IsSprinting");
    private static readonly int ATTACK = Animator.StringToHash("Attack");
    private static readonly int DEATH = Animator.StringToHash("Death");
    private static readonly int DASH_SKILL = Animator.StringToHash("DashSkill");
    private static readonly int PARRY_SKILL = Animator.StringToHash("ParrySkill");
    private static readonly int HEAVY_SKILL = Animator.StringToHash("HeavySkill");
    private static readonly int ATTACK_STATE = Animator.StringToHash("Armature|Sword_Attack");
    private const float MOVE_EPSILON_SQR = 0.01f;
    private const float DIRECTION_DAMP_TIME = 0.065f;
    private const float ATTACK_ENTER_TIMEOUT = 0.5f;

    [SerializeField] private Animator animator;

    private CharacterController cc;
    private PlayerController playerController;
    private PlayerCombat playerCombat;
    private bool isAttacking;
    private bool attackStateEntered;
    private float attackTimer;
    private bool isDead;

    public bool IsAttacking => isAttacking;
    public bool IsDead => isDead;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        playerController = GetComponent<PlayerController>();
        playerCombat = GetComponent<PlayerCombat>();

        if (animator == null) animator = FindAnimatorWithController();

    }

    Animator FindAnimatorWithController()
    {
        Animator[] all = GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < all.Length; i++)
            if (all[i].runtimeAnimatorController != null) return all[i];
        return null;
    }

    void Update()
    {
        if (animator == null) return;

        if (isDead)
        {
            animator.SetFloat(MOVE_X, 0f);
            animator.SetFloat(MOVE_Y, 0f);
            animator.SetBool(IS_MOVING, false);
            animator.SetBool(IS_SPRINTING, false);
            return;
        }

        UpdateAttackState();

        if (cc == null) return;

        Vector3 velocity = cc.velocity;
        velocity.y = 0f;
        bool isMoving = velocity.sqrMagnitude > MOVE_EPSILON_SQR;
        if (isMoving)
        {
            Vector3 localDirection = transform.InverseTransformDirection(velocity.normalized);
            float damping = animator.GetBool(IS_MOVING) ? DIRECTION_DAMP_TIME : 0f;
            animator.SetFloat(MOVE_X, localDirection.x, damping, Time.deltaTime);
            animator.SetFloat(MOVE_Y, localDirection.z, damping, Time.deltaTime);
        }

        // Chỉ kích hoạt animation Sprint khi nhân vật đang di chuyển VÀ đang ở chế độ Chạy
        bool isSprinting = isMoving && (playerController != null && playerController.IsSprintingMode);

        animator.SetBool(IS_MOVING, isMoving);
        animator.SetBool(IS_SPRINTING, isSprinting);
    }

    void UpdateAttackState()
    {
        if (!isAttacking) return;

        attackTimer += Time.deltaTime;
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);

        if (state.shortNameHash == ATTACK_STATE)
        {
            attackStateEntered = true;
            if (state.normalizedTime >= 1f)
                EndAttack();
        }
        else if (attackStateEntered || attackTimer >= ATTACK_ENTER_TIMEOUT)
        {
            EndAttack();
        }
    }

    void EndAttack()
    {
        isAttacking = false;
        attackStateEntered = false;
        attackTimer = 0f;
    }

    void OnAttack(InputValue value)
    {
        if (animator == null || !value.isPressed || isAttacking || isDead) return;
        isAttacking = true;
        attackStateEntered = false;
        attackTimer = 0f;
        animator.SetTrigger(ATTACK);

        if (playerCombat != null)
            playerCombat.TryAttack();
    }

    public void PlayDash()
    {
        if (animator != null)
            animator.SetTrigger(DASH_SKILL);
    }

    public void PlayParry()
    {
        if (animator != null)
            animator.SetTrigger(PARRY_SKILL);
    }

    public void PlayHeavy()
    {
        if (animator != null)
            animator.SetTrigger(HEAVY_SKILL);
    }

    public void PlayDeath()
    {
        if (isDead)
            return;

        isDead = true;
        isAttacking = false;

        if (animator == null)
            return;

        animator.SetBool(IS_MOVING, false);
        animator.SetBool(IS_SPRINTING, false);
        animator.SetTrigger(DEATH);
    }

    public void OnAttackHit()
    {
        Debug.Log("Attack hit");
    }
}
