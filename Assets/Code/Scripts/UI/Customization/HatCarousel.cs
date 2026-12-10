using UnityEngine;

public class HatCarousel : MonoBehaviour
{
    [Header("Hat Prefabs")]
    [SerializeField] private GameObject[] hatPrefabs;

    [Header("Display Positions")]
    [SerializeField] private Transform leftPosition;
    [SerializeField] private Transform centerPosition;
    [SerializeField] private Transform rightPosition;

    [Header("Display Boxes")]
    [SerializeField] private BoxCollider leftBox;
    [SerializeField] private BoxCollider centerBox;
    [SerializeField] private BoxCollider rightBox;

    [Header("Preview")]
    [SerializeField] private Transform previewPosition;
    [SerializeField] private BoxCollider previewBox;

    [Header("Scale Settings")]
    [SerializeField, Range(0.1f, 1f)]
    private float boxFillPercentage = 0.85f;

    [Header("Selection")]
    [SerializeField] private int selectedIndex = 0;

    private GameObject[] displayedHats = new GameObject[3];
    private GameObject previewHat;

    private void Start()
    {
        Debug.Log("HatCarousel initialized");
        RefreshCarousel();
    }

    public void NextHat()
    {
        Debug.Log("Next button pressed");
        if (selectedIndex >= hatPrefabs.Length - 1)
            return;

        selectedIndex++;
        RefreshCarousel();
    }

    public void PreviousHat()
    {
        Debug.Log("Previous button pressed");
        if (selectedIndex <= 0)
            return;

        selectedIndex--;
        RefreshCarousel();
    }

    private void RefreshCarousel()
    {
        ClearDisplayedHats();

        DisplayHat(selectedIndex - 1, leftPosition, leftBox, 0);
        DisplayHat(selectedIndex, centerPosition, centerBox, 1);
        DisplayHat(selectedIndex + 1, rightPosition, rightBox, 2);

        RefreshPreview();
    }

    private void DisplayHat(int index, Transform position,
        BoxCollider displayBox, int slot)
    {
        if (index < 0 || index >= hatPrefabs.Length)
            return;

        if (hatPrefabs[index] == null ||
            position == null || displayBox == null)
            return;

        GameObject hat = Instantiate(
            hatPrefabs[index],
            position
        );

        hat.transform.localPosition = Vector3.zero;
        hat.transform.localRotation = Quaternion.identity;

        FitHatInBox(hat, displayBox);

        displayedHats[slot] = hat;
    }

    
    private void FitHatInBox(GameObject hat, BoxCollider box)
    {
        Renderer[] renderers = hat.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0 || box == null)
            return;

        // Get combined bounds before scaling
        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        // Get the available box dimensions
        Vector3 boxSize = box.bounds.size;

        // Get the original dimensions of the hat
        Vector3 hatSize = bounds.size;

        if (hatSize.x <= 0 || hatSize.y <= 0 || hatSize.z <= 0)
            return;

        // Calculate scale while preserving proportions
        float scaleFactor = Mathf.Min(
            boxSize.x / hatSize.x,
            boxSize.y / hatSize.y,
            boxSize.z / hatSize.z);

        scaleFactor *= boxFillPercentage;

        // Apply uniform scaling
        hat.transform.localScale = hat.transform.localScale * scaleFactor;

        // Recalculate bounds
        bounds = GetCombinedBounds(hat);

        // Center hat inside box
        Vector3 offset = box.bounds.center - bounds.center;

        hat.transform.position += offset;
    }


    private Bounds GetCombinedBounds(GameObject hat)
    {
        Renderer[] renderers = hat.GetComponentsInChildren<Renderer>();

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        return bounds;
    }

    private void RefreshPreview()
    {
        if (previewHat != null)
            Destroy(previewHat);

        if (previewPosition == null ||
            previewBox == null ||
            hatPrefabs[selectedIndex] == null)
            return;

        previewHat = Instantiate(
            hatPrefabs[selectedIndex],
            previewPosition
        );

        previewHat.transform.localPosition = Vector3.zero;
        previewHat.transform.localRotation = Quaternion.identity;

        FitHatInBox(previewHat, previewBox);
    }

    private void ClearDisplayedHats()
    {
        for (int i = 0; i < displayedHats.Length; i++)
        {
            if (displayedHats[i] != null)
            {
                Destroy(displayedHats[i]);
                displayedHats[i] = null;
            }
        }
    }

    public int GetSelectedHat()
    {
        return selectedIndex;
    }
}
