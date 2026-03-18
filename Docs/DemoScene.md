# Legacy 2D Character Framework — Demo Scene and Prefab

This guide walks you through building a clean demo scene and a reusable player prefab using the framework components.

## Goals
- Create a minimal scene that demonstrates grounded movement, jump, dash and animation
- Build a reusable player prefab wired to input and animation
- Provide clear defaults so buyers can verify quickly after import

## Prerequisites
- Unity 2020 LTS or newer
- This repository imported into a 2D project

## Create the scene
1. File > New Scene > 2D Scene
2. Save as DemoScene.unity in Assets/One Demo or Assets/Demo

### Add simple ground
- Create an empty GameObject named Ground
- Add [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
  - Size: 40 x 2
  - Offset: 0 x -2
- Optional: Add [class LegacyGround2D](Assets/LegacyPhysics2D/scripts/Components/LegacyGround2D.cs:12) and click Apply Settings
- Move Ground to position 0,0,0

### Add some platforms
- Duplicate Ground and rename to Platform1, Platform2
- For each:
  - Size: 6 x 1
  - Offsets to place at y=4 and y=8
  - Positions: -6,4 and 7,8

## Build the Player GameObject
1. Create empty GameObject named Player
2. Add components in this order:
   - [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
   - [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
   - [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13)
   - [class NextGenMovementController](Assets/LegacyMovement/NextGenMovementController.cs:28)
   - [class CustomAnimationManager](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:7)
   - [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:13)

### Recommended defaults
- LegacyCollider2D
  - Size: 1 x 2
  - Offset: 0 x 0
- LegacyPhysicsMotor
  - walkSpeed: 4
  - runSpeed: 8
  - acceleration: 40
  - deceleration: 60
  - airAcceleration: 20
  - airDeceleration: 8
  - airNoInputDecay: 3
  - jumpVelocity: 14
  - doubleJumpVelocity: 12
  - maxAirJumps: 1
  - fastFallSpeed: 30
  - groundedFriction: 0
  - crouchSpeedScale: 0.5
- NextGenMovementController
  - enableCrouch: true
  - enableDash: true
  - enableVariableJump: true

### MovementData asset
- Create via Assets > Create > LegacyFramework > Movement > Movement Data
- Assign to controller field [MovementControllerBase.movementData](Assets/LegacyMovement/MovementControllerBase.cs:60)
- Suggested values:
  - dashDuration: 0.2
  - dashDistance: 6
  - dashCooldown: 0.35
  - dashSpeedCurve: optional S-shaped curve

### CustomAnimationManager setup
- Add 3 quick placeholder animations if you lack art:
  - Idle: 1 frame
  - Walk: 2 frames cycling
  - Run: 2 frames cycling faster
  - Jump, Fall, Landing: 1 frame each
- Ensure names match the sample mapping in [BasicLegacyPlayerController.PlayAnimationForState(MovementState)](Assets/LegacyMovement/BasicLegacyPlayerController.cs:212) or change the string fields in that component header.

### Wire inputs
- BasicLegacyPlayerController uses:
  - A and D: horizontal movement
  - LeftShift: run
  - Space: jump
  - S: fast fall
  - LeftAlt or K: dash
- It auto-subscribes to [MovementControllerBase.OnStateChanged](Assets/LegacyMovement/MovementControllerBase.cs:68) in [BasicLegacyPlayerController.Awake](Assets/LegacyMovement/BasicLegacyPlayerController.cs:63)

## Make a reusable prefab
1. Drag Player from hierarchy to Assets/One Demo or Assets/Prefabs as LegacyPlayer.prefab
2. Keep scene instance as a variant if desired
3. Prefab should include:
   - Body, Collider, Motor, Controller, AnimationManager, BasicLegacyPlayerController
   - A reference to your MovementData asset

## Verification steps
- Press Play
- Observe velocity and grounded status on [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
- Confirm state changes in the Console or via GUI in [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:13)
- Try:
  - Walk and Run thresholds
  - Jump then release early to test variable jump [NextGenMovementController.NotifyJumpReleased()](Assets/LegacyMovement/NextGenMovementController.cs:68)
  - Tap S while falling to trigger [MovementControllerBase.RequestFastFall()](Assets/LegacyMovement/MovementControllerBase.cs:125)
  - Dash with LeftAlt or K using [NextGenMovementController.RequestDash(Vector2)](Assets/LegacyMovement/NextGenMovementController.cs:90)

## Diagram
```mermaid
flowchart TD
KeyboardInput --> BasicLegacyPlayerController --> NextGenMovementController --> LegacyPhysicsMotor --> LegacyBody2D --> LegacyPhysicsWorld
NextGenMovementController --> CustomAnimationManager
```

## Packaging notes
- Include this scene as DemoScene.unity
- Include LegacyPlayer.prefab under Assets/Prefabs
- Include [Setup Guide](Assets/Docs/SetupGuide.md:1), [README](Assets/Docs/README.md:1), [API Reference](Assets/Docs/APIReference.md:1), and [Troubleshooting](Assets/Docs/Troubleshooting.md:1)