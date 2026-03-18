using UnityEngine;

[System.Serializable]
public class HitboxData
{
    public Vector2 offset;
    public Vector2 size = Vector2.one;
    public float damage;
    public string hitType = "Light"; // e.g., "Light", "Heavy", "Special"
    public float hitstun;
}

[System.Serializable]
public class HurtboxData
{
    public Vector2 offset;
    public Vector2 size = Vector2.one;
}