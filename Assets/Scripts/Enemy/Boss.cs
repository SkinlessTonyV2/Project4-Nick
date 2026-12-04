using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Boss : Hazard
{
    [Header("After Defeat")]
    [Tooltip("Exact name of the start screen scene.")]
    public string startSceneName = "Menu";

    [Tooltip("Seconds between the boss dying and loading the start screen.")]
    public float returnDelay = 3f;

    private bool defeated;

    public Boss()
    {
        speed = 5f;
        damage = 3;
        health = 100;
        coinsDropped = 5;

        healthPerRun = 0f;
        damagePerRun = 0f;

        isBoss = true;
    }

    // Takes the damage as normal, then starts the trip back to the start screen once health runs out
    public override void TakeDamage(int amount)
    {
        base.TakeDamage(amount);

        if (health <= 0 && !defeated)
        {
            defeated = true;
            ReturnToStartScreen();
        }
    }

    // Loads the start screen after a delay, using an object that outlives the boss
    void ReturnToStartScreen()
    {
        if (!Application.CanStreamedLevelBeLoaded(startSceneName))
        {
            Debug.LogError("Boss: can't load scene '" + startSceneName + "'. Check the spelling and add it to the Scene List in your build settings.", this);
            return;
        }

        ReturnTimer timer = new GameObject("Return Timer").AddComponent<ReturnTimer>();
        timer.StartCoroutine(timer.LoadAfter(startSceneName, returnDelay));
    }

    private class ReturnTimer : MonoBehaviour
    {
        public IEnumerator LoadAfter(string sceneName, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);

            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }
}
