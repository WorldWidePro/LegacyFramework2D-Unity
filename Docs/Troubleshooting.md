# Legacy 2D Character Framework — Troubleshooting

This guide lists common issues and fixes. All tips link to exact code so you can verify quickly.

## Build and compile issues

### CS0246 Type or namespace not found
- Symptom: Errors mention MovementControllerBase, MovementState, MovementStateMachine or MovementData.
- Fix: Ensure [file MovementControllerBase.cs](Assets/LegacyMovement/MovementControllerBase.cs:1) exists in your project. It defines
  - [class MovementControllerBase](Assets/LegacyMovement/MovementControllerBase.cs:51)
  - [enum MovementState](Assets/LegacyMovement/MovementControllerBase.cs:14)
  - [class MovementStateMachine](Assets/LegacyMovement/MovementControllerBase.cs:30)
  - [class MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4)

### CS0115 No suitable method found to override
- Symptom: In [class NextGenMovementController](Assets/LegacyMovement/NextGenMovementController.cs:28) errors reference Update, Move, RequestJump, RequestFastFall overrides.
- Fix: Confirm base method signatures exist in [class MovementControllerBase](Assets/LegacyMovement/MovementControllerBase.cs:51):
  - [MovementControllerBase.Update()](Assets/LegacyMovement/MovementControllerBase.cs:102)
  - [MovementControllerBase.Move(Vector2,bool)](Assets/LegacyMovement/MovementControllerBase.cs:109)
  - [MovementControllerBase.RequestJump()](Assets/LegacyMovement/MovementControllerBase.cs:119)
  - [MovementControllerBase.RequestFastFall()](Assets/LegacyMovement/MovementControllerBase.cs:125)

### ASMDEF or namespace conflicts
- Symptom: Scripts compile in one project but not another.
- Fixes:
  - Remove or align assembly definitions so Movement, Physics2D and Animation compile in the same assembly.
  - Avoid adding custom namespaces unless you propagate them to all related files.

### Missing method/property on physics types
- Symptom: Motor calls fail on body/collider.
- Verify you have:
  - [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
  - [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
  - [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13)

## Scene/runtime issues

### Player does not move
- Checklist:
  - Your input code calls [MovementControllerBase.Move(Vector2,bool)](Assets/LegacyMovement/MovementControllerBase.cs:109) every frame.
  - [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13) is on the GameObject with [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6).
  - Body velocity updates in Inspector when pressing Play.
  - Confirm collider size roughly matches sprite. Adjust in [LegacyCollider2D.size](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:7).

### No jump or double jump
- Ensure your input calls [MovementControllerBase.RequestJump()](Assets/LegacyMovement/MovementControllerBase.cs:119).
- Check jump fields on [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:26).
- For variable jump height, call [NextGenMovementController.NotifyJumpReleased()](Assets/LegacyMovement/NextGenMovementController.cs:68) on key-up.

### Dash does nothing
- Assign a [MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4) asset to the controller.
- Set reasonable values (duration ~0.2, distance ~6, cooldown ~0.35).
- Call [NextGenMovementController.RequestDash(Vector2)](Assets/LegacyMovement/NextGenMovementController.cs:90).

### Fast-fall not triggering
- You must be airborne and falling. Call [MovementControllerBase.RequestFastFall()](Assets/LegacyMovement/MovementControllerBase.cs:125).
- Tune fastFallSpeed on [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:36).

### Crouch speed not changing
- Call [NextGenMovementController.SetCrouch(bool)](Assets/LegacyMovement/NextGenMovementController.cs:75).
- Adjust crouchSpeedScale in [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:47).

### Grounded detection oddities
- Confirm your ground objects use [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4).
- For static ground, you can add [class LegacyGround2D](Assets/LegacyPhysics2D/scripts/Components/LegacyGround2D.cs:12) which configures a collider and registers it correctly.

### Physics world missing or duplicated
- The world is auto-created by [class LegacyBody2D.OnEnable](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:42).
- If you manually place a LegacyPhysicsWorld prefab, ensure you only have one active at runtime.

## Animation issues

### Clips do not play or mismatch names
- The sample maps states in [BasicLegacyPlayerController.PlayAnimationForState(MovementState)](Assets/LegacyMovement/BasicLegacyPlayerController.cs:212).
- Either match your clip names to Idle, Walk, Run, Jump, Fall, Landing or set the string fields in [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:19).
- For Animator-free playback, verify [class CustomAnimationManager](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:7) is present.

### Animation shows but frame stays on first frame
- The driver forces a prime next frame: see [BasicLegacyPlayerController.PrimeNextFrame()](Assets/LegacyMovement/BasicLegacyPlayerController.cs:99).
- Ensure your animation has frames and sprites assigned in the CustomAnimationManager inspector.

## Verification tips

- Add [class EditorTestMovementDriver](Assets/LegacyMovement/NextGenMovementController.cs:317) on the same GameObject for quick sanity checks in editor.
- Watch velocity and grounded flags on [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6) while playing.
- Log state changes by subscribing to [MovementControllerBase.OnStateChanged](Assets/LegacyMovement/MovementControllerBase.cs:68).

## When filing a support ticket
Include:
- Unity version
- Exact first Console error message with file and line
- Short video or GIF of the problem (if runtime)
- Screenshot of the Player GameObject inspector
- The values of motor fields from [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:19)