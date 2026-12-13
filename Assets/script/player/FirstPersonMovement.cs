using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class FirstPersonMovement : MonoBehaviour
{
    [SerializeField] private Transform viewCamera;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float mouseSensitivity = 2f;

    private CharacterController controller;
    private float pitch;
    private float verticalSpeed;

    public void ResetFall() => verticalSpeed = 0f;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (viewCamera == null)
        {
            Debug.LogError("Assign the child camera to View Camera.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        var run = DeliveryHatch.Run;
        if (run && run.Finished) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Input.GetMouseButtonDown(0))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            return;
        }

        float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;
        transform.Rotate(0f, mouseX, 0f);
        pitch = Mathf.Clamp(pitch - mouseY, -85f, 85f);
        viewCamera.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        float horizontal = Input.GetAxisRaw("Horizontal");
        float forward = Input.GetAxisRaw("Vertical");
        Vector3 direction = Vector3.ClampMagnitude(
            transform.right * horizontal + transform.forward * forward, 1f);

        // Keep the player grounded and let puzzle objects use their own gravity later.
        if (controller.isGrounded && verticalSpeed < 0f)
            verticalSpeed = -2f;

        float gravity = run ? run.Gravity : 9.81f;
        if (run && controller.isGrounded && Input.GetKeyDown(KeyCode.Space))
            verticalSpeed = Mathf.Sqrt(2f * gravity * run.Jump);
        verticalSpeed -= gravity * Time.deltaTime;
        Vector3 velocity = direction * moveSpeed * (run ? run.Speed : 1f) + Vector3.up * verticalSpeed;
        var flags = controller.Move(velocity * Time.deltaTime);
        if ((flags & CollisionFlags.Above) != 0) verticalSpeed = Mathf.Min(0, verticalSpeed);
    }
}
