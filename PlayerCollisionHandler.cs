using UnityEngine;

public class PlayerCollisionHandler : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Collider fishBodyCollider;

    [Header("Water Limits")]
    [SerializeField] private float allowedAboveSurface = 0.35f;

    [Header("Ground Limits")]
    [SerializeField] private float bottomPadding = 0.2f;
    [SerializeField] private float groundCheckHeight = 20f;
    [SerializeField] private LayerMask groundLayers;

    [Header("Wall Limits")]
    [SerializeField] private float wallCheckPadding = 0.05f;

    private void Awake()
    {
        if (fishBodyCollider == null)
            fishBodyCollider = GetComponentInChildren<Collider>();
    }

    public Vector3 ApplyLimits(Vector3 currentPosition, Vector3 targetPosition, WaterVolume currentWaterVolume, bool inWaterfall)
    {
        targetPosition = ApplyGroundLimit(targetPosition);
        targetPosition = ApplyWallLimit(currentPosition, targetPosition);
        targetPosition = ApplyWaterSurfaceLimit(targetPosition, currentWaterVolume, inWaterfall);

        return targetPosition;
    }

    private Vector3 ApplyGroundLimit(Vector3 targetPos)
    {
        Vector3 rayStart = targetPos + Vector3.up * groundCheckHeight;

        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, groundCheckHeight * 2f, groundLayers, QueryTriggerInteraction.Ignore))
        {
            float fishHalfHeight = fishBodyCollider.bounds.extents.y;
            float fishBottom = targetPos.y - fishHalfHeight;
            float minBottomY = hit.point.y + bottomPadding;

            if (fishBottom < minBottomY)
                targetPos.y += minBottomY - fishBottom;
        }

        return targetPos;
    }

    private Vector3 ApplyWallLimit(Vector3 currentPos, Vector3 targetPos)
    {
        CapsuleCollider capsule = fishBodyCollider as CapsuleCollider;
        if (capsule == null)
            return targetPos;

        Vector3 move = targetPos - currentPos;
        float moveDistance = move.magnitude;

        if (moveDistance <= 0.0001f)
            return targetPos;

        Vector3 moveDir = move.normalized;

        GetCapsuleWorldPoints(capsule, out Vector3 point1, out Vector3 point2, out float radius);

        if (Physics.CapsuleCast(
            point1,
            point2,
            radius,
            moveDir,
            out RaycastHit hit,
            moveDistance + wallCheckPadding,
            groundLayers,
            QueryTriggerInteraction.Ignore))
        {
            float allowedDistance = Mathf.Max(0f, hit.distance - wallCheckPadding);
            Vector3 safeMove = moveDir * allowedDistance;

            Vector3 remainingMove = move - safeMove;
            Vector3 slideMove = Vector3.ProjectOnPlane(remainingMove, hit.normal);

            targetPos = currentPos + safeMove;

            if (slideMove.sqrMagnitude > 0.0001f)
            {
                Vector3 slideDir = slideMove.normalized;
                float slideDistance = slideMove.magnitude;

                if (!Physics.CapsuleCast(
                    point1 + safeMove,
                    point2 + safeMove,
                    radius,
                    slideDir,
                    out RaycastHit slideHit,
                    slideDistance + wallCheckPadding,
                    groundLayers,
                    QueryTriggerInteraction.Ignore))
                {
                    targetPos += slideMove;
                }
                else
                {
                    float safeSlideDistance = Mathf.Max(0f, slideHit.distance - wallCheckPadding);
                    targetPos += slideDir * safeSlideDistance;
                }
            }
        }

        return targetPos;
    }

    private void GetCapsuleWorldPoints(CapsuleCollider capsule, out Vector3 point1, out Vector3 point2, out float radius)
    {
        Transform t = capsule.transform;
        Vector3 center = t.TransformPoint(capsule.center);
        Vector3 lossyScale = t.lossyScale;

        radius = capsule.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.z));
        float height = Mathf.Max(capsule.height * Mathf.Abs(lossyScale.y), radius * 2f);

        float cylinderHalfHeight = height * 0.5f - radius;
        Vector3 up = t.up * cylinderHalfHeight;

        point1 = center + up;
        point2 = center - up;
    }

    private Vector3 ApplyWaterSurfaceLimit(Vector3 targetPos, WaterVolume currentWaterVolume, bool inWaterfall)
    {
        if (currentWaterVolume == null || inWaterfall)
            return targetPos;

        float fishHalfHeight = fishBodyCollider.bounds.extents.y;
        float maxCenterY = currentWaterVolume.SurfaceY + allowedAboveSurface - fishHalfHeight;

        if (targetPos.y > maxCenterY)
            targetPos.y = maxCenterY;

        return targetPos;
    }
}
