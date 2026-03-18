# Legacy 2D Character Framework — Setup Guide

This guide explains how to install, configure and drive the framework you can ship on Gumroad. It references concrete classes and files in this repo so you can click through as you follow along.

## What you get
- Character controller built on top of a lightweight custom physics stack
- Animator-free 2D animation pipeline
- Clean movement state machine for predictable animation switching

## Key components
- [class NextGenMovementController](Assets/LegacyMovement/NextGenMovementController.cs:28) extends [class MovementControllerBase](Assets/LegacyMovement/MovementControllerBase.cs:51)
- [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13) drives velocity on [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
- [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4) holds the AABB used by the physics world
- [enum MovementState](Assets/LegacyMovement/MovementControllerBase.cs:14) flows through [class MovementStateMachine](Assets/LegacyMovement/MovementControllerBase.cs:30)
- [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:13) is an optional sample input + animation driver
- [class CustomAnimationManager](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:7) plays sprite animations without Animator

## Requirements
- Unity 2020 LTS or newer recommended
- 2D project template or any project with the standard 2D renderer

## Folder layout
- Assets/LegacyPhysics2D/ — physics world, body, collider
- Assets/LegacyMovement/ — movement base and next-gen controller
- Assets/LegacyAnimationSystem/ — animator-free animation manager
- Assets/Docs/ — this setup guide and related docs

## Quick start in a new scene
1. Create an empty GameObject named Player.
2. Add components in this order:
   - [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
   - [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4) and set Size to roughly 1x2
   - [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13)
   - [class NextGenMovementController](Assets/LegacyMovement/NextGenMovementController.cs:28)
   - Optional: [class CustomAnimationManager](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:7)
   - Optional: [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:13) for keyboard testing
3. Create movement data asset via Assets > Create > LegacyFramework > Movement > Movement Data then assign it to the NextGenMovementController field [MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4).
4. Press Play. Use A/D to move, Space to jump, LeftShift to run. If you added BasicLegacyPlayerController it will also flip sprites and play clips.

## How it works
- Your input layer calls [NextGenMovementController.Move(Vector2,bool)](Assets/LegacyMovement/NextGenMovementController.cs:181) each frame
- Jump uses [NextGenMovementController.RequestJump()](Assets/LegacyMovement/NextGenMovementController.cs:234) and optional variable height with [NextGenMovementController.NotifyJumpReleased()](Assets/LegacyMovement/NextGenMovementController.cs:68)
- Fast fall uses [NextGenMovementController.RequestFastFall()](Assets/LegacyMovement/NextGenMovementController.cs:101)
- Dash uses [NextGenMovementController.RequestDash(Vector2)](Assets/LegacyMovement/NextGenMovementController.cs:90)
- Crouch uses [NextGenMovementController.SetCrouch(bool)](Assets/LegacyMovement/NextGenMovementController.cs:75)

## Data driven dash
- Edit the [MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4) asset to control duration, distance and cooldown
- Optional dash speed shaping through AnimationCurve field dashSpeedCurve

## State machine and animation
- The controller maintains [enum MovementState](Assets/LegacyMovement/MovementControllerBase.cs:14) via a private state machine
- Subscribe to [MovementControllerBase.OnStateChanged](Assets/LegacyMovement/MovementControllerBase.cs:68) to react in custom drivers
- The sample driver maps states to clip names in [BasicLegacyPlayerController.PlayAnimationForState(MovementState)](Assets/LegacyMovement/BasicLegacyPlayerController.cs:212)

## Minimal code example

```csharp
public class MyInputDriver : MonoBehaviour
{
    public NextGenMovementController ctrl; // drag from scene

    void Update()
    {
        float x = Input.GetAxisRaw("Horizontal");
        bool run = Input.GetKey(KeyCode.LeftShift);

        ctrl.Move(new Vector2(Mathf.Sign(x), 0f), run);

        if (Input.GetKeyDown(KeyCode.Space))
            ctrl.RequestJump();
        if (Input.GetKeyUp(KeyCode.Space))
            ctrl.NotifyJumpReleased();
        if (Input.GetKeyDown(KeyCode.S))
            ctrl.RequestFastFall();
    }
}
```

## Diagram

```mermaid
flowchart LR
Input --> BasicLegacyPlayerController --> NextGenMovementController --> LegacyPhysicsMotor --> LegacyBody2D --> LegacyPhysicsWorld
```

## Animation manager setup
1. Add [class CustomAnimationManager](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:7) to the same GameObject as the controller.
2. Create animations in the inspector. Name them Idle, Walk, Run, Jump, Fall, Landing or your own names.
3. If you use custom names, change the string fields in [BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:20).
4. On Start the sample driver primes Idle and plays state based clips automatically.

## Tuning movement
- Walk, run and acceleration are on the motor: see fields in [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:19)
- Jump velocities and air control are also on the motor
- Dash settings live in [MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4) and are read by [class NextGenMovementController](Assets/LegacyMovement/NextGenMovementController.cs:28)

## Optional editor test driver
- For quick validation without any custom input, enable [class EditorTestMovementDriver](Assets/LegacyMovement/NextGenMovementController.cs:317) in the editor
- It listens to A, D, Space, LeftShift, LeftControl, C, LeftAlt, K and calls controller APIs directly
- Remove it before shipping your game

## Ground and world
- The physics world singleton is created automatically when the first [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6) enables, see LegacyPhysicsWorld
- Colliders without bodies are registered as static by [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)

## Common pitfalls
- If you see CS0246 or CS0115 about movement types, ensure [file MovementControllerBase.cs](Assets/LegacyMovement/MovementControllerBase.cs:1) exists in your project
- If your player does not move, confirm your input driver calls [MovementControllerBase.Move(Vector2,bool)](Assets/LegacyMovement/MovementControllerBase.cs:109) each frame
- If animation does not change, verify your clip names match or adjust mapping fields in [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:19)
- If dash does nothing, make sure a [MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4) asset is assigned and enableDash is true

## Shipping checklist
- Remove editor only helpers like [class EditorTestMovementDriver](Assets/LegacyMovement/NextGenMovementController.cs:317)
- Include this Docs folder and a prefab or scene with a working Player
- Verify licensing of any art you bundle
- Write your Gumroad description with features, controls and Unity version tested

## Support
- For integration help, open the provided demo scene or read the code at [class NextGenMovementController](Assets/LegacyMovement/NextGenMovementController.cs:28) and [class MovementControllerBase](Assets/LegacyMovement/MovementControllerBase.cs:51)