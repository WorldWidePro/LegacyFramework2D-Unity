using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(LegacyBody2D), typeof(LegacyCollider2D))]
[DefaultExecutionOrder(-50)]
[AddComponentMenu("LegacyFramework/Physics2D/Legacy Character Controller (PC)")]
public class LegacyCharacterController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 4f;
    public float runSpeed = 8f;
    public float acceleration = 40f;
    public float deceleration = 60f;

    [Header("Jump")]
    public float jumpVelocity = 14f;
    public float doubleJumpVelocity = 12f;
    public int maxAirJumps = 1;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.1f;

    [Header("Air Control")]
    public float airAcceleration = 20f;
    public float fastFallSpeed = 30f;
    public bool enableFastFall = true;

    [Header("Input")]
    public KeyCode leftKey = KeyCode.A;
    public KeyCode rightKey = KeyCode.D;
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode fastFallKey = KeyCode.S;

    [Header("Debug")]
    public bool showDebugOverlay = true;

    private LegacyBody2D _body;
    private LegacyPhysicsWorld _world;
    private int _airJumpsLeft;
    private float _coyoteTimer;
    private float _jumpBufferTimer;

    private void Awake()
    {
        _body = GetComponent<LegacyBody2D>();
        if (_body == null) _body = gameObject.AddComponent<LegacyBody2D>();
        var col = GetComponent<LegacyCollider2D>();
        if (col == null) col = gameObject.AddComponent<LegacyCollider2D>();
        if (_body.Collider == null) _body.Collider = col;
        if (_body.material == null) _body.material = ScriptableObject.CreateInstance<LegacyPhysicsMaterial>();

        _world = LegacyPhysicsWorld.Instance;
        if (_world == null)
        {
            var go = new GameObject("LegacyPhysicsWorld");
            _world = go.AddComponent<LegacyPhysicsWorld>();
        }

        _airJumpsLeft = maxAirJumps;
    }

    private void Update()
    {
        if (_world == null || _body == null) return;

        if (_jumpBufferTimer > 0f) _jumpBufferTimer -= Time.deltaTime;
        if (_coyoteTimer > 0f) _coyoteTimer -= Time.deltaTime;
        if (_body.Grounded) _coyoteTimer = coyoteTime;

        float horizontal = 0f;
        if (Input.GetKey(leftKey)) horizontal -= 1f;
        if (Input.GetKey(rightKey)) horizontal += 1f;

        bool running = Mathf.Abs(horizontal) > 0.5f && Input.GetKey(KeyCode.LeftShift);
        float targetSpeed = horizontal * (running ? runSpeed : walkSpeed);

        float accel = _body.Grounded ? acceleration : airAcceleration;
        float rate = (Mathf.Abs(targetSpeed) > Mathf.Abs(_body.velocity.x)) ? accel : deceleration;

        float vx = Mathf.MoveTowards(_body.velocity.x, targetSpeed, rate * Time.deltaTime);

        if (Input.GetKeyDown(jumpKey))
            _jumpBufferTimer = jumpBuffer;

        if (_jumpBufferTimer > 0f && (_body.Grounded || _coyoteTimer > 0f))
        {
            _body.velocity.y = jumpVelocity;
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _airJumpsLeft = maxAirJumps;
        }
        else if (_jumpBufferTimer > 0f && !_body.Grounded && _airJumpsLeft > 0)
        {
            _body.velocity.y = doubleJumpVelocity;
            _jumpBufferTimer = 0f;
            _airJumpsLeft--;
        }

        if (enableFastFall && !_body.Grounded && Input.GetKey(fastFallKey) && _body.velocity.y < 0f)
        {
            _body.velocity.y = -fastFallSpeed;
        }

        _body.velocity.x = vx;
    }

    private void LateUpdate()
    {
        if (_body == null) return;
        if (_body.Grounded && _airJumpsLeft != maxAirJumps)
            _airJumpsLeft = maxAirJumps;
    }

    private void OnGUI()
    {
        if (!showDebugOverlay || _body == null) return;
        GUI.Box(new Rect(10, 220, 260, 100), "Legacy Character Debug");
        GUI.Label(new Rect(20, 240, 240, 18), $"Grounded:   {_body.Grounded}");
        GUI.Label(new Rect(20, 260, 240, 18), $"Velocity:   {_body.velocity}");
        GUI.Label(new Rect(20, 280, 240, 18), $"Air Jumps:  {_airJumpsLeft}/{maxAirJumps}");
    }
}