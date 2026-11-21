using UnityEngine;

public sealed class CubePickup : MonoBehaviour
{
    [SerializeField] private Transform viewCamera;
    [SerializeField] private float reach = 3f;
    [SerializeField] private float holdDistance = 1.5f;

    private Rigidbody heldBody;
    private Vector3 previousPosition;
    private Quaternion previousRotation;

    private void Update()
    {
        if (viewCamera == null || Cursor.lockState != CursorLockMode.Locked)
            return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (heldBody == null)
                PickUp();
            else
                Drop();
        }
    }

    private void LateUpdate()
    {
        if (heldBody != null)
            heldBody.position = viewCamera.position + viewCamera.forward * holdDistance;
    }

    private void PickUp()
    {
        if (!Physics.Raycast(viewCamera.position, viewCamera.forward, out RaycastHit hit,
                reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return;

        Rigidbody body = hit.rigidbody;
        if (body == null || body.isKinematic || !body.TryGetComponent(out BoxCollider box))
            return;

        heldBody = body;
        previousPosition = body.position;
        previousRotation = body.rotation;
        body.isKinematic = true;
        body.detectCollisions = false;
    }

    private void Drop()
    {
        BoxCollider box = heldBody.GetComponent<BoxCollider>();
        Vector3 halfSize = Vector3.Scale(box.size * 0.5f, box.transform.lossyScale);
        Vector3 center = box.transform.TransformPoint(box.center);
        if (Physics.CheckBox(center, halfSize, box.transform.rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return;

        Release();
    }

    private void OnDisable()
    {
        if (heldBody == null)
            return;

        heldBody.position = previousPosition;
        heldBody.rotation = previousRotation;
        Release();
    }

    private void Release()
    {
        heldBody.detectCollisions = true;
        heldBody.isKinematic = false;
        heldBody.linearVelocity = Vector3.zero;
        heldBody.angularVelocity = Vector3.zero;
        heldBody = null;
    }
}
