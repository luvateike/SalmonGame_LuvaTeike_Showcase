using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [SerializeField] private PlayerStamina stamina;
    [SerializeField] private PlayerHealth health;

    [SerializeField] private Slider staminaSlider;
    [SerializeField] private Slider healthSlider;

    private void Start()
    {
        staminaSlider.maxValue = stamina.MaxStamina;
        healthSlider.maxValue = health.MaxHealth;
    }

    private void Update()
    {
        staminaSlider.value = stamina.CurrentStamina;
        healthSlider.value = health.CurrentHealth;
    }
}
