using UnityEngine;
using UnityEngine.InputSystem;

public class CursorLock : MonoBehaviour
{
    void Start()
    {
        LockCursor();
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus) LockCursor();
    }

    void Update()
    {
        // A click locks the cursor again if it was released, for example by pressing Esc in the editor
        if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            LockCursor();
        }
    }

    // Holds the cursor in the center of the screen and hides it
    void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Debug.Log("CursorLock: cursor locked.");
    }
}