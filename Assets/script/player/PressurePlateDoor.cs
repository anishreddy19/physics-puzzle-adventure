using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class PressurePlateDoor : MonoBehaviour
{
    [SerializeField] private Rigidbody pickupCube;
    [SerializeField] private GameObject door;

    private void OnTriggerEnter(Collider other)
    {
        if (pickupCube != null && other.attachedRigidbody == pickupCube && door != null)
            door.SetActive(false);
    }
}
