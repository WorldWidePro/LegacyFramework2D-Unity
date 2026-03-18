using UnityEngine;

[AddComponentMenu("LegacyFramework/Physics2D/Legacy Ground 2D")]
public class LegacyGround2D : MonoBehaviour
{
    [Header("Ground Shape")]
    public Vector2 size = new Vector2(20f, 1f);
    public Vector2 offset = Vector2.zero;

    [Header("Layer")]
    [Range(0, 15)] public int groundLayerIndex = 3;

    [SerializeField] private LegacyCollider2D _collider;

    private void Reset()
    {
        EnsureCollider();
        ApplySettings();
    }

    private void OnValidate()
    {
        if (_collider == null) _collider = GetComponent<LegacyCollider2D>();
        ApplySettings();
    }

    private void Awake()
    {
        EnsureCollider();
        ApplySettings();
    }

    private void EnsureCollider()
    {
        if (_collider == null)
            _collider = GetComponent<LegacyCollider2D>();
        if (_collider == null)
            _collider = gameObject.AddComponent<LegacyCollider2D>();
    }

    private void ApplySettings()
    {
        if (_collider == null) return;

        // Only set collider fields during Validate/Awake. Do NOT create World
        // or register here (Unity forbids SendMessage during OnValidate/Awake).
        _collider.size = size;
        _collider.offset = offset;
        _collider.layer = groundLayerIndex;
        _collider.isTrigger = false;
        _collider.RecalculateAABB();
        // Registration to world as STATIC is handled safely in LegacyCollider2D.OnEnable at runtime.
    }

    private void OnDrawGizmosSelected()
    {
        if (_collider == null) _collider = GetComponent<LegacyCollider2D>();
        if (_collider == null) return;
        var aabb = _collider.WorldAABB;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(aabb.Center, aabb.Size);
    }
}