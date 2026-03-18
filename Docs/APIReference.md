# Legacy 2D Character Framework — API Reference

This document lists the primary public surface area you will drive from your own game code. Links point to concrete definitions in source.

## Movement layer

### Base controller
- [class MovementControllerBase](Assets/LegacyMovement/MovementControllerBase.cs:51)
  - Properties
    - [MovementControllerBase.CurrentState](Assets/LegacyMovement/MovementControllerBase.cs:70) : MovementState
    - [MovementControllerBase.IsGrounded](Assets/LegacyMovement/MovementControllerBase.cs:72) : bool
    - [MovementControllerBase.Velocity](Assets/LegacyMovement/MovementControllerBase.cs:74) : Vector2
    - [MovementControllerBase.OnStateChanged](Assets/LegacyMovement/MovementControllerBase.cs:68) : event Action<MovementState>
  - Methods (call these from your input driver)
    - [MovementControllerBase.Move(Vector2,bool)](Assets/LegacyMovement/MovementControllerBase.cs:109)
    - [MovementControllerBase.RequestJump()](Assets/LegacyMovement/MovementControllerBase.cs:119)
    - [MovementControllerBase.RequestFastFall()](Assets/LegacyMovement/MovementControllerBase.cs:125)

- [enum MovementState](Assets/LegacyMovement/MovementControllerBase.cs:14)
  - Idle, Walking, Running, Jumping, Rising, DoubleJump, Falling, Apex, Landing, Dashing, Crouching, FastFall

- [class MovementStateMachine](Assets/LegacyMovement/MovementControllerBase.cs:30)
  - [MovementStateMachine.Current](Assets/LegacyMovement/MovementControllerBase.cs:35)
  - [MovementStateMachine.Set(MovementState)](Assets/LegacyMovement/MovementControllerBase.cs:43)

- [class MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4)
  - dashDuration, dashDistance, dashCooldown, dashSpeedCurve

### Next‑gen controller
- [class NextGenMovementController](Assets/LegacyMovement/NextGenMovementController.cs:28) : MovementControllerBase
  - High‑level calls
    - [NextGenMovementController.Move(Vector2,bool)](Assets/LegacyMovement/NextGenMovementController.cs:181) — override adds state gating and run intent
    - [NextGenMovementController.RequestJump()](Assets/LegacyMovement/NextGenMovementController.cs:234) — override sets Jumping state with grace frames
    - [NextGenMovementController.RequestFastFall()](Assets/LegacyMovement/NextGenMovementController.cs:101) — override tags FastFall state when airborne
  - Extra features
    - [NextGenMovementController.NotifyJumpReleased()](Assets/LegacyMovement/NextGenMovementController.cs:68) — variable jump height
    - [NextGenMovementController.RequestDash(Vector2)](Assets/LegacyMovement/NextGenMovementController.cs:90)
    - [NextGenMovementController.SetCrouch(bool)](Assets/LegacyMovement/NextGenMovementController.cs:75)

### Example driver (optional)
- [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:13)
  - Subscribes to [MovementControllerBase.OnStateChanged](Assets/LegacyMovement/MovementControllerBase.cs:68) in [BasicLegacyPlayerController.Awake](Assets/LegacyMovement/BasicLegacyPlayerController.cs:63)
  - Input loop in [BasicLegacyPlayerController.Update](Assets/LegacyMovement/BasicLegacyPlayerController.cs:109)
  - State → animation map in [BasicLegacyPlayerController.PlayAnimationForState(MovementState)](Assets/LegacyMovement/BasicLegacyPlayerController.cs:212)

### Editor test driver (optional)
- [class EditorTestMovementDriver](Assets/LegacyMovement/NextGenMovementController.cs:317)
  - Editor‑only helper to validate movement without your own input system.

## Physics layer

- [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13)
  - Tuning fields: walkSpeed, runSpeed, acceleration, deceleration, groundedFriction, jumpVelocity, doubleJumpVelocity, maxAirJumps, fastFallSpeed, airAcceleration, airDeceleration, airNoInputDecay, coyoteTime, jumpBuffer, crouchSpeedScale
  - Runtime helpers:
    - [LegacyPhysicsMotor.Move(float,bool)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:181)
    - [LegacyPhysicsMotor.RequestJump()](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:187)
    - [LegacyPhysicsMotor.RequestFastFall()](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:189)
    - [LegacyPhysicsMotor.SetCrouch(bool)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:191)
    - [LegacyPhysicsMotor.AddImpulse(Vector2)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:193)
    - [LegacyPhysicsMotor.OverrideHorizontalSpeed(float)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:199)
    - [LegacyPhysicsMotor.OverrideVerticalSpeed(float)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:205)
    - [LegacyPhysicsMotor.StopHorizontal()](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:211)
    - [LegacyPhysicsMotor.StopVerticalIfGrounded()](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:217)
    - [LegacyPhysicsMotor.CutJump(float)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:224)

- [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
  - Fields: velocity, gravityScale, applyGravity, maxFallSpeed, linearDamping
  - Properties: Grounded, EnabledAndReady
  - Methods: [LegacyBody2D.SetGrounded(bool,Vector2)](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:57)

- [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
  - Fields: size, offset, layer, isTrigger, WorldAABB
  - Methods: [LegacyCollider2D.RecalculateAABB()](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:46)

## Animation layer

- [class CustomAnimationManager](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:7)
  - Primary API (non‑Animator sprite player):
    - [CustomAnimationManager.Play(string,bool)](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:503)
    - CustomAnimationManager.PlayFromFrame(string,int)
    - CustomAnimationManager.GetAvailableAnimationNames()
    - CustomAnimationManager.GetCurrentAnimation()
    - CustomAnimationManager.GetCurrentFrame()
    - CustomAnimationManager.HasAnimation(string)

## Typical usage pattern

```csharp
// MyInputDriver.cs
public class MyInputDriver : MonoBehaviour
{
    public NextGenMovementController ctrl;

    void Update()
    {
        float x = Input.GetAxisRaw("Horizontal");
        bool run = Input.GetKey(KeyCode.LeftShift);
        ctrl.Move(new Vector2(Mathf.Clamp(x, -1f, 1f), 0f), run);

        if (Input.GetKeyDown(KeyCode.Space)) ctrl.RequestJump();
        if (Input.GetKeyUp(KeyCode.Space))   ctrl.NotifyJumpReleased();
        if (Input.GetKey(KeyCode.S))         ctrl.RequestFastFall();
        if (Input.GetKeyDown(KeyCode.K))     ctrl.RequestDash(new Vector2(Mathf.Sign(x) != 0 ? Mathf.Sign(x) : 1f, 0f));
    }
}
```

## Events and state

Subscribe to [MovementControllerBase.OnStateChanged](Assets/LegacyMovement/MovementControllerBase.cs:68) to react in UI, SFX, VFX, or animation layers when the movement state changes. States are defined in [enum MovementState](Assets/LegacyMovement/MovementControllerBase.cs:14).

## Extending

- Derive from [class MovementControllerBase](Assets/LegacyMovement/MovementControllerBase.cs:51) to implement a different behavior model. Override [MovementControllerBase.Move(Vector2,bool)](Assets/LegacyMovement/MovementControllerBase.cs:109) and/or the request methods as needed.
- Use [class MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4) to externalize configurable parameters like dash.

## Notes

- All APIs are pure C# and do not depend on Unity Animator.
- The physics world auto‑creates the singleton when the first [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6) enables.