using System;
using System.Collections.Generic;
using UnityEngine;

/*
  LegacyMovementCore
  Implements the AAA Movement System Architecture and connects it to LegacyPhysics via LegacyPhysicsMotor.
  No namespaces used to avoid Missing Script issues.
*/

/* =========================
   STATES
   ========================= */

public enum MovementState
{
    Idle,
    Walking,
    Running,
    Sprinting,
    Crouching,
    CrouchWalk,
    Jumping,
    Rising,
    Apex,
    Falling,
    Landing,
    DoubleJump,
    FastFall,
    AirDash,
    Dashing,
    Backdash,
    WallSlide,
    WallJump,
    Ledge,
    LedgeClimb,
    LedgeDrop,
    Sliding,
    AirDodge,
    TechRoll,
    Flight,
    Hovering,
    Recovery
}

/* =========================
   DATA: MovementData
   ========================= */

/* MovementData moved to its own file:
   Assets/Code/LegacyMovement/Data/MovementData.cs
   (Unity CreateAssetMenu requires a script asset that matches the class definition) */

/* =========================
   DATA: CharacterMovementProfile
   ========================= */

/* CharacterClass + CharacterMovementProfile moved to:
   Assets/Code/LegacyMovement/Data/CharacterMovementProfile.cs */

/* =========================
   ABILITIES
   ========================= */

[Serializable]
public abstract class MovementAbility : ScriptableObject
{
    [Header("Ability Info")]
    public string abilityName;
    public Sprite icon;
    public string description;

    [Header("Requirements")]
    public float staminaCost;
    public float kiCost;
    public float cooldown;

    [Header("Properties")]
    public bool requiresGround;
    public bool consumesAirAction;
    public bool grantsInvulnerability;

    protected bool isActive;
    protected float cooldownTimer;

    public string AbilityName => abilityName;
    public bool IsActive => isActive;

    public virtual bool CanActivate()
    {
        return cooldownTimer <= 0;
    }

    public abstract void Activate();
    public abstract void Deactivate();

    public virtual void Tick(float deltaTime)
    {
        if (cooldownTimer > 0) cooldownTimer -= deltaTime;
    }
}

/* =========================
   INPUT BUFFER (minimal)
   ========================= */

public class InputBuffer
{
    private float _bufferTimer;

    public void Press(float bufferTime)
    {
        _bufferTimer = Mathf.Max(_bufferTimer, bufferTime);
    }

    public bool ConsumeIfAvailable(float deltaTime)
    {
        if (_bufferTimer > 0)
        {
            _bufferTimer -= deltaTime;
            if (_bufferTimer >= 0)
            {
                _bufferTimer = 0;
                return true;
            }
        }
        return false;
    }

    public void Tick(float deltaTime)
    {
        if (_bufferTimer > 0) _bufferTimer -= deltaTime;
    }
}

/* =========================
   STATE MACHINE (lightweight)
   ========================= */

public class MovementStateMachine
{
    public MovementState CurrentState { get; private set; } = MovementState.Idle;

    private readonly Action<MovementState> _onChanged;

    public MovementStateMachine(Action<MovementState> onChanged = null)
    {
        _onChanged = onChanged;
    }

    public void Set(MovementState state)
    {
        if (CurrentState == state) return;
        CurrentState = state;
        _onChanged?.Invoke(state);
    }
}

/* =========================
   CONTROLLER BASE (connects to LegacyPhysicsMotor)
   ========================= */

[DisallowMultipleComponent]
[RequireComponent(typeof(LegacyPhysicsMotor), typeof(LegacyBody2D), typeof(LegacyCollider2D))]
[AddComponentMenu("LegacyFramework/Movement/Movement Controller Base")]
public abstract class MovementControllerBase : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] protected MovementData movementData;
    [SerializeField] protected CharacterMovementProfile profile;

    [Header("Landing")]
    [Tooltip("Hold the Landing state for this many seconds before returning to Idle.")]
    [SerializeField] protected float landingLagSeconds = 0.08f; // ~5 frames at 60fps
    protected float landingTimer;

    // Track grounded transition to avoid spamming Landing every frame
    private bool _wasGrounded = false;

    // Track last airborne state so we only trigger Landing when coming from air
    private MovementState _lastAirborneState = MovementState.Falling;

    // Components
    protected LegacyPhysicsMotor motor;
    protected LegacyBody2D body;
    protected LegacyCollider2D col;

    // State Machine
    protected MovementStateMachine stateMachine;

    // Properties
    public MovementData MovementData => movementData;
    public MovementState CurrentState => stateMachine != null ? stateMachine.CurrentState : MovementState.Idle;
    public Vector2 Velocity => body != null ? body.velocity : Vector2.zero;
    public bool IsGrounded => body != null && body.Grounded;
    public bool IsMoving => Mathf.Abs(Velocity.x) > 0.1f;
    public float MoveSpeed => Mathf.Abs(Velocity.x);

    // Movement State
    protected Vector2 moveInput;
    protected Vector2 lastMoveDirection = Vector2.right;
    public Vector2 LastMoveDir { get; private set; } = Vector2.right;

    // Events
    public event Action<MovementState> OnStateChanged;
    public event Action<Vector2> OnMove;
    public event Action OnJump;
    public event Action OnLand;
    // OnDash removed (not raised here). Dash events should be emitted by the system that actually performs dash.

    protected virtual void Awake()
    {
        motor = GetComponent<LegacyPhysicsMotor>();
        body = GetComponent<LegacyBody2D>();
        col = GetComponent<LegacyCollider2D>();

        if (motor == null) motor = gameObject.AddComponent<LegacyPhysicsMotor>();
        if (body == null) body = gameObject.AddComponent<LegacyBody2D>();
        if (col == null) col = gameObject.AddComponent<LegacyCollider2D>();
        if (body.Collider == null) body.Collider = col;

        stateMachine = new MovementStateMachine(RaiseStateChanged);

        // Load defaults from profile if available
        if (profile != null && profile.baseMovement != null)
        {
            Initialize(profile.baseMovement);
        }
        else if (movementData != null)
        {
            Initialize(movementData);
        }
    }

    public virtual void Initialize(MovementData data)
    {
        movementData = data;

        // Configure motor parameters from data
        if (motor != null && movementData != null)
        {
            motor.walkSpeed = movementData.walkSpeed;
            motor.runSpeed = movementData.runSpeed;
            motor.acceleration = movementData.acceleration;
            motor.deceleration = movementData.deceleration;
            motor.airAcceleration = movementData.airAcceleration;
            motor.fastFallSpeed = movementData.fastFallSpeed;

            motor.useAssistedJump = true; // Allow coyote/buffer
            motor.coyoteTime = movementData.coyoteTime;
            motor.jumpBuffer = movementData.jumpBufferTime;

            // Convert jumpHeight -> jumpVelocity using world gravity magnitude
            float gMag = 30f; // default LegacyPhysics gravity magnitude
            if (LegacyPhysicsWorld.Instance != null)
                gMag = Mathf.Abs(LegacyPhysicsWorld.Instance.gravity.y);

            motor.jumpVelocity = Mathf.Sqrt(2f * gMag * Mathf.Max(0.01f, movementData.jumpHeight));
            motor.doubleJumpVelocity = Mathf.Sqrt(2f * gMag * Mathf.Max(0.01f, movementData.doubleJumpHeight));
            motor.enableFastFall = true;
            motor.groundedFriction = 0.0f; // extra decel when idle on ground
        }
    }

    protected virtual void Update()
    {
        // Track last airborne state while in air (used for proper landing detection)
        if (!IsGrounded)
        {
            // Only record common air states
            if (CurrentState == MovementState.Jumping ||
                CurrentState == MovementState.Rising ||
                CurrentState == MovementState.Apex ||
                CurrentState == MovementState.Falling ||
                CurrentState == MovementState.DoubleJump ||
                CurrentState == MovementState.FastFall)
            {
                _lastAirborneState = CurrentState;
            }
        }

        // Landing detection only on transition from air -> ground
        if (!_wasGrounded && IsGrounded && Mathf.Abs(Velocity.y) < 0.05f)
        {
            // Trigger Landing only if we actually came from an airborne state
            if (_lastAirborneState == MovementState.Jumping ||
                _lastAirborneState == MovementState.Rising ||
                _lastAirborneState == MovementState.Apex ||
                _lastAirborneState == MovementState.Falling ||
                _lastAirborneState == MovementState.DoubleJump ||
                _lastAirborneState == MovementState.FastFall)
            {
                stateMachine.Set(MovementState.Landing);
                OnLand?.Invoke();
                landingTimer = Mathf.Max(landingLagSeconds, 0f);
            }
        }

        // Count down landing timer and return to Idle after hold time
        if (CurrentState == MovementState.Landing)
        {
            if (landingTimer > 0f)
            {
                landingTimer -= Time.deltaTime;
            }
            else
            {
                stateMachine.Set(MovementState.Idle);
            }
        }

        // Update grounded flag for next frame transition check
        _wasGrounded = IsGrounded;

        // Let derived controllers decide inputs (AI/player). Base class does not read inputs.
        // If you want a quick test, override and call Move/Jump from derived script or use LegacyCharacterController.
    }

    // External API to drive movement (used by your AAA logic or an input adapter)
    public virtual void Move(Vector2 direction, bool run)
    {
        moveInput = direction;
        if (direction.sqrMagnitude > 0.0001f)
        {
            lastMoveDirection = direction.normalized;
            LastMoveDir = lastMoveDirection;
        }

        motor.Move(direction.x, run);
        OnMove?.Invoke(direction);

        // Do not override Jumping or Landing immediately after they were set.
        if (CurrentState == MovementState.Landing || CurrentState == MovementState.Jumping)
            return;

        // Grounded states only; airborne state selection is handled in derived controllers (e.g., NextGen)
        if (IsGrounded)
        {
            if (Mathf.Abs(direction.x) < 0.01f)
                stateMachine.Set(MovementState.Idle);
            else
                stateMachine.Set(run ? MovementState.Running : MovementState.Walking);
        }
        // else: leave airborne state unchanged here
    }

    public virtual void RequestJump()
    {
        motor.RequestJump();
        OnJump?.Invoke();
        stateMachine.Set(MovementState.Jumping);
    }

    public virtual void RequestFastFall()
    {
        motor.RequestFastFall();
        stateMachine.Set(MovementState.FastFall);
    }

    public virtual bool CanMove()
    {
        return true;
    }

    public virtual bool CanJump()
    {
        return true;
    }

    public virtual bool CanDash()
    {
        return true;
    }

    public virtual bool CanTurn()
    {
        return true;
    }

    // Safe event raiser so derived classes can obtain a callback without invoking the event directly
    protected void RaiseStateChanged(MovementState state)
    {
        OnStateChanged?.Invoke(state);
    }
}

/* =========================
   EXAMPLE CONTROLLER
   ========================= */

[AddComponentMenu("LegacyFramework/Movement/Goku Movement Controller")]
public class GokuMovementController : MovementControllerBase
{
    [Header("Goku Specific")]
    public bool hasInstantTransmission;
    public bool hasKaioken;
    public float kaiokenSpeedMultiplier = 1.5f;

    protected override void Awake()
    {
        base.Awake();
        // Optionally load a profile from Resources if you have one
        // profile = Resources.Load<CharacterMovementProfile>("Profiles/GokuProfile");
        // if (profile != null && profile.baseMovement != null) Initialize(profile.baseMovement);
    }

    public void ActivateKaioken()
    {
        if (movementData == null) return;
        motor.walkSpeed = movementData.walkSpeed * kaiokenSpeedMultiplier;
        motor.runSpeed = movementData.runSpeed * kaiokenSpeedMultiplier;
    }

    public void PerformInstantTransmission(Vector2 targetPosition)
    {
        if (!hasInstantTransmission) return;
        transform.position = targetPosition;
        // Effects can be triggered here (VFX/SFX)
    }
}