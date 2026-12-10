using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private Transform movementCamera;

    private CharacterController controller;
    private float verticalVelocity;
    private Vector2 movementInput;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        Vector2 input = movementInput;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed) input.y -= 1f;
            if (Keyboard.current.aKey.isPressed) input.x -= 1f;
            if (Keyboard.current.dKey.isPressed) input.x += 1f;
        }

        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 right = Vector3.right;
        Vector3 forward = Vector3.forward;
        if (movementCamera != null)
        {
            Vector3 cameraRight = Vector3.ProjectOnPlane(movementCamera.right, Vector3.up);
            if (cameraRight.sqrMagnitude > 0.001f)
            {
                right = cameraRight.normalized;
                forward = Vector3.Cross(right, Vector3.up);
            }
        }

        Vector3 direction = right * input.x + forward * input.y;

        ApplyGravity();

        Vector3 movement = direction * moveSpeed;
        movement.y = verticalVelocity;

        controller.Move(movement * Time.deltaTime);
    }

    public float MoveSpeed => moveSpeed;

    public void IncreaseMoveSpeed(float amount)
    {
        if (amount <= 0f)
            return;

        moveSpeed += amount;
    }

    public void SetMovementInput(Vector2 input)
    {
        movementInput = input;
    }

    private void ApplyGravity()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;
    }
}
