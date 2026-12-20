using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;
    public static string lastLevelName = "Level1";

    [Header("Level Settings")]
    public string nextLevelName = "Level2";
    public int maxHealth = 3;
    public float hurtCooldown = 1.0f;

    [Header("Scene References")]
    public ExitPortal exitPortal;
    public PlayerController player;

    [HideInInspector]
    public bool isPaused = false;

    private int currentHealth;
    private int totalBatteries;
    private int collectedBatteries;
    private float nextHurtTime;

    private void Awake()
    {
        instance = this;
        lastLevelName = SceneManager.GetActiveScene().name;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        isPaused = false;
        currentHealth = maxHealth;

        Collectible[] batteries = FindObjectsOfType<Collectible>();
        totalBatteries = batteries.Length;
        collectedBatteries = 0;

        if (UIManager.instance != null)
        {
            UIManager.instance.UpdateHearts(currentHealth);
            UIManager.instance.UpdateBatteries(collectedBatteries, totalBatteries);
            UIManager.instance.SetPauseMenu(false);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }

    public void CollectBattery()
    {
        collectedBatteries++;

        if (UIManager.instance != null)
        {
            UIManager.instance.UpdateBatteries(collectedBatteries, totalBatteries);
        }

        if (collectedBatteries >= totalBatteries && exitPortal != null)
        {
            exitPortal.UnlockPortal();
            if (AudioManager.instance != null)
            {
                AudioManager.instance.PlayPortalOpen();
            }
        }
    }

    public void TakeDamage(int amount)
    {
        if (Time.time < nextHurtTime || currentHealth <= 0) return;

        nextHurtTime = Time.time + hurtCooldown;
        currentHealth = Mathf.Max(0, currentHealth - amount);

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayHurt();
        }

        if (UIManager.instance != null)
        {
            UIManager.instance.UpdateHearts(currentHealth);
        }

        if (player != null)
        {
            player.PlayHurtFeedback();
        }

        if (currentHealth <= 0)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("LoseScreen");
        }
    }

    public void CompleteLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextLevelName);
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;

        if (UIManager.instance != null)
        {
            UIManager.instance.SetPauseMenu(isPaused);
        }
    }

    public void RestartLevel()
    {
        if (AudioManager.instance != null) AudioManager.instance.PlayClick();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadMainMenu()
    {
        if (AudioManager.instance != null) AudioManager.instance.PlayClick();
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
