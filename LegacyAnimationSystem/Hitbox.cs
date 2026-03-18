using UnityEngine;

public class Hitbox : MonoBehaviour
{
    public float damage;
    public string hitType;
    public float hitstun;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Hurtbox"))
        {
            var healthSystem = other.GetComponentInParent<HealthSystem>();
            if (healthSystem != null)
            {
                healthSystem.TakeDamage(damage, hitType, hitstun);
            }
            else
            {
                Debug.LogWarning($"No HealthSystem found on {other.gameObject.name}");
            }
        }
    }
}