using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement; // Required for restarting or loading scenes

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [Tooltip("The maximum health the player starts with.")]
    public int baseMaxHealth = 10;
    [HideInInspector]
    public int maxHealth; // Calculated dynamically
    public int currentHealth; // Tracks the player's health during gameplay

    [Header("UI References")]
    [Tooltip("Drag the Game Over Panel UI object here in the Inspector.")]
    public GameObject gameOverPanel;

    [Header("Death")]
    [Tooltip("Exact name of your start screen scene.")]
    public string startSceneName = "StartScreen";
    [Tooltip("Seconds between dying and going to the start screen.")]
    public float delay = 2f;
    [Tooltip("Fires as soon as the player dies.")]
    public UnityEvent onDeath = new UnityEvent();

    private bool isDead;

    void Start()
    {
        // Calculate max health: Base health + any meta-upgrades bought in GameManager
        maxHealth = baseMaxHealth;
        if (GameManager.Instance != null)
        {
            maxHealth += GameManager.Instance.extraMaxHealthPurchased;
        }

        // Set current health to the new total max health on spawn
        currentHealth = maxHealth;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    // Catches deaths from scripts that lower currentHealth directly instead of calling TakeDamage
    void Update()
    {
        if (currentHealth <= 0)
        {
            GameOver();
        }
    }

    // Call this function whenever the player takes damage
    public void TakeDamage(int amount)
    {
        // Subtract the damage amount from current health
        currentHealth -= amount;
        Debug.Log("Player took damage! Current Health: " + currentHealth);

        // Check if health has dropped to zero or below
        if (currentHealth <= 0)
        {
            GameOver();
        }
    }

    // Heal a flat amount of health (e.g., pass 10 for 10 HP). Never goes above max health.
    public void Heal(int amount)
    {
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);

        Debug.Log($"Healed {amount} HP! Current Health: {currentHealth}/{maxHealth}");
    }

    // Heal by a percentage of max health (e.g., pass 0.25f for 25%)
    public void HealPercent(float percentage)
    {
        Heal(Mathf.RoundToInt(maxHealth * percentage));
    }

    // Handles what happens when the player dies
    void GameOver()
    {
        // Only runs once, even if several hits land together
        if (isDead) return;
        isDead = true;

        // Show the Game Over UI panel if it's assigned
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        // Pause the game time so enemies and traps stop moving
        Time.timeScale = 0f;

        onDeath.Invoke();

        if (!Application.CanStreamedLevelBeLoaded(startSceneName))
        {
            Debug.LogError("PlayerHealth: can't load scene '" + startSceneName + "'. Check the spelling and add it to the Scene List in your build settings.", this);
            return;
        }

        Debug.Log("PlayerHealth: game over, loading '" + startSceneName + "' in " + delay + " seconds.");

        // The countdown runs on its own object, so it still finishes if the player is disabled or destroyed
        DeathTimer timer = new GameObject("Death Timer").AddComponent<DeathTimer>();
        timer.StartCoroutine(timer.LoadAfter(startSceneName, delay));
    }

    // Linked to the Restart button in your UI to reset the game
    public void RestartGame()
    {
        // Unpause the game time before reloading the scene
        Time.timeScale = 1f;

        // Reloads the currently active scene from the beginning
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private class DeathTimer : MonoBehaviour
    {
        public IEnumerator LoadAfter(string sceneName, float seconds)
        {
            // Real time, so this still works while the game is paused
            yield return new WaitForSecondsRealtime(seconds);

            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }
}
