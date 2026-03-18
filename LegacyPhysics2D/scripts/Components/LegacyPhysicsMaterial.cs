using UnityEngine;

[CreateAssetMenu(fileName = "LegacyPhysicsMaterial", menuName = "LegacyPhysics/Material")]
public class LegacyPhysicsMaterial : ScriptableObject
{
    [Range(0f, 1f)] public float friction = 0.1f;
    [Range(0f, 1f)] public float restitution = 0.0f;
}