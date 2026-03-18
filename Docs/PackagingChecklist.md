# Legacy 2D Character Framework — Gumroad Packaging Checklist

Use this checklist to prepare a clean, professional package for Gumroad. Follow the steps in order.

## 1) Sanity pass in a fresh Unity project
- Create a new empty 2D project
- Import your framework folders from disk:
  - Assets/LegacyPhysics2D
  - Assets/LegacyMovement
  - Assets/LegacyAnimationSystem
  - Assets/Docs
  - Assets/One Demo (if present) or your demo/prefabs folder
- Confirm the Console shows 0 errors
- Open the demo scene described in [Assets/Docs/DemoScene.md](Assets/Docs/DemoScene.md:1) and press Play

## 2) Verify core functionality
- Movement: Walk, Run, Jump, Double‑jump, Fast‑fall, Crouch (if enabled), Dash
- State changes: Subscribe to [MovementControllerBase.OnStateChanged](Assets/LegacyMovement/MovementControllerBase.cs:68) to see events fire
- Animation: With [class CustomAnimationManager](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:7) installed, Idle/Walk/Run/Jump/Fall/Landing play as expected

## 3) File and folder structure to include
Required
- Assets/LegacyPhysics2D
- Assets/LegacyMovement
- Assets/LegacyAnimationSystem
- Assets/Docs
- Assets/One Demo or Assets/Prefabs (if you provide a demo/prefab)

Optional
- CHANGELOG.md (project root or Assets/Docs)
- Example art/sprites with clear license

Exclude
- Library, Temp, Logs, Obj, UserSettings
- ProjectSettings unless you intentionally ship them (not recommended)
- Any .meta collisions with your private project files

## 4) Documentation set
Ensure these files exist and open without errors:
- [Assets/Docs/README.md](Assets/Docs/README.md:1)
- [Assets/Docs/SetupGuide.md](Assets/Docs/SetupGuide.md:1)
- [Assets/Docs/APIReference.md](Assets/Docs/APIReference.md:1)
- [Assets/Docs/Troubleshooting.md](Assets/Docs/Troubleshooting.md:1)
- [Assets/Docs/DemoScene.md](Assets/Docs/DemoScene.md:1)
- [Assets/Docs/PackagingChecklist.md](Assets/Docs/PackagingChecklist.md:1)
- [Assets/Docs/LicensingSupport.md](Assets/Docs/LicensingSupport.md:1)

## 5) Prefab and demo
- Provide LegacyPlayer.prefab configured with:
  - [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
  - [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
  - [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13)
  - [class NextGenMovementController](Assets/LegacyMovement/NextGenMovementController.cs:28)
  - [class CustomAnimationManager](Assets/LegacyAnimationSystem/CustomAnimationManager.cs:7)
  - [class BasicLegacyPlayerController](Assets/LegacyMovement/BasicLegacyPlayerController.cs:13)
- Include a MovementData asset created via [CreateAssetMenu](Assets/LegacyMovement/MovementControllerBase.cs:4) and assign it on the prefab
- Include a simple demo scene following [Assets/Docs/DemoScene.md](Assets/Docs/DemoScene.md:1)

## 6) Version and changelog
- Set version 1.0.0 for first release
- Maintain a changelog section in [Assets/Docs/README.md](Assets/Docs/README.md:1) or add a top‑level CHANGELOG.md

## 7) Licensing and support
- Fill out [Assets/Docs/LicensingSupport.md](Assets/Docs/LicensingSupport.md:1) with your handle/email and support scope
- If you include third‑party art, include its license files and attribution

## 8) Export the UnityPackage
- In Unity: Assets > Export Package…
- Select only:
  - Assets/LegacyPhysics2D
  - Assets/LegacyMovement
  - Assets/LegacyAnimationSystem
  - Assets/Docs
  - Assets/One Demo or Assets/Prefabs (optional)
- Ensure Include Dependencies is ON so .meta files are exported
- Save as Legacy2DCharacterFramework_v1.0.0.unitypackage

## 9) Gumroad listing tips
- Title: Legacy 2D Character Framework (Unity)
- Price: 99 USD
- Description bullets:
  - Custom 2D physics with kinematic controller
  - Clean movement state machine and animator‑free animation
  - Dash, fast‑fall, crouch, variable jump, double‑tap run
  - Plug‑and‑play prefab + demo scene
  - Full source, documented APIs, troubleshooting guide
- Upload files:
  - The .unitypackage
  - A ZIP including this Docs folder if you want docs outside Unity
  - 2–4 short GIFs demonstrating movement and animation
- Add a PDF of the README if desired (export Markdown to PDF)

## 10) Final smoke test
- Import the exported .unitypackage into a brand‑new empty 2D project
- Open the demo scene, press Play, verify no compile or runtime errors
- Submit the package to Gumroad