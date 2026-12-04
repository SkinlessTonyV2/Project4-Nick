using UnityEngine;
using UnityEngine.SceneManagement;

public class StartScreen : MonoBehaviour
{
    [Tooltip("Exact name of the scene that has your DungeonGenerator.")]
    public string gameSceneName = "SampleScene";

    private bool loading;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Starts a new game from the first environment, first floor
    public void StartGame()
    {
        if (loading) return;

        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError("StartScreen: can't load scene '" + gameSceneName + "'. Check the spelling and add it to the Scene List in your build settings.", this);
            return;
        }

        loading = true;
        DungeonGenerator.runCount = 0;
        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}