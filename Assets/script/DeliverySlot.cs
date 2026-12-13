using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class DeliverySlot : MonoBehaviour
{
    public Rigidbody cubePiece;
    public BranchStartTrigger branchTrigger;

    private bool delivered;
    public bool IsDelivered => delivered;
    private BoxCollider slotCollider;

    private void Awake()
    {
        slotCollider = GetComponent<BoxCollider>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryDeliver(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        // Handle a cube released while already touching the slot.
        TryDeliver(collision);
    }

    private void TryDeliver(Collision collision)
    {
        if (delivered || cubePiece == null || collision.rigidbody != cubePiece)
            return;

        if (cubePiece.isKinematic)
            return;

        // Check the deadline before snapping the cube or giving credit.
        if (branchTrigger == null || !branchTrigger.CanAcceptDelivery)
            return;

        float slotTop = slotCollider.bounds.max.y;
        bool touchingTop = false;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);

            if (contact.point.y >= slotTop - 0.03f &&
                Mathf.Abs(contact.normal.y) > 0.7f)
            {
                touchingTop = true;
                break;
            }
        }

        if (!touchingTop)
            return;

        delivered = true;

        Bounds cubeBounds = collision.collider.bounds;
        Vector3 slotCenter = slotCollider.bounds.center;
        Vector3 snapOffset = new Vector3(
            slotCenter.x - cubeBounds.center.x,
            slotTop - cubeBounds.min.y,
            slotCenter.z - cubeBounds.center.z
        );

        cubePiece.isKinematic = true;
        cubePiece.position += snapOffset;
        cubePiece.detectCollisions = false;

        branchTrigger.StopCountdown();
        Debug.Log($"{gameObject.name}: cube delivered");
    }
}