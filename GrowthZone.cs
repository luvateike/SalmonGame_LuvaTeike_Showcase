using UnityEngine;

public class GrowthZone : MonoBehaviour
{
    [SerializeField] private bool disableAfterUse = true;

    private bool used;

    private void OnTriggerEnter(Collider other)
    {
        if (used) return;

        FishGrowth growth = other.GetComponentInParent<FishGrowth>();

        if (growth == null) return;

        used = true;
        growth.Grow();

        if (disableAfterUse)
            gameObject.SetActive(false);
    }
}
