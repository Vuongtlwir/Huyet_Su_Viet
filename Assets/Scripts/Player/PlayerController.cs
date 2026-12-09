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
    private float staminaDrainPerSecond;
    private float staminaRegenPerSecond;
    private float turnSpeed;
    private float gravity;

    private CharacterController cc;
    private float movementX;
    private float movementY;
    private float verticalVelocity;
    private bool isSprintingMode;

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
        staminaDrainPerSecond = BalanceConfig.Player.StaminaDrainPerSecond;
        staminaRegenPerSecond = BalanceConfig.Player.StaminaRegenPerSecond;
        turnSpeed = BalanceConfig.Player.TurnSpeed;
        gravity = BalanceConfig.Player.Gravity;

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
            if (isSprintingMode || CurrentStamina > 0f)
                isSprintingMode = !isSprintingMode;
        }

        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 camF = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Vector3 camR = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        Vector3 move = camF * movementY + camR * movementX;

        if (playerAnimator != null && playerAnimator.IsAttacking) move = Vector3.zero;

        bool moving = move.sqrMagnitude > 0.001f;

        if (isSprintingMode && moving)
            CurrentStamina -= staminaDrainPerSecond * Time.deltaTime;
        else
            CurrentStamina += staminaRegenPerSecond * Time.deltaTime;

        CurrentStamina = Mathf.Clamp(CurrentStamina, 0f, maxStamina);

        if (CurrentStamina <= 0f)
            isSprintingMode = false;

        float currentSpeed = isSprintingMode ? sprintSpeed : speed;

        if (move.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), turnSpeed * Time.deltaTime);

        cc.Move((move * currentSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
    }

    public bool IsSprintingMode => isSprintingMode;
    public float MaxStamina => maxStamina;
    public float CurrentStamina { get; private set; }
    public float NormalizedStamina =>
        maxStamina > 0f ? CurrentStamina / maxStamina : 0f;
}