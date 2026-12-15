using System.Collections;
using BossAI.Boss;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private BossController boss;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private float inputLock = 0.5f;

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
            timer -= Time.deltaTime;
            return;
        }

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard.oKey.wasPressedThisFrame)
            Restart();
    }

    private void TriggerGameOver()
    {
        gameOver = true;
        timer = inputLock;

        Debug.Log("[GameManager] Game over");

        if (boss != null)
            boss.StopForGameOver();

        if (panelGroup != null)
        {
            panelGroup.alpha = 1f;
            panelGroup.blocksRaycasts = true;
        }
    }

    private void TriggerVictory()
    {
        victory = true;
        timer = inputLock;

        Debug.Log("[GameManager] Victory");

        if (winGroup != null)
        {
            winGroup.alpha = 1f;
            winGroup.blocksRaycasts = true;
        }
    }

    private void Restart()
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
