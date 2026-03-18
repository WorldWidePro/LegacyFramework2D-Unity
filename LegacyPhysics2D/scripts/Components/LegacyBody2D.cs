using UnityEngine;

public enum LegacyBodyType { Static, Kinematic, DynamicK }

[AddComponentMenu("LegacyFramework/Physics2D/Legacy Body 2D")]
public class LegacyBody2D : MonoBehaviour
{
    [Header("Body")]
    public LegacyBodyType bodyType = LegacyBodyType.Kinematic;
    public LegacyCollider2D Collider;
    public LegacyPhysicsMaterial material;

    [Header("Motion")]
    public Vector2 velocity;
    public float gravityScale = 1f;
    public bool applyGravity = true;
    public float maxFallSpeed = 40f;
    public float linearDamping = 0f;

    public bool Grounded { get; private set; }

    [Header("Grounding")]
    public Vector2 groundNormal = Vector2.up;

    [Header("Solver")]
    public float skinWidth = 0.01f;

    public bool EnabledAndReady => enabled && Collider != null;

    private void Reset()
    {
        Collider = GetComponent<LegacyCollider2D>();
        if (Collider == null) Collider = gameObject.AddComponent<LegacyCollider2D>();
        if (material == null) material = ScriptableObject.CreateInstance<LegacyPhysicsMaterial>();
    }

    private void OnEnable()
    {
        if (Collider == null) Collider = GetComponent<LegacyCollider2D>();
        if (material == null) material = ScriptableObject.CreateInstance<LegacyPhysicsMaterial>();

        var world = LegacyPhysicsWorld.Instance;
        if (world == null)
        {
            var go = new GameObject("LegacyPhysicsWorld");
            world = go.AddComponent<LegacyPhysicsWorld>();
        }
        world.Register(this);
    }

    private void OnDisable()
    {
        if (LegacyPhysicsWorld.Instance != null)
            LegacyPhysicsWorld.Instance.Unregister(this);
    }

    public void SetGrounded(bool grounded, Vector2 normal)
    {
        Grounded = grounded;
        groundNormal = grounded ? normal : Vector2.up;
    }
}