using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerMovement movement;

    [Header("Swim Animation Speed")]
    [SerializeField] private float idleSwimSpeed = 0.15f;
    [SerializeField] private float movingSwimSpeed = 1f;
    [SerializeField] private float speedChangeSmoothness = 5f;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (movement == null)
            movement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        if (!animator || !movement) return;

        animator.SetBool("IsJumping", movement.IsJumping);

        float targetSpeed = movement.IsJumping
            ? 1f
            : (movement.IsMoving ? movingSwimSpeed : idleSwimSpeed);

        animator.speed = Mathf.Lerp(
            animator.speed,
            targetSpeed,
            speedChangeSmoothness * Time.deltaTime
        );
    }
}
