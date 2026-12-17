using UnityEngine;
using UnityEngine.UI;

public class StartMenu : MonoBehaviour
{
    public static bool SkipMenuOnce;

    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject guidePanel;
    [SerializeField] private Button playButton;
    [SerializeField] private Button guideButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button backButton;

    private bool menuOpen = true;

    private void Awake()
    {
        if (playButton != null)
            playButton.onClick.AddListener(Play);

        if (guideButton != null)
            guideButton.onClick.AddListener(OpenGuide);

        if (quitButton != null)
            quitButton.onClick.AddListener(Quit);

        if (backButton != null)
            backButton.onClick.AddListener(CloseGuide);
    }

    private void Start()
    {
        if (SkipMenuOnce)
        {
            SkipMenuOnce = false;
            Play();
            return;
        }

        menuOpen = true;
        Time.timeScale = 0f;

        if (mainMenu != null)
            mainMenu.SetActive(true);

        if (guidePanel != null)
            guidePanel.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (menuOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

    }

    private void Play()
    {
        menuOpen = false;

        if (mainMenu != null)
            mainMenu.SetActive(false);

        if (guidePanel != null)
            guidePanel.SetActive(false);

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OpenGuide()
    {
        if (guidePanel != null)
            guidePanel.SetActive(true);

        if (mainMenu != null)
            mainMenu.SetActive(false);
    }

    private void CloseGuide()
    {
        if (guidePanel != null)
            guidePanel.SetActive(false);

        if (mainMenu != null)
            mainMenu.SetActive(true);
    }

    private void Quit()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
