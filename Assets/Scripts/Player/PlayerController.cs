using BossAI.Core;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private Transform cam;
    [SerializeField] private PlayerAnimator playerAnimator;
    [SerializeField] private PlayerHealth playerHealth;

    private float speed;
    private float sprintSpeed;
    private float maxStamina;
    private float staminaRegenPerSecond;
    private float turnSpeed;
    private float gravity;
    private float dodgeDistance;
    private float dodgeDuration;
    private float dodgeStaminaCost;
    private float dodgeInvulnerable;
    private float dodgeRegenDelay;
    private float regenDelayTimer;

    private CharacterController cc;
    private float movementX;
    private float movementY;
    private float verticalVelocity;
    private bool isSprintingMode;
    private float dodgeTimer;
    private Vector3 dodgeDirection;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        if (playerAnimator == null) playerAnimator = GetComponent<PlayerAnimator>();
        if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();

        CharacterClass cls = playerHealth != null
            ? playerHealth.Class
            : CharacterClass.Melee;

        ClassStats stats = CharacterClassTable.Get(cls);

        speed = stats.MoveSpeed;
        sprintSpeed = stats.SprintSpeed;
        maxStamina = BalanceConfig.Player.MaxStamina;
        staminaRegenPerSecond = BalanceConfig.Player.StaminaRegenPerSecond;
        turnSpeed = BalanceConfig.Player.TurnSpeed;
        gravity = BalanceConfig.Player.Gravity;
        dodgeDistance = BalanceConfig.Player.DodgeDistance;
        dodgeDuration = Mathf.Max(0.01f, BalanceConfig.Player.DodgeDuration);
        dodgeStaminaCost = BalanceConfig.Player.DodgeStaminaCost;
        dodgeInvulnerable = BalanceConfig.Player.DodgeInvulnerable;
        dodgeRegenDelay = BalanceConfig.Player.DodgeRegenDelay;

        CurrentStamina = maxStamina;
    }

    void OnMove(InputValue movementValue)
    {
        Vector2 movementVector = movementValue.Get<Vector2>();
        movementX = movementVector.x;
        movementY = movementVector.y;
    }

    void Update()
    {
        // Nhấn phím Ctrl để bật/tắt chế độ chạy
        if (Keyboard.current != null && 
           (Keyboard.current.leftCtrlKey.wasPressedThisFrame || Keyboard.current.rightCtrlKey.wasPressedThisFrame))
        {
            isSprintingMode = !isSprintingMode;
        }

        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 camF = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Vector3 camR = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        Vector3 move = camF * movementY + camR * movementX;

        if (playerAnimator != null && playerAnimator.IsAttacking) move = Vector3.zero;

        if (regenDelayTimer > 0f)
            regenDelayTimer -= Time.deltaTime;

        if (dodgeTimer <= 0f &&
            Mouse.current != null &&
            Mouse.current.rightButton.wasPressedThisFrame)
        {
            TryStartDodge(move);
        }

        if (dodgeTimer > 0f)
        {
            dodgeTimer -= Time.deltaTime;

            float dodgeSpeed = dodgeDistance / dodgeDuration;

            cc.Move((dodgeDirection * dodgeSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);

            RegenStamina();
            return;
        }

        RegenStamina();

        float currentSpeed = isSprintingMode ? sprintSpeed : speed;

        if (move.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), turnSpeed * Time.deltaTime);

        cc.Move((move * currentSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
    }

    private void RegenStamina()
    {
        if (regenDelayTimer > 0f)
            return;

        CurrentStamina = Mathf.Clamp(
            CurrentStamina + staminaRegenPerSecond * Time.deltaTime,
            0f,
            maxStamina);
    }

    private void TryStartDodge(Vector3 moveInput)
    {
        if (CurrentStamina < dodgeStaminaCost)
            return;

        Vector3 dir = moveInput;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.001f)
            dir = transform.forward;

        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f)
            return;

        dir.Normalize();

        dodgeDirection = dir;
        dodgeTimer = dodgeDuration;
        CurrentStamina -= dodgeStaminaCost;
        regenDelayTimer = dodgeRegenDelay;

        transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

        if (playerHealth != null)
            playerHealth.SetInvulnerable(dodgeInvulnerable);

        BossAI.Core.EventBus.Publish(new PlayerDodgeEvent { time = Time.time });
    }

    public bool IsSprintingMode => isSprintingMode;
    public float MaxStamina => maxStamina;
    public float CurrentStamina { get; private set; }
    public float NormalizedStamina =>
        maxStamina > 0f ? CurrentStamina / maxStamina : 0f;
}