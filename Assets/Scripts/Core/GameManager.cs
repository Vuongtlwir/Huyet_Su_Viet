using System;
using System.Collections;
using System.IO;
using BossAI.Boss;
using BossAI.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private BossController boss;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private Button gameOverReplayButton;
    [SerializeField] private Button gameOverMenuButton;
    [SerializeField] private Button winReplayButton;
    [SerializeField] private Button winMenuButton;
    [SerializeField] private float inputLock = 0.5f;

    private static CombatRecord combatRecord;
    public static float? SessionScore => combatRecord?.SessionScore;
    private static string sessionLogPath;

    private CanvasGroup panelGroup;
    private CanvasGroup winGroup;
    private bool gameOver;
    private bool victory;
    private float timer;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (boss == null)
            boss = FindFirstObjectByType<BossController>();

        panelGroup = PreparePanel(gameOverPanel, false);
        winGroup = PreparePanel(winPanel, false);

        if (!StartMenu.SkipMenuOnce || combatRecord == null)
        {
            if (combatRecord != null)
                combatRecord.Detach();

            combatRecord = new CombatRecord();
            BeginSessionLog();
        }

        combatRecord.Attach();

        if (gameOverReplayButton != null)
            gameOverReplayButton.onClick.AddListener(Restart);

        if (gameOverMenuButton != null)
            gameOverMenuButton.onClick.AddListener(GoToMenu);

        if (winReplayButton != null)
            winReplayButton.onClick.AddListener(Restart);

        if (winMenuButton != null)
            winMenuButton.onClick.AddListener(GoToMenu);

        Debug.Log("[GameManager] player=" + (playerHealth != null) +
                  " boss=" + (boss != null) +
                  " panel=" + (gameOverPanel != null) +
                  " win=" + (winPanel != null));
    }

    private static CanvasGroup PreparePanel(GameObject panel, bool visible)
    {
        if (panel == null)
            return null;

        CanvasGroup group = panel.GetComponent<CanvasGroup>();

        if (group == null)
            group = panel.AddComponent<CanvasGroup>();

        group.alpha = visible ? 1f : 0f;
        group.interactable = false;
        group.blocksRaycasts = visible;

        return group;
    }

    private void Update()
    {
        bool inCombat =
            boss != null &&
            boss.HasAggro &&
            boss.SeesTarget &&
            !boss.IsDormant &&
            !boss.IsDead &&
            !gameOver &&
            !victory &&
            playerHealth != null &&
            !playerHealth.IsDead;

        EventBus.Publish(new CombatTickEvent
        {
            time = Time.time,
            deltaTime = Time.deltaTime,
            inCombat = inCombat
        });

        if (!gameOver && !victory)
        {
            if (playerHealth != null && playerHealth.IsDead)
            {
                TriggerGameOver();
                return;
            }

            if (boss != null && boss.IsDead)
            {
                TriggerVictory();
                return;
            }

            return;
        }

        if (timer > 0f)
        {
            timer -= Time.unscaledDeltaTime;

            if (timer <= 0f)
                EnableInput();
        }
    }

    private void EnableInput()
    {
        if (gameOver && panelGroup != null)
        {
            panelGroup.interactable = true;
            panelGroup.blocksRaycasts = true;
        }

        if (victory && winGroup != null)
        {
            winGroup.interactable = true;
            winGroup.blocksRaycasts = true;
        }
    }

    private void TriggerGameOver()
    {
        gameOver = true;
        timer = inputLock;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("[GameManager] Game over");

        EventBus.Publish(new BossFightEndedEvent
        {
            time = Time.time,
            victory = false
        });

        LogLastRound();

        if (boss != null)
            boss.StopForGameOver();

        if (panelGroup != null)
            panelGroup.alpha = 1f;
    }

    private void TriggerVictory()
    {
        victory = true;
        timer = inputLock;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("[GameManager] Victory");

        EventBus.Publish(new BossFightEndedEvent
        {
            time = Time.time,
            victory = true
        });

        LogLastRound();

        if (winGroup != null)
            winGroup.alpha = 1f;
    }

    private void LogLastRound()
    {
        if (combatRecord == null || !combatRecord.HasRound)
            return;

        RoundStats stats = combatRecord.LastRound;
        string ema = combatRecord.SessionScore?.ToString("F4") ?? "pending";

        string line =
            "[CombatRecord] round=" + combatRecord.RoundCount +
            " victory=" + stats.victory +
            " attempts=" + stats.attackAttempts +
            " hits=" + stats.attackHits +
            " dodges=" + stats.dodges +
            " successfulDodges=" + stats.successfulDodges +
            " spatialDodges=" + stats.spatialDodges +
            " skills=" + stats.skillUses +
            " effectiveSkills=" + stats.effectiveSkills +
            " parry=" + stats.parrySuccesses +
            " vulnHits=" + stats.vulnerableHits +
            " duration=" + stats.duration.ToString("F2") +
            " combatTime=" + stats.combatTime.ToString("F2") +
            " bossHpLost=" + stats.bossHpLostRatio.ToString("F2") +
            " maxPhase=" + stats.maxPhase +
            " usedUltimate=" + stats.usedUltimate +
            " engaged=" + stats.engaged +
            " roundScore=" + (stats.engaged
                ? PlayerSkillModel.ComputeRoundScore(stats).ToString("F4")
                : "skipped") +
            " ema=" + ema;

        if (boss != null)
            line += " tier=" + boss.ActiveTier + " tierSource=" + boss.TierSource +
                    " emaBefore=" + (boss.ScoreAtStart?.ToString("F4") ?? "none");

        Debug.Log(line);
        AppendSessionLine(line);
    }

    private static void BeginSessionLog()
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            sessionLogPath = null;
            return;
        }

        try
        {
            string baseDir = Application.isEditor
                ? Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "CombatSessions")
                : Path.Combine(Application.persistentDataPath, "CombatSessions");

            Directory.CreateDirectory(baseDir);

            string fileName = "combat_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
            sessionLogPath = Path.Combine(baseDir, fileName);

            File.WriteAllText(
                sessionLogPath,
                "# CombatSession " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine);

            Debug.Log("[CombatRecord] session file: " + sessionLogPath);
        }
        catch (Exception ex)
        {
            sessionLogPath = null;
            Debug.LogWarning("[CombatRecord] session log failed: " + ex.Message);
        }
    }

    private static void AppendSessionLine(string line)
    {
        if (string.IsNullOrEmpty(sessionLogPath))
            return;

        try
        {
            File.AppendAllText(sessionLogPath, line + Environment.NewLine);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[CombatRecord] session log failed: " + ex.Message);
            sessionLogPath = null;
        }
    }

    private void Restart()
    {
        StartMenu.SkipMenuOnce = true;
        ReloadScene();
    }

    private void GoToMenu()
    {
        StartMenu.SkipMenuOnce = false;
        ReloadScene();
    }

    private void ReloadScene()
    {
#if UNITY_EDITOR
        UnityEditor.Selection.activeObject = null;

        if (UnityEditor.ActiveEditorTracker.sharedTracker.isLocked)
            UnityEditor.ActiveEditorTracker.sharedTracker.isLocked = false;

        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();

        StartCoroutine(ReloadNextFrame());
#else
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
#endif
    }

#if UNITY_EDITOR
    private IEnumerator ReloadNextFrame()
    {
        yield return null;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
#endif
}
