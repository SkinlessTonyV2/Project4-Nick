using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement References")]
    public Transform orientation;

    [Header("Movement Settings")]
    public float speed = 6f;
    public float gravity = -20f;

    private CharacterController controller;
    private float verticalVelocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        float moveX = 0f;
        float moveZ = 0f;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveX = -1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveX = 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveZ = -1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveZ = 1f;
        }

        Vector3 moveDir = (orientation.forward * moveZ + orientation.right * moveX).normalized;

        // Gravity
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        // One Move call with both horizontal and vertical movement
        Vector3 velocity = moveDir * speed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }
}
