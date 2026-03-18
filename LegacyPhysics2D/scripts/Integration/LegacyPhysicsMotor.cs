using UnityEngine;

/*
    LegacyPhysicsMotor (updated)
    - Adds crouch support (speed scale)
    - Adds CutJump() for variable jump height behavior
    - Keeps the same public API you already started using
*/

[DisallowMultipleComponent]
[RequireComponent(typeof(LegacyBody2D), typeof(LegacyCollider2D))]
[AddComponentMenu("LegacyFramework/Physics2D/Legacy Physics Motor")]
public class LegacyPhysicsMotor : MonoBehaviour
{
    [Header("References")]
    public LegacyBody2D body;
    

    [Header("Horizontal Move")]
    public float walkSpeed = 4f;
    public float runSpeed = 8f;
    public float acceleration = 40f;
    public float deceleration = 60f;
    [Range(0f, 1f)] public float groundedFriction = 0.0f;

    [Header("Jump")]
    public float jumpVelocity = 14f;
    public float doubleJumpVelocity = 12f;
    public int maxAirJumps = 1;

    [Header("Assisted Jump (optional)")]
    public bool useAssistedJump = false;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.1f;

    [Header("Air Control / Fall")]
    public float airAcceleration = 20f;
    public float fastFallSpeed = 30f;
    public bool enableFastFall = true;

    [Header("Air Decay")]
    [Tooltip("Deceleration applied in air when changing speed/direction (lower than ground decel for smoother drift).")]
    public float airDeceleration = 8f;
    [Tooltip("Very gentle decay when no input in air to preserve momentum like SSF2.")]
    public float airNoInputDecay = 3f;

    [Header("Modifiers")]
    [Range(0.1f, 1f)] public float crouchSpeedScale = 0.5f;

    // State
    private float _inputX;
    private bool _isRunning;
    private bool _jumpQueued;
    private bool _fastFallQueued;
    private bool _isCrouching;

    private int _airJumpsLeft;
    private float _coyoteTimer;
    private float _jumpBufferTimer;

    // External impulses (optional)
    private Vector2 _oneFrameImpulse;
    private bool _hasImpulse;

    public bool Grounded => body != null && body.Grounded;
    public Vector2 Velocity => body != null ? body.velocity : Vector2.zero;

    void Reset()
    {
        body = GetComponent<LegacyBody2D>();
    }

    void Awake()
    {
        if (body == null) body = GetComponent<LegacyBody2D>();
        if (body == null) body = gameObject.AddComponent<LegacyBody2D>();
        if (body.Collider == null)
        {
            var col = GetComponent<LegacyCollider2D>();
            if (col == null) col = gameObject.AddComponent<LegacyCollider2D>();
            body.Collider = col;
        }

        _airJumpsLeft = maxAirJumps;
    }

    void Update()
    {
        if (body == null) return;

        // Assisted timers
        if (useAssistedJump)
        {
            if (_jumpBufferTimer > 0f) _jumpBufferTimer -= Time.deltaTime;
            if (_coyoteTimer > 0f) _coyoteTimer -= Time.deltaTime;
            if (body.Grounded) _coyoteTimer = coyoteTime;
        }

        // Horizontal plan
        float baseSpeed = _isRunning ? runSpeed : walkSpeed;
        if (_isCrouching) baseSpeed *= crouchSpeedScale;
        float targetSpeed = _inputX * baseSpeed;

        // Use separate air deceleration to preserve momentum in air
        float accel = body.Grounded ? acceleration : airAcceleration;
        float decel = body.Grounded ? deceleration : airDeceleration;

        // If no input in air, decay even more gently to keep forward drift like SSF2
        if (!body.Grounded && Mathf.Abs(_inputX) < 0.01f)
            decel = airNoInputDecay;

        float rate = (Mathf.Abs(targetSpeed) > Mathf.Abs(body.velocity.x)) ? accel : decel;
        float vx = Mathf.MoveTowards(body.velocity.x, targetSpeed, rate * Time.deltaTime);

        // Optional grounded friction when no input
        if (body.Grounded && groundedFriction > 0f && Mathf.Abs(_inputX) < 0.01f)
        {
            vx = Mathf.MoveTowards(vx, 0f, groundedFriction * Time.deltaTime);
        }

        // Jump logic
        if (_jumpQueued)
        {
            if (!useAssistedJump)
            {
                if (body.Grounded)
                {
                    body.velocity.y = jumpVelocity;
                    _airJumpsLeft = maxAirJumps;
                }
                else if (_airJumpsLeft > 0)
                {
                    body.velocity.y = doubleJumpVelocity;
                    _airJumpsLeft--;
                }
            }
            else
            {
                _jumpBufferTimer = jumpBuffer;
                if ((_jumpBufferTimer > 0f && (body.Grounded || _coyoteTimer > 0f)))
                {
                    body.velocity.y = jumpVelocity;
                    _jumpBufferTimer = 0f;
                    _coyoteTimer = 0f;
                    _airJumpsLeft = maxAirJumps;
                }
                else if (_jumpBufferTimer > 0f && !body.Grounded && _airJumpsLeft > 0)
                {
                    body.velocity.y = doubleJumpVelocity;
                    _jumpBufferTimer = 0f;
                    _airJumpsLeft--;
                }
            }
            _jumpQueued = false;
        }

        // Fast-fall
        if (_fastFallQueued && enableFastFall && !body.Grounded && body.velocity.y < 0f)
        {
            body.velocity.y = -fastFallSpeed;
            _fastFallQueued = false;
        }

        // Apply velocity X from motor planning
        body.velocity.x = vx;

        // One-frame external impulse
        if (_hasImpulse)
        {
            body.velocity += _oneFrameImpulse;
            _hasImpulse = false;
            _oneFrameImpulse = Vector2.zero;
        }

        // Reset air jumps on landing
        if (body.Grounded && _airJumpsLeft != maxAirJumps)
            _airJumpsLeft = maxAirJumps;
    }

    // Public API to drive by AAA movement
    public void Move(float inputX, bool run)
    {
        _inputX = Mathf.Clamp(inputX, -1f, 1f);
        _isRunning = run;
    }

    public void RequestJump() { _jumpQueued = true; }

    public void RequestFastFall() { _fastFallQueued = true; }

    public void SetCrouch(bool crouch) { _isCrouching = crouch; }

    public void AddImpulse(Vector2 impulse)
    {
        _oneFrameImpulse += impulse;
        _hasImpulse = true;
    }

    public void OverrideHorizontalSpeed(float speedX)
    {
        if (body == null) return;
        body.velocity.x = speedX;
    }

    public void OverrideVerticalSpeed(float speedY)
    {
        if (body == null) return;
        body.velocity.y = speedY;
    }

    public void StopHorizontal()
    {
        if (body == null) return;
        body.velocity.x = 0f;
    }

    public void StopVerticalIfGrounded()
    {
        if (body == null) return;
        if (body.Grounded && body.velocity.y < 0f) body.velocity.y = 0f;
    }

    // Variable jump height helper
    public void CutJump(float cutoffFactor = 0.5f)
    {
        if (body == null) return;
        if (body.velocity.y > 0f)
            body.velocity.y *= Mathf.Clamp01(cutoffFactor);
    }
}