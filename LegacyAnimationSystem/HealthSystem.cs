using UnityEngine;
using System;

public class HealthSystem : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;

    public Action<float, string, float> OnDamageTaken;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float damage, string hitType, float hitstun)
    {
        currentHealth = Mathf.Max(0, currentHealth - damage);
        OnDamageTaken?.Invoke(damage, hitType, hitstun);
        Debug.Log($"{gameObject.name} took {damage} damage ({hitType}). Health: {currentHealth}");
        
        if (currentHealth <= 0)
        {
            Debug.Log($"{gameObject.name} defeated!");
            gameObject.SetActive(false);
        }
    }

    public float GetHealth() => currentHealth;
    public float GetMaxHealth() => maxHealth;
}