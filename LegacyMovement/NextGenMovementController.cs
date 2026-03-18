using System;
using UnityEngine;

/*
  NextGenMovementController
  - Completes the Movement Controller module with next‑gen features on top of MovementControllerBase
  - Connects to LegacyPhysics via LegacyPhysicsMotor (no namespaces; no direct input here)
  - Features:
      • Sprint/Walk with acceleration profile (from MovementData)
      • Crouch speed scaling
      • Variable jump height (jump cut on release)
      • Dash with duration/distance/cooldown (+ optional gravity suppression)
      • Fast‑fall hookup
      • Clean state transitions (Idle/Walk/Run/Jump/Fall/Land/Dash)
  - How to drive:
      • Call Move(dir, run) every frame from your AAA input/driver
      • Call RequestJump() on jump press
      • Call NotifyJumpReleased() on jump key release for variable jump
      • Call SetCrouch(true/false) to crouch
      • Call RequestDash(dir) to start a dash (will auto respect cooldown)
      • Call RequestFastFall() to trigger fast‑fall
*/

[DisallowMultipleComponent]
[RequireComponent(typeof(LegacyPhysicsMotor), typeof(LegacyBody2D), typeof(LegacyCollider2D))]
[DefaultExecutionOrder(10)] // ensure motor/physics run first, then this controller updates state/anim
[AddComponentMenu("LegacyFramework/Movement/NextGen Movement Controller")]
public class NextGenMovementController : MovementControllerBase
{

    [Header("Next‑Gen Movement Toggles")]
    public bool enableCrouch = true;
    public bool enableDash = true;
    public bool enableVariableJump = true; // uses motor.CutJump on release

    [Header("Dash Runtime")]
    [SerializeField] private bool dashActive;
    [SerializeField] private float dashTimer;
    [SerializeField] private float dashCooldownTimer;
    [SerializeField] private Vector2 dashDirection = Vector2.right;
    [SerializeField] private bool dashSuppressGravity = true;

    [Header("Run Intent Sticky")]
    [SerializeField] private float runIntentStickyDuration = 0.15f; // seconds to prefer Running after run intent
    private float _runIntentStickyTimer = 0f;
    private bool RunIntentActive => _runIntentStickyTimer > 0f;

    // Cache gravity toggle for dash
    private bool _savedApplyGravity;

    // Jump grace: prevent immediate Falling override the same frame a jump is requested,
    // because motor applies the jump velocity later in its Update().
    [Header("Jump Grace")]
    [SerializeField] private int jumpGraceFrames = 2; // frames to suppress Falling after RequestJump
    private int _jumpGraceCounter = 0;

    // Defensive: ensure base components exist (in case of unusual init order)
    private void EnsureComponents()
    {
        if (motor == null) motor = GetComponent<LegacyPhysicsMotor>();
        if (body == null) body = GetComponent<LegacyBody2D>();
        if (col == null) col = GetComponent<LegacyCollider2D>();
        if (body != null && body.Collider == null && col != null) body.Collider = col;
        if (stateMachine == null) stateMachine = new MovementStateMachine(RaiseStateChanged);
    }

    // API: external driver indicates jump key release (for variable jump)
    public void NotifyJumpReleased()
    {
        if (!enableVariableJump) return;
        if (motor != null) motor.CutJump(0.5f); // half the jump velocity for variable jump feel
    }

    // API: external driver toggles crouch
    public void SetCrouch(bool crouch)
    {
        if (!enableCrouch) return;
        if (motor != null) motor.SetCrouch(crouch);
        // Update movement state
        if (IsGrounded)
        {
            if (crouch)
                stateMachine.Set(MovementState.Crouching);
            else
                stateMachine.Set(MovementState.Idle);
        }
    }

    // API: external driver requests a dash in a direction
    public void RequestDash(Vector2 direction)
    {
        if (!enableDash) return;
        if (movementData == null) return;
        if (dashCooldownTimer > 0f || dashActive) return;

        // Normalize dash direction; default to facing if zero
        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : (lastMoveDirection.sqrMagnitude > 0.0001f ? lastMoveDirection : Vector2.right);
        StartDash(dir);
    }

    public override void RequestFastFall()
    {
        base.RequestFastFall();
        // Force falling state
        if (!IsGrounded) stateMachine.Set(MovementState.FastFall);
    }

    protected override void Update()
    {
        EnsureComponents();
        base.Update();

        float dt = Time.deltaTime;

        // Decay sticky run intent
        if (_runIntentStickyTimer > 0f)
            _runIntentStickyTimer -= dt;

        if (dashCooldownTimer > 0f)
            dashCooldownTimer -= dt;

        if (dashActive)
            DashTick(dt);

        // Auto adjust state when moving on ground
        // Do NOT override Landing/Jumping states here so landing/jump animations can play
        if (IsGrounded && !dashActive &&
            CurrentState != MovementState.Landing &&
            CurrentState != MovementState.Jumping &&
            CurrentState != MovementState.Rising)
        {
            if (Mathf.Abs(Velocity.x) < 0.01f && Mathf.Abs(moveInput.x) < 0.01f)
            {
                stateMachine.Set(MovementState.Idle);
            }
            else
            {
                // Prefer explicit run intent for immediate Run animation
                if (RunIntentActive && Mathf.Abs(moveInput.x) > 0.01f)
                {
                    stateMachine.Set(MovementState.Running);
                }
                else
                {
                    // Decide Run vs Walk by actual horizontal speed relative to motor.walkSpeed/runSpeed
                    float absVx = Mathf.Abs(Velocity.x);
                    float walkCut = motor != null ? Mathf.Max(0.01f, motor.walkSpeed) : 4f;
                    float runCut = motor != null ? Mathf.Max(walkCut + 0.01f, motor.runSpeed) : 8f;

                    // If speed is near run speed, show Running; else show Walking
                    if (absVx >= (walkCut + (runCut - walkCut) * 0.6f)) // 60% toward run speed threshold
                        stateMachine.Set(MovementState.Running);
                    else
                        stateMachine.Set(MovementState.Walking);
                }
            }
        }

        // Falling/Jumping state when airborne and not dashing
        // Suppress immediate Falling right after RequestJump so Jump can display first
        if (!IsGrounded && !dashActive)
        {
            if (_jumpGraceCounter > 0)
            {
                _jumpGraceCounter--;
            }
            else
            {
                if (Velocity.y > 0.01f)
                {
                    stateMachine.Set(MovementState.Jumping);
                }
                else if (Velocity.y < -0.01f)
                {
                    stateMachine.Set(MovementState.Falling);
                }
            }
        }
    }

    public override void Move(Vector2 direction, bool run)
    {
        EnsureComponents();

        // Record latest move input for Update() decisions
        // Also prime sticky run intent when explicit run is requested with horizontal input
        if (run && Mathf.Abs(direction.x) > 0.01f)
        {
            _runIntentStickyTimer = Mathf.Max(_runIntentStickyTimer, runIntentStickyDuration);
        }

        // Guard: do not override Jumping or Landing from this method
        // Still feed motor and notify OnMove via base.Move
        if (CurrentState == MovementState.Jumping || CurrentState == MovementState.Landing)
        {
            base.Move(direction, run);
            return;
        }

        // === FIXED STATE UPDATE LOGIC ===
        if (IsGrounded && !dashActive)
        {
            // If we just landed from the air, let Landing anim play (already handled by guard above)
            // Prefer immediate Running when run intent is active and there's horizontal input
            if ((run || RunIntentActive) && Mathf.Abs(direction.x) > 0.01f)
            {
                stateMachine.Set(MovementState.Running);
            }
            else
            {
                // Check movement input or velocity for walk/run/idle
                float absVx = Mathf.Abs(Velocity.x);
                if (absVx < 0.01f && Mathf.Abs(direction.x) < 0.01f)
                {
                    stateMachine.Set(MovementState.Idle);
                }
                else
                {
                    // Decide Run vs Walk by thresholds
                    float walkCut = motor != null ? Mathf.Max(0.01f, motor.walkSpeed) : 4f;
                    float runCut = motor != null ? Mathf.Max(walkCut + 0.01f, motor.runSpeed) : 8f;

                    if (absVx >= (walkCut + (runCut - walkCut) * 0.6f))
                        stateMachine.Set(MovementState.Running);
                    else
                        stateMachine.Set(MovementState.Walking);
                }
            }
        }
        // Expand to handle sprint state and proper last direction storage
        base.Move(direction, run);
    }

    public override void RequestJump()
    {
        EnsureComponents();
        base.RequestJump();
        // Enter Jump state immediately and start grace so we don't switch to Falling before motor applies velocity
        stateMachine.Set(MovementState.Jumping);
        _jumpGraceCounter = Mathf.Max(_jumpGraceCounter, Mathf.Max(1, jumpGraceFrames));
    }

    /* =========================
       DASH IMPLEMENTATION
       ========================= */

    private void StartDash(Vector2 dir)
    {
        if (movementData == null || motor == null || body == null) return;

        dashActive = true;
        dashDirection = new Vector2(Mathf.Sign(dir.x) == 0 ? Mathf.Sign(lastMoveDirection.x) : Mathf.Sign(dir.x), 0f);
        dashTimer = Mathf.Max(0.01f, movementData.dashDuration);
        dashCooldownTimer = Mathf.Max(dashCooldownTimer, movementData.dashCooldown);

        // Optionally suppress gravity during dash
        if (dashSuppressGravity)
        {
            _savedApplyGravity = body.applyGravity;
            body.applyGravity = false;
            // Prevent tiny vertical drift
            motor.OverrideVerticalSpeed(0f);
        }

        stateMachine.Set(MovementState.Dashing);
    }

    private void DashTick(float dt)
    {
        if (movementData == null || motor == null) { StopDash(); return; }

        dashTimer -= dt;
        float dashSpeed = movementData.dashDistance / Mathf.Max(0.01f, movementData.dashDuration);

        // Optional dash easing via curve if provided
        float normalized = 1f - Mathf.Clamp01(dashTimer / Mathf.Max(0.01f, movementData.dashDuration));
        if (movementData.dashSpeedCurve != null && movementData.dashSpeedCurve.keys != null && movementData.dashSpeedCurve.length > 0)
        {
            dashSpeed *= Mathf.Max(0.01f, movementData.dashSpeedCurve.Evaluate(normalized));
        }

        // Drive motor directly for the dash
        motor.OverrideHorizontalSpeed(dashSpeed * (dashDirection.x >= 0 ? 1f : -1f));

        // End dash
        if (dashTimer <= 0f)
        {
            StopDash();
        }
    }

    private void StopDash()
    {
        if (!dashActive) return;
        dashActive = false;

        // Restore gravity if it was suppressed
        if (dashSuppressGravity)
        {
            body.applyGravity = _savedApplyGravity;
        }

        // Set state after dash
        if (IsGrounded)
            stateMachine.Set(MovementState.Running); // or Walking depending on input; Move() will correct next frame
        else
            stateMachine.Set(MovementState.Falling);
    }
}

/* =========================
   OPTIONAL: Simple test driver (remove in production)
   - Attach alongside NextGenMovementController to validate without building your full input layer.
   ========================= */
#if UNITY_EDITOR
[AddComponentMenu("LegacyFramework/Movement/Drivers/Editor Test Movement Driver (Optional)")]
public class EditorTestMovementDriver : MonoBehaviour
{
    NextGenMovementController ctrl;

    void Awake()
    {
        ctrl = GetComponent<NextGenMovementController>();
    }

    void Update()
    {
        if (ctrl == null) return;
        float x = 0f;
        if (Input.GetKey(KeyCode.A)) x -= 1f;
        if (Input.GetKey(KeyCode.D)) x += 1f;

        bool run = Input.GetKey(KeyCode.LeftShift);
        bool crouch = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        bool jumpDown = Input.GetKeyDown(KeyCode.Space);
        bool jumpUp = Input.GetKeyUp(KeyCode.Space);
        bool fastFall = Input.GetKey(KeyCode.S);
        bool dash = Input.GetKeyDown(KeyCode.LeftAlt) || Input.GetKeyDown(KeyCode.K);

        ctrl.Move(new Vector2(x, 0f), run);
        ctrl.SetCrouch(crouch);

        if (jumpDown) ctrl.RequestJump();
        if (jumpUp) ctrl.NotifyJumpReleased();
        if (fastFall) ctrl.RequestFastFall();
        if (dash) ctrl.RequestDash(new Vector2(Mathf.Sign(x) != 0 ? Mathf.Sign(x) : 1f, 0f));
    }
}
#endif