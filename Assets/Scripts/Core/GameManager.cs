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
    [SerializeField] private float inputLock = 0.5f;

    private CanvasGroup panelGroup;
    private bool gameOver;
    private float timer;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (boss == null)
            boss = FindFirstObjectByType<BossController>();

        if (gameOverPanel != null)
        {
            panelGroup = gameOverPanel.GetComponent<CanvasGroup>();

            if (panelGroup == null)
                panelGroup = gameOverPanel.AddComponent<CanvasGroup>();

            panelGroup.alpha = 0f;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
        }

        Debug.Log("[GameManager] player=" + (playerHealth != null) +
                  " boss=" + (boss != null) +
                  " panel=" + (gameOverPanel != null));
    }

    private void Update()
    {
        if (!gameOver)
        {
            if (playerHealth != null && playerHealth.IsDead)
                TriggerGameOver();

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
