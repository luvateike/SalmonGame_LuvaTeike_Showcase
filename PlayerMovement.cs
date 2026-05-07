using UnityEngine;
using UnityEngine.InputSystem;
using Toolbox;
using System;

public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] public Rigidbody rb;
    [SerializeField] private Collider fishBodyCollider;
    [SerializeField] private PlayerStamina stamina;
    [SerializeField] private PlayerCollisionHandler collisionHandler;

    [Header("Movement")]
    [SerializeField] private float swimSpeed = 8f;
    [SerializeField] private float backwardSpeed = 3f;
    [SerializeField] private float moveInputResponseSpeed = 4f;
    [SerializeField] private float maxPitch = 60f;
    [SerializeField] private float mouseSensitivity = 0.1f;

    [Header("Gravity")]
    [SerializeField] private float waterGravity = 0.05f;
    [SerializeField] private float fallGravity = 10f;
    [SerializeField] private float gravityChangeSpeed = 4f;

    [Header("Water Switching")]
    [SerializeField] private float lowerWaterBias = 0.35f;
    [SerializeField] private float oldWaterForgetDepth = 0.5f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 16f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashStaminaCost = 30f;
    [SerializeField] private float minDashInterval = 0.08f;

    [Header("Waterfall Jump")]
    [SerializeField] private float waterfallJumpForwardSpeed = 10f;
    [SerializeField] private float waterfallJumpUpSpeed = 13f;
    [SerializeField] private float waterfallJumpDuration = 0.22f;
    [SerializeField] private float waterfallJumpStaminaCost = 40f;
    [SerializeField] private float minWaterfallJumpInterval = 0.08f;

    [Header("Waterfall Falling")]
    [SerializeField] private float waterfallDownwardSpeed = 8f;

    private float yaw;
    private float pitch;
    private float moveInput;
    private float lerpedMoveInput;
    private float currentGravity;

    private bool dashPressed;
    private bool jumpPressed;

    private float dashTimer;
    private float dashIntervalTimer;
    private float waterfallJumpTimer;
    private float waterfallJumpIntervalTimer;

    private WaterVolume currentWaterVolume;

    public bool isUnderwater;
    public bool inWaterfall;

    public bool IsMoving => Mathf.Abs(lerpedMoveInput) > 0.1f || dashTimer > 0f;
    public bool IsJumping => waterfallJumpTimer > 0f;
    public WaterVolume CurrentWaterVolume => currentWaterVolume;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody>();

        if (fishBodyCollider == null)
            fishBodyCollider = GetComponentInChildren<Collider>();

        if (stamina == null)
            stamina = GetComponent<PlayerStamina>();

        if (collisionHandler == null)
            collisionHandler = GetComponent<PlayerCollisionHandler>();
    }

    private void Start()
    {
        yaw = transform.eulerAngles.y;
        pitch = transform.eulerAngles.x;

        if (pitch > 180f)
            pitch -= 360f;

        currentGravity = waterGravity;

        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        moveInput = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) moveInput = 1f;
            if (Keyboard.current.sKey.isPressed) moveInput = -1f;

            dashPressed = Keyboard.current.leftShiftKey.wasPressedThisFrame;
            jumpPressed = Keyboard.current.spaceKey.isPressed;
        }

        Vector2 mouseDelta = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;

        yaw += mouseDelta.x * mouseSensitivity;
        pitch -= mouseDelta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
    }

    private void FixedUpdate()
    {
        UpdateTimers();
        UpdateCurrentWaterVolume();

        isUnderwater = currentWaterVolume != null || inWaterfall;

        DashIfPressed();
        JumpIfPressedInWaterfall();

        float targetGravity = isUnderwater ? waterGravity : fallGravity;
        currentGravity = Mathf.Lerp(currentGravity, targetGravity, gravityChangeSpeed * Time.fixedDeltaTime);

        rb.MoveRotation(Quaternion.Euler(pitch, yaw, 0f));

        lerpedMoveInput = Mathf.Lerp(lerpedMoveInput, moveInput, moveInputResponseSpeed * Time.fixedDeltaTime);

        float speed = lerpedMoveInput >= 0f ? swimSpeed : backwardSpeed;

        if (stamina != null && stamina.HasLowStamina)
            speed *= stamina.LowStaminaSpeedMultiplier;

        Vector3 moveDelta = GetSwimMovement(speed);
        Vector3 gravityDelta = Vector3.down * currentGravity * Time.fixedDeltaTime;
        Vector3 dashDelta = GetDashMovement();
        Vector3 jumpDelta = GetJumpMovement();
        Vector3 waterfallFallDelta = GetWaterfallPullDown();

        Vector3 targetPosition = rb.position + moveDelta + gravityDelta + dashDelta + jumpDelta + waterfallFallDelta;

        if (collisionHandler != null)
            targetPosition = collisionHandler.ApplyLimits(rb.position, targetPosition, currentWaterVolume, inWaterfall);

        rb.MovePosition(targetPosition);

        if (stamina != null)
            stamina.UpdateRegen(dashTimer > 0f || waterfallJumpTimer > 0f);
    }

    private void UpdateTimers()
    {
        if (dashTimer > 0f) dashTimer -= Time.fixedDeltaTime;
        if (dashIntervalTimer > 0f) dashIntervalTimer -= Time.fixedDeltaTime;
        if (waterfallJumpTimer > 0f) waterfallJumpTimer -= Time.fixedDeltaTime;
        if (waterfallJumpIntervalTimer > 0f) waterfallJumpIntervalTimer -= Time.fixedDeltaTime;
    }

    private void DashIfPressed()
    {
        if (!dashPressed) return;
        if (!isUnderwater && !inWaterfall) return;
        if (dashIntervalTimer > 0f) return;
        if (stamina != null && !stamina.HasEnoughStamina(dashStaminaCost)) return;

        stamina?.ChangeStamina(-dashStaminaCost);

        dashTimer = dashDuration;
        dashIntervalTimer = minDashInterval;
    }

    private void JumpIfPressedInWaterfall()
    {
        if (!jumpPressed) return;
        if (!inWaterfall) return;
        if (waterfallJumpIntervalTimer > 0f) return;
        if (stamina != null && !stamina.HasEnoughStamina(waterfallJumpStaminaCost)) return;

        stamina?.ChangeStamina(-waterfallJumpStaminaCost);

        waterfallJumpTimer = waterfallJumpDuration;
        waterfallJumpIntervalTimer = minWaterfallJumpInterval;
    }

    private Vector3 GetSwimMovement(float speed)
    {
        Vector3 swim = transform.forward * lerpedMoveInput * speed * Time.fixedDeltaTime;

        if (inWaterfall && waterfallJumpTimer <= 0f && swim.y > 0f)
            swim.y = 0f;

        return swim;
    }

    private Vector3 GetDashMovement()
    {
        if (dashTimer <= 0f) return Vector3.zero;

        Vector3 dash = transform.forward * dashSpeed * Time.fixedDeltaTime;

        if (inWaterfall && waterfallJumpTimer <= 0f && dash.y > 0f)
            dash.y = 0f;

        return dash;
    }

    private Vector3 GetJumpMovement()
    {
        if (waterfallJumpTimer <= 0f) return Vector3.zero;

        return (transform.forward * waterfallJumpForwardSpeed + Vector3.up * waterfallJumpUpSpeed) * Time.fixedDeltaTime;
    }

    private Vector3 GetWaterfallPullDown()
    {
        if (!inWaterfall || waterfallJumpTimer > 0f) return Vector3.zero;

        return Vector3.down * waterfallDownwardSpeed * Time.fixedDeltaTime;
    }

    public void DrainStaminaFromCurrent(float amount)
    {
        stamina?.DrainStaminaFromCurrent(amount);
    }

    public bool IsSwimmingAgainstCurrent(Vector3 currentDirection)
    {
        if (!isUnderwater) return false;
        if (moveInput <= 0.1f) return false;
        if (currentDirection.sqrMagnitude <= 0.0001f) return false;

        return Vector3.Dot(transform.forward.normalized, currentDirection.normalized) < 0f;
    }

    public float GetCurrentStaminaDrain(float strength)
    {
        if (stamina == null) return 0f;
        return stamina.GetCurrentStaminaDrain(strength);
    }

    private void UpdateCurrentWaterVolume()
    {
        if (inWaterfall)
        {
            currentWaterVolume = null;
            return;
        }

        Bounds fishBounds = fishBodyCollider.bounds;
        float fishY = fishBounds.center.y;

        WaterVolume bestVolume = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < WaterVolume.ActiveVolumes.Count; i++)
        {
            WaterVolume volume = WaterVolume.ActiveVolumes[i];

            if (volume == null || volume.VolumeCollider == null)
                continue;

            if (!IsInsideVolume(volume))
                continue;

            float score = Mathf.Abs(volume.SurfaceY - fishY);

            if (rb.linearVelocity.y < -0.05f && volume.SurfaceY < fishY)
                score -= lowerWaterBias;

            if (score < bestScore)
            {
                bestScore = score;
                bestVolume = volume;
            }
        }

        if (currentWaterVolume != null && bestVolume == null)
        {
            if (fishY < currentWaterVolume.SurfaceY - oldWaterForgetDepth)
                currentWaterVolume = null;
        }
        else
        {
            currentWaterVolume = bestVolume;
        }
    }

    private bool IsInsideVolume(WaterVolume volume)
    {
        Collider volumeCollider = volume.VolumeCollider;

        if (volumeCollider == null || fishBodyCollider == null)
            return false;

        return Physics.ComputePenetration(
            fishBodyCollider,
            fishBodyCollider.transform.position,
            fishBodyCollider.transform.rotation,
            volumeCollider,
            volumeCollider.transform.position,
            volumeCollider.transform.rotation,
            out _,
            out _
        );
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Waterfall"))
        {
            inWaterfall = true;
            currentWaterVolume = null;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Waterfall"))
        {
            inWaterfall = false;
            currentWaterVolume = null;
        }
    }
}