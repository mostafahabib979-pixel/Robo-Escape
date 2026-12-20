using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager instance;

    [Header("HUD Elements")]
    public Image[] heartImages;
    public Sprite heartFullSprite;
    public Sprite heartEmptySprite;
    public Text batteryText;

    [Header("Pause Menu")]
    public GameObject pausePanel;

    private void Awake()
    {
        instance = this;
    }

    public void UpdateHearts(int currentHealth)
    {
        if (heartImages == null) return;

        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] == null) continue;
            heartImages[i].sprite = (i < currentHealth) ? heartFullSprite : heartEmptySprite;
        }
    }

    public void UpdateBatteries(int collected, int total)
    {
        if (batteryText != null)
        {
            batteryText.text = collected + " / " + total;
        }
    }

    public void SetPauseMenu(bool isPaused)
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(isPaused);
        }
    }
}
