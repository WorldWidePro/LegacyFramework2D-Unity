using UnityEngine;

[AddComponentMenu("LegacyFramework/Physics2D/Legacy Collider 2D")]
public class LegacyCollider2D : MonoBehaviour
{
    [Header("Shape")]
    public Vector2 size = new Vector2(1f, 2f);
    public Vector2 offset = Vector2.zero;

    [Header("Layer/Flags")]
    [Range(0, 15)] public int layer = 0;
    public bool isTrigger = false;

    [System.NonSerialized] public LP_AABB WorldAABB;

    private void OnEnable()
    {
        RecalculateAABB();

        // Register as static only when a world already exists.
        var world = LegacyPhysicsWorld.Instance;
        if (world != null && GetComponent<LegacyBody2D>() == null)
        {
            world.RegisterStatic(this);
        }
    }

    private void OnDisable()
    {
        if (LegacyPhysicsWorld.Instance != null)
            LegacyPhysicsWorld.Instance.UnregisterStatic(this);
    }

    private void LateUpdate()
    {
        // Keep AABB updated if transform moved externally
        RecalculateAABB();
    }

    private void OnValidate()
    {
        // Keep editor AABB in sync when values change in inspector
        RecalculateAABB();
    }

    public void RecalculateAABB()
    {
        Vector2 c = (Vector2)transform.position + offset;
        WorldAABB = LP_AABB.FromCenter(c, size);
    }
}