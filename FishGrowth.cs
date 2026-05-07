using UnityEngine;

public class FishGrowth : MonoBehaviour
{
    [Header("Growth")]
    [SerializeField] private float growthAmount = 0.2f;
    [SerializeField] private float maxScale = 3f;
    [SerializeField] private float growthSpeed = 5f;

    private bool isGrowing;
    private Vector3 targetScale;

    private void Awake()
    {
        targetScale = transform.localScale;
    }

    private void Update()
    {
        if (!isGrowing) return;

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            growthSpeed * Time.deltaTime
        );

        if (Vector3.Distance(transform.localScale, targetScale) < 0.01f)
        {
            transform.localScale = targetScale;
            isGrowing = false;
        }
    }

    public void Grow()
    {
        float newScale = Mathf.Min(transform.localScale.x + growthAmount, maxScale);
        targetScale = Vector3.one * newScale;
        isGrowing = true;
    }
}
