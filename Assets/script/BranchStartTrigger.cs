using System.Collections;
using UnityEngine;

public class BranchStartTrigger : MonoBehaviour
{
    [SerializeField] private GameObject door;

    private const float DeliveryWindowSeconds = 40f;
    private const float DoorOpeningSeconds = 0.8f;

    private Transform slidingPanel;
    private bool opened;
    private int branchNumber;
    private bool countdownActive;
    private float countdownEndsAt;

    public bool CanAcceptDelivery =>
        countdownActive && Time.time < countdownEndsAt;

    private void Start()
    {
        var route = GetComponentInParent<TurnRoomLayout>();
        branchNumber = route ? route.Number : 1;
        if (door == null)
        {
            Debug.LogError("Assign Branch 1 Door to the Door field.", this);
            return;
        }

        MeshRenderer wallRenderer = door.GetComponent<MeshRenderer>();
        BoxCollider wallCollider = door.GetComponent<BoxCollider>();

        if (wallRenderer == null || wallCollider == null)
        {
            Debug.LogError("The door needs a Mesh Renderer and a Box Collider.", door);
            return;
        }

        // Choose the doorway position once per playthrough.
        // Half of the 4-unit wall gives a 2-unit-wide opening.
        float openingStart = -0.25f;
        float openingEnd = openingStart + 0.5f;
        Material material = wallRenderer.sharedMaterial;

        MakePanel("Left Wall", -0.5f, openingStart, material);
        slidingPanel = MakePanel("Sliding Door", openingStart, openingEnd, material);
        MakePanel("Right Wall", openingEnd, 0.5f, material);

        wallRenderer.enabled = false;
        wallCollider.enabled = false;
    }

    private Transform MakePanel(string panelName, float start, float end, Material material)
    {
        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = panelName;
        panel.layer = door.layer;
        panel.transform.SetParent(door.transform, false);
        panel.transform.localPosition = new Vector3(0f, 0f, (start + end) / 2f);
        panel.transform.localScale = new Vector3(1f, 1f, end - start);
        panel.GetComponent<MeshRenderer>().sharedMaterial = material;
        return panel.transform;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (opened || slidingPanel == null)
            return;

        if (other.GetComponentInParent<CharacterController>() == null)
            return;

        opened = true;
        countdownEndsAt = Time.time + DeliveryWindowSeconds;
        countdownActive = true;
        StartCoroutine(RaiseDoor());
    }

    private IEnumerator RaiseDoor()
    {
        Vector3 target = slidingPanel.localPosition + Vector3.up;

        while (slidingPanel.localPosition != target)
        {
            slidingPanel.localPosition = Vector3.MoveTowards(
                slidingPanel.localPosition,
                target,
                Time.deltaTime / DoorOpeningSeconds
            );

            yield return null;
        }
    }

    public void StopCountdown()
    {
        countdownActive = false;
    }

    private void Update()
    {
        if (countdownActive && Time.time >= countdownEndsAt && DeliveryHatch.Run)
        {
            countdownActive = false;
            DeliveryHatch.Run.Timeout();
        }
    }

    private void OnGUI()
    {
        if (!countdownActive)
            return;

        int secondsLeft = Mathf.Max(0, Mathf.CeilToInt(countdownEndsAt - Time.time));
        if (DeliveryHatch.Run && DeliveryHatch.Run.Finished) return;
        float width = Mathf.Min(132f, (Screen.width - 40f) / 4);
        float x = 20 + (branchNumber - 1) * width;
        GUI.Box(new Rect(x, 20, width - 2, 32), $"B{branchNumber}   {secondsLeft}s");
    }
}