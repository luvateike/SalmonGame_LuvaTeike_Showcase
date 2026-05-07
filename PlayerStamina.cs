using UnityEngine;

public class PlayerStamina : MonoBehaviour
{
    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaRegenPerSecond = 5f;
    [SerializeField] private float staminaDrainAgainstCurrentPerSecond = 8f;
    [SerializeField] private float lowStaminaThreshold = 25f;
    [SerializeField] private float lowStaminaSpeedMultiplier = 0.55f;
    [SerializeField] private float currentFightGraceDuration = 0.15f;

    private float currentFightGraceTimer;

    public float CurrentStamina { get; private set; }

    public float MaxStamina => maxStamina;
    public bool HasLowStamina => CurrentStamina <= lowStaminaThreshold;
    public float LowStaminaSpeedMultiplier => lowStaminaSpeedMultiplier;

    private void Start()
    {
        CurrentStamina = maxStamina;
    }

    private void FixedUpdate()
    {
        if (currentFightGraceTimer > 0f)
            currentFightGraceTimer -= Time.fixedDeltaTime;
    }

    public void UpdateRegen(bool usingBurst)
    {
        bool fightingCurrent = currentFightGraceTimer > 0f;

        if (!fightingCurrent && !usingBurst)
            ChangeStamina(staminaRegenPerSecond * Time.fixedDeltaTime);
    }

    public bool HasEnoughStamina(float amount)
    {
        return CurrentStamina >= amount;
    }

    public void ChangeStamina(float amount)
    {
        CurrentStamina = Mathf.Clamp(CurrentStamina + amount, 0f, maxStamina);
    }

    public void DrainStaminaFromCurrent(float amount)
    {
        if (amount <= 0f) return;

        ChangeStamina(-amount);
        currentFightGraceTimer = currentFightGraceDuration;
    }

    public float GetCurrentStaminaDrain(float strength)
    {
        return staminaDrainAgainstCurrentPerSecond * Mathf.Clamp(strength, 0.1f, 3f);
    }
}
