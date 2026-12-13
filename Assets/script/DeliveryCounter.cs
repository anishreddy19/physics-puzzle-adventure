using UnityEngine;

public class DeliveryCounter : MonoBehaviour
{
    private const int TotalPieces = 4;
    private DeliverySlot[] slots;

    private void Start()
    {
        slots = FindObjectsByType<DeliverySlot>(FindObjectsSortMode.None);
    }

    private void OnGUI()
    {
        if (slots == null)
            return;

        int placed = 0;

        foreach (DeliverySlot slot in slots)
        {
            if (slot != null && slot.IsDelivered)
                placed++;
        }

        GUI.Box(new Rect(20, 60, 210, 32), $"{placed}/{TotalPieces} pieces placed");
    }
}