using UnityEngine;
using UnityEngine.Events;

public class LayerExit : MonoBehaviour
{
    [HideInInspector] public Vector3 destination;

    [HideInInspector] public bool teleport = true;

    // Fires when the player walks in, before any teleport
    public UnityEvent onEntered = new UnityEvent();

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("LayerExit: touched by '" + other.name + "' (tag: " + other.tag + ", layer: " + LayerMask.LayerToName(other.gameObject.layer) + ")");

        if (!other.CompareTag("Player"))
        {
            Debug.Log("LayerExit: ignored, it isn't tagged 'Player'.");
            return;
        }

        onEntered.Invoke();

        if (!teleport)
        {
            Debug.Log("LayerExit: not teleporting (this door starts the next run instead).");
            return;
        }

        Debug.Log("LayerExit: teleporting player to " + destination);

        CharacterController cc = other.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        other.transform.position = destination;

        if (cc != null) cc.enabled = true;
    }
}
