# Legacy 2D Character Framework — Open Source

A custom physics engine, animation manager, and combat system inspired by MUGEN and Mortal Kombat. This framework solves the problems of Unity's Animator manager's non-deterministic animation, making animation and movement smooth and reliable for your game projects.

## Highlights
- Deterministic 2D kinematic physics with custom world
- State-driven movement and clean animation switching
- Animator-free sprite animation manager
- Drop-in sample player controller and editor test driver
- Dash, fast-fall, crouch, variable jump, double-tap run

## Contents
- Assets/LegacyPhysics2D
- Assets/LegacyMovement
- Assets/LegacyAnimationSystem
- Assets/Docs

## Core classes
- [class NextGenMovementController](Assets/LegacyMovement/NextGenMovementController.cs:28)
- [class MovementControllerBase](Assets/LegacyMovement/MovementControllerBase.cs:51)
- [class MovementStateMachine](Assets/LegacyMovement/MovementControllerBase.cs:30)
- [enum MovementState](Assets/LegacyMovement/MovementControllerBase.cs:14)
- [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13)
- [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
- [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
- [class CustomAnimationManager](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:7)
- [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:13)
- [class MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4)

## Installation
1. Import this package into a Unity 2D project.
2. Open the included setup guide: [Assets/Docs/SetupGuide.md](Assets/Docs/SetupGuide.md)
3. Follow Quick start to add components and create a Movement Data asset.

## Quick start summary
- Create GameObject "Player" and add components in order:
  - [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
  - [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
  - [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13)
  - [class NextGenMovementController](Assets/LegacyMovement/NextGenMovementController.cs:28)
- Create and assign [class MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4)
- Optionally add [class CustomAnimationManager](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:7) and [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:13)
- Press Play: A/D move, Space jump, LeftShift run, LeftAlt or K dash

## Public API (entry points)
Movement calls your input layer should use:
- [MovementControllerBase.Move(Vector2,bool)](Assets/LegacyMovement/MovementControllerBase.cs:109)
- [MovementControllerBase.RequestJump()](Assets/LegacyMovement/MovementControllerBase.cs:119)
- [MovementControllerBase.RequestFastFall()](Assets/LegacyMovement/MovementControllerBase.cs:125)
- [NextGenMovementController.NotifyJumpReleased()](Assets/LegacyMovement/NextGenMovementController.cs:68)
- [NextGenMovementController.RequestDash(Vector2)](Assets/LegacyMovement/NextGenMovementController.cs:90)
- [NextGenMovementController.SetCrouch(bool)](Assets/LegacyMovement/NextGenMovementController.cs:75)

Properties/events you can read:
- [MovementControllerBase.CurrentState](Assets/LegacyMovement/MovementControllerBase.cs:70)
- [MovementControllerBase.IsGrounded](Assets/LegacyMovement/MovementControllerBase.cs:72)
- [MovementControllerBase.Velocity](Assets/LegacyMovement/MovementControllerBase.cs:74)
- [MovementControllerBase.OnStateChanged](Assets/LegacyMovement/MovementControllerBase.cs:68)

Motor helpers:
- [LegacyPhysicsMotor.Move(float,bool)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:181)
- [LegacyPhysicsMotor.RequestJump()](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:187)
- [LegacyPhysicsMotor.RequestFastFall()](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:189)
- [LegacyPhysicsMotor.CutJump(float)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:224)
- [LegacyPhysicsMotor.OverrideHorizontalSpeed(float)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:199)
- [LegacyPhysicsMotor.OverrideVerticalSpeed(float)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:205)

## Compatibility
- Tested on Unity 2020 LTS+ on Windows and macOS
- Pure C#; no third-party dependencies

## Demo and testing
- Use the optional [class EditorTestMovementDriver](Assets/LegacyMovement/NextGenMovementController.cs:317) in editor for quick testing
- Basic keyboard driver: [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:13)

## Animator-free animation
- Drive states to clip names via [BasicLegacyPlayerController.PlayAnimationForState(MovementState)](Assets/LegacyMovement/BasicLegacyPlayerController.cs:212)
- Or call [CustomAnimationManager.Play](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:503) directly

## Troubleshooting quick tips
- CS0246 or CS0115 about movement types: ensure [file MovementControllerBase.cs](Assets/LegacyMovement/MovementControllerBase.cs:1) exists
- No movement: ensure your input script calls [MovementControllerBase.Move(Vector2,bool)](Assets/LegacyMovement/MovementControllerBase.cs:109) each frame
- Dash not triggering: assign [MovementData](Assets/LegacyMovement/MovementControllerBase.cs:4) and enableDash in controller
- Animation not changing: match clip names or adjust fields on [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:19)

## Versioning
- Semantic versions: MAJOR.MINOR.PATCH
- Changelog is maintained in this README and the package release notes

## Changelog
- 1.0.0 — Initial public release

## License and usage
- This framework is open source and free to use in your game projects.
- You may include and use this framework in unlimited personal or commercial Unity projects.
- You may modify the source code for use in your own games or internal tools.
- You may NOT sell or redistribute this source code as a standalone framework, asset, or template.
- Attribution is not required, but appreciated.

## Support
- Open the code links to understand expected usage
- For issues, capture Unity Console errors and the first offending file/line and follow the Troubleshooting section

## Architecture Diagram
```mermaid
flowchart TB
    subgraph Input
        KB[Keyboard/Input System]
    end
    
    subgraph Movement
        NMC[NextGenMovementController]
        MCB[MovementControllerBase]
        MSM[MovementStateMachine]
    end
    
    subgraph Physics
        LPM[LegacyPhysicsMotor]
        LB2[LegacyBody2D]
        LC2[LegacyCollider2D]
        LPW[LegacyPhysicsWorld]
    end
    
    subgraph Animation
        CAM[CustomAnimationManager]
        AD[AnimationData]
        AP[AnimationPoolManager]
    end
    
    subgraph Combat
        HS[HealthSystem]
        HB[Hitbox]
    end
    
    KB --> NMC
    NMC --> MCB
    MCB --> MSM
    MSM --> LPM
    LPM --> LB2
    LB2 --> LC2
    LC2 --> LPW
    NMC --> CAM
    CAM --> AD
    CAM --> AP
    MCB --> HS
    HS --> HB
```

This diagram shows how the framework flows from input to physics simulation and animation.

## File map
- Player controller: [Assets/LegacyMovement/NextGenMovementController.cs](Assets/LegacyMovement/NextGenMovementController.cs:1)
- Physics motor: [Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:1)
- Body/Collider: [Assets/LegacyPhysics2D/scripts/Components](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:1)
- Animation manager: [Assets/LegacyAnimationSystem/CustomAnimationManager.cs](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:1)
- Docs: [Assets/Docs](Assets/Docs/SetupGuide.md:1)

## Next steps
- Read the full [Setup Guide](Assets/Docs/SetupGuide.md:1)
- Explore API reference (coming in this Docs folder)
- Drop the included components into your character prefab and iterate
