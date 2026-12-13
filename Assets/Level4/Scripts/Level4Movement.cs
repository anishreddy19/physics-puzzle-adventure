using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class Level4Movement : MonoBehaviour
{
    [SerializeField] private Transform viewCamera;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float mouseSensitivity = 2f;

    private CharacterController controller;
    private float pitch;
    private float verticalSpeed;
    public float GravityScale { get; set; } = 1f;

    public void SetCamera(Transform camera) => viewCamera = camera;
    public void ResetMotion()
    {
        verticalSpeed = 0;
        pitch = 0;
        viewCamera.localRotation = Quaternion.identity;
    }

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

        if (controller.isGrounded && Input.GetKeyDown(KeyCode.Space)) verticalSpeed = 5.3f;
        if (controller.isGrounded && verticalSpeed < 0f)
            verticalSpeed = -2f;

        verticalSpeed -= 9.81f * GravityScale * Time.deltaTime;
        Vector3 velocity = direction * moveSpeed + Vector3.up * verticalSpeed;
        controller.Move(velocity * Time.deltaTime);
    }
}
