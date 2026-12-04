using UnityEngine;
public class Interactable : MonoBehaviour
{
    public string message = "Press E";
    public float range = 3f;
    public int textSize = 40;

    private Transform player;
    private bool inRange;
    private bool is2D;
    private bool warned;

    void Start()
    {       
        is2D = GetComponentInChildren<SpriteRenderer>() != null;
    }

    void Update()
    {
        if (player == null)
        {
            inRange = false;
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null)
            {
                if (!warned && Time.timeSinceLevelLoad > 2f)
                {
                    Debug.LogWarning(name + ": no active object is tagged Player");
                    warned = true;
                }
                return;
            }
            player = found.transform;
        }

        float distance = is2D
            ? Vector2.Distance(player.position, transform.position)
            : Vector3.Distance(player.position, transform.position);

        bool nowInRange = distance <= range;
        if (nowInRange != inRange)
            Debug.Log(name + (nowInRange ? ": player in range" : ": player left range"));
        inRange = nowInRange;
    }

    void OnGUI()
    {
        if (!inRange) return;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.alignment = TextAnchor.MiddleCenter;
        style.fontStyle = FontStyle.Bold;
        // Scales with the screen height, based on 1080p
        style.fontSize = Mathf.RoundToInt(textSize * Screen.height / 1080f);
        style.normal.textColor = Color.white;

        // Lower middle of the screen
        Rect area = new Rect(0f, Screen.height * 0.65f, Screen.width, Screen.height * 0.15f);
        GUI.Label(area, message, style);
    }

    void OnDisable()
    {
        inRange = false;
    }

    // Shows the range in the Scene view when the entity is selected
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}