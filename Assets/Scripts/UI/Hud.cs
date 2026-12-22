using BossAI.Boss;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Hud : MonoBehaviour
{
    [SerializeField] private GameObject aimDot;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private PlayerController playerController;

    [SerializeField] private Image playerHpFill;
    [SerializeField] private Image bossHpFill;
    [SerializeField] private Image staminaFill;

    [SerializeField] private Image playerHpTrail;
    [SerializeField] private Image bossHpTrail;
    [SerializeField] private float trailHold = 0.35f;
    [SerializeField] private float trailDrainPerSecond = 0.4f;

    [SerializeField] private TMP_Text playerHpText;

    private float playerTrail = 1f;
    private float playerTrailHold;
    private float bossTrail = 1f;
    private float bossTrailHold;
    private int lastPlayerHpShown = -1;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (bossHealth == null)
            bossHealth = FindFirstObjectByType<BossHealth>();

        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();

        playerTrail = playerHealth != null ? playerHealth.NormalizedHp : 1f;
        bossTrail = bossHealth != null ? bossHealth.NormalizedHp : 1f;
    }

    private void Update()
    {
        bool aiming = playerHealth != null && !playerHealth.IsDead && Time.timeScale > 0f;
        if (aimDot != null && aimDot.activeSelf != aiming)
            aimDot.SetActive(aiming);

        float playerHp = playerHealth != null ? playerHealth.NormalizedHp : 1f;
        float bossHp = bossHealth != null ? bossHealth.NormalizedHp : 1f;

        if (playerHpFill != null && playerHealth != null)
            playerHpFill.fillAmount = playerHp;

        if (bossHpFill != null && bossHealth != null)
            bossHpFill.fillAmount = bossHp;

        if (staminaFill != null && playerController != null)
            staminaFill.fillAmount = playerController.NormalizedStamina;

        UpdateTrail(playerHpTrail, playerHp, ref playerTrail, ref playerTrailHold);
        UpdateTrail(bossHpTrail, bossHp, ref bossTrail, ref bossTrailHold);
        UpdatePlayerHpText();
    }

    private void UpdateTrail(
        Image trail,
        float current,
        ref float shown,
        ref float hold)
    {
        if (trail == null)
            return;

        if (current >= shown)
        {
            shown = current;
            hold = trailHold;
        }
        else if (hold > 0f)
        {
            hold -= Time.deltaTime;
        }
        else
        {
            shown = Mathf.MoveTowards(
                shown,
                current,
                trailDrainPerSecond * Time.deltaTime);
        }

        trail.fillAmount = shown;
    }

    private void UpdatePlayerHpText()
    {
        if (playerHpText == null || playerHealth == null)
            return;

        int hp = Mathf.CeilToInt(playerHealth.CurrentHp);

        if (hp == lastPlayerHpShown)
            return;

        lastPlayerHpShown = hp;
        playerHpText.text = hp + " / " + Mathf.CeilToInt(playerHealth.MaxHp);
    }
}
