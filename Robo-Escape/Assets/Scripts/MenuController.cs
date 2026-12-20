using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
    public bool playWinSoundOnStart = false;
    public bool playLoseSoundOnStart = false;

    private void Start()
    {
        Time.timeScale = 1f;

        if (AudioManager.instance != null)
        {
            if (playWinSoundOnStart) AudioManager.instance.PlayWin();
            if (playLoseSoundOnStart) AudioManager.instance.PlayLose();
        }
    }

    public void StartGame()
    {
        if (AudioManager.instance != null) AudioManager.instance.PlayClick();
        SceneManager.LoadScene("Level1");
    }

    public void RetryLastLevel()
    {
        if (AudioManager.instance != null) AudioManager.instance.PlayClick();
        string levelToLoad = string.IsNullOrEmpty(GameManager.lastLevelName) ? "Level1" : GameManager.lastLevelName;
        SceneManager.LoadScene(levelToLoad);
    }

    public void LoadMainMenu()
    {
        if (AudioManager.instance != null) AudioManager.instance.PlayClick();
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame()
    {
        if (AudioManager.instance != null) AudioManager.instance.PlayClick();
        Application.Quit();
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
