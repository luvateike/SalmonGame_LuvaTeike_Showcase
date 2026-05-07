using System.Collections.Generic;
using UnityEngine;

public class WaterVolume : MonoBehaviour
{
    public static readonly List<WaterVolume> ActiveVolumes = new List<WaterVolume>();

    [Header("References")]
    [SerializeField] private Collider volumeCollider;

    [Header("Surface")]
    [SerializeField] private float surfaceY = 0f;

    public float SurfaceY => surfaceY;
    public Collider VolumeCollider => volumeCollider;

    private void Awake()
    {
        if (volumeCollider == null)
            volumeCollider = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        if (!ActiveVolumes.Contains(this))
            ActiveVolumes.Add(this);
    }

    private void OnDisable()
    {
        ActiveVolumes.Remove(this);
    }
}
