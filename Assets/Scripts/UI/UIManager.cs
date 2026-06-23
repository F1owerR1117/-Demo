using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Panels")]
    public GameObject successPanel;
    public GameObject failPanel;
    public Text toastText;

    [Header("HUD")]
    public Text roleCountText;
    public Text levelText;

    private Coroutine toastRoutine;

    void Awake()
    {
        Instance = this;
        HideAll();
    }

    void Update()
    {
        if (levelText != null && GameManager.Instance != null)
        {
            string sceneName = SceneManager.GetActiveScene().name;
            int idx = System.Array.IndexOf(GameManager.Instance.levelScenes, sceneName);
            levelText.text = "Level " + (idx >= 0 ? idx + 1 : 1);
        }

        if (roleCountText == null) return;
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.roleQueue == null) return;
        if (GameManager.Instance.roleQueue.Roles == null) return;

        int remaining = GameManager.Instance.roleQueue.Roles.Count;
        roleCountText.text = "Remaining: " + remaining.ToString();
    }

    void HideAll()
    {
        if (successPanel != null) successPanel.SetActive(false);
        if (failPanel != null) failPanel.SetActive(false);
        if (toastText != null) toastText.gameObject.SetActive(false);
    }

    public void ShowSuccess()
    {
        HideAll();
        if (successPanel != null) successPanel.SetActive(true);
    }

    public void ShowFail()
    {
        HideAll();
        if (failPanel != null) failPanel.SetActive(true);
    }

    public void ShowToast(string msg)
    {
        if (toastText == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(msg));
    }

    IEnumerator ToastRoutine(string msg)
    {
        toastText.text = msg;
        toastText.gameObject.SetActive(true);
        yield return new WaitForSeconds(2f);
        toastText.gameObject.SetActive(false);
    }

    public void OnNextLevel()
    {
        HideAll();
        GameManager gm = GameManager.Instance;
        string currentScene = SceneManager.GetActiveScene().name;

        int currentIndex = System.Array.IndexOf(gm.levelScenes, currentScene);
        int nextIndex = currentIndex + 1;

        if (nextIndex < gm.levelScenes.Length)
        {
            SceneManager.LoadScene(gm.levelScenes[nextIndex]);
        }
        else
        {
            SceneManager.LoadScene(gm.levelScenes[0]);
        }
    }

    public void OnRetry()
    {
        HideAll();
        GameManager.Instance.RetryLevel();
    }

    public void OnRefreshColors()
    {
        GameManager.Instance.ShuffleCarColors();
    }

    public void OnSortRoles()
    {
        // ShuffleColors not implemented in new RoleQueue
    }
}
