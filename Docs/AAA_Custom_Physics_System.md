# Legacy 2D Physics System (Deterministic, Rigidbody-Free)

This document describes the physics engine that ships with the framework. It is the LegacyPhysics2D stack you see in this repository, not Volt or Box2D. It is kinematic, deterministic, and designed for platformers and 2D fighters.

RELATED FILES AND ENTRYPOINTS
- World singleton: [class LegacyPhysicsWorld](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:4)
- Fixed-step tick: [LegacyPhysicsWorld.Step(float)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:89)
- Body component: [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
- Collider (AABB): [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
- Broadphase grid: [class LP_SpatialHash](Assets/LegacyPhysics2D/scripts/Core/LP_SpatialHash.cs:4)
- Continuous collision: [LP_SweptAABB.Cast(...)](Assets/LegacyPhysics2D/scripts/Core/LP_SweptAABB.cs:6)
- Kinematic motion solver: [LP_KinematicController2D.Move(...)](Assets/LegacyPhysics2D/scripts/Core/LP_KinematicController2D.cs:9)
- Ground authoring helper: [class LegacyGround2D](Assets/LegacyPhysics2D/scripts/Components/LegacyGround2D.cs:4)
- Optional motor (gamefeel/tuning): [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13)
- Optional HUD (editor): Assets/LegacyPhysics2D/scripts/Debug/LegacyPhysicsDebugHUD.cs

Note: This system does not use Rigidbody2D or Unity’s built-in 2D physics. Motion is applied by velocity planning and a deterministic kinematic solver.

1) GOALS AND PILLARS

- Deterministic fixed tick (default 1/60) inside [LegacyPhysicsWorld](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:9)
- Pure kinematic approach (no RB2D), AABB colliders, swept tests, and slide/ground snap
- Fighter/platformer semantics: gravity, coyote/buffer (via higher layers), precise step/slope handling
- Lightweight API that integrates directly with movement controllers and custom animation

2) HIGH-LEVEL ARCHITECTURE

```mermaid
graph TB
    subgraph "Game"
        IN[Input]
        MV[Movement Controller / Motor]
        AN[Custom Animation]
    end

    subgraph "Legacy Physics Core"
        PW[LegacyPhysicsWorld]
        SP[LP_SpatialHash]
        NP[LP_SweptAABB (Narrowphase)]
        SL[LP_KinematicController2D (Slide/Snap)]
    end

    subgraph "Scene"
        B1[LegacyBody2D (Player)]
        B2[LegacyBody2D (Enemy)]
        G1[LegacyGround2D / static colliders]
    end

    IN --> MV
    MV --> PW
    AN --> PW

    B1 --> SP
    B2 --> SP
    G1 --> SP

    PW --> SP
    SP --> NP
    NP --> SL
    SL --> B1
    SL --> B2

    style PW fill:#ff6b6b,stroke:#fff,stroke-width:3px
    style NP fill:#4ecdc4,stroke:#fff,stroke-width:2px
    style SL fill:#45b7d1,stroke:#fff,stroke-width:2px
```

3) MODULES AND RESPONSIBILITIES

3.1 World — [class LegacyPhysicsWorld](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:4)
- Fixed timestep accumulator: [LegacyPhysicsWorld.fixedDeltaTime](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:9)
- Global gravity, slope limit, step offset, skin width
- Layer collision matrix (16×16) and static collider registry
- Hitstop/time scale support
- Entry points:
  - [LegacyPhysicsWorld.Step(float deltaTime)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:89)
  - [LegacyPhysicsWorld.Register(LegacyBody2D)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:226)
  - [LegacyPhysicsWorld.Unregister(LegacyBody2D)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:232)
  - [LegacyPhysicsWorld.RegisterStatic(LegacyCollider2D)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:237)

3.2 Body — [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
- Kinematic state: velocity, gravityScale, maxFallSpeed, damping
- Grounded property and ground normal
- Material for friction/restitution (LegacyPhysicsMaterial)
- Method: [LegacyBody2D.SetGrounded(bool, Vector2)](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:57)

3.3 Collider — [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
- AABB shape via size/offset
- Layer index, trigger flag
- Keeps [LegacyCollider2D.WorldAABB](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:14) updated and registers static colliders with the world
- Method: [LegacyCollider2D.RecalculateAABB()](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:46)

3.4 Broadphase — [class LP_SpatialHash](Assets/LegacyPhysics2D/scripts/Core/LP_SpatialHash.cs:4)
- Uniform grid for fast insertion/query
- API:
  - [LP_SpatialHash.Insert(...)](Assets/LegacyPhysics2D/scripts/Core/LP_SpatialHash.cs:20)
  - [LP_SpatialHash.Query(...)](Assets/LegacyPhysics2D/scripts/Core/LP_SpatialHash.cs:33)

3.5 Narrowphase — [LP_SweptAABB.Cast(...)](Assets/LegacyPhysics2D/scripts/Core/LP_SweptAABB.cs:6)
- Swept AABB versus expanded target (Minkowski sum)
- Returns time of impact and approximate contact normal

3.6 Solver — [LP_KinematicController2D.Move(...)](Assets/LegacyPhysics2D/scripts/Core/LP_KinematicController2D.cs:9)
- Pre-pass penetration resolve (spawn correction)
- Swept test, move to contact, slide along plane, optional ground snap and stabilization
- Honors slope limit, skin width, and material friction/restitution

3.7 Authoring helper — [class LegacyGround2D](Assets/LegacyPhysics2D/scripts/Components/LegacyGround2D.cs:4)
- Quickly create static ground using [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
- Registers as static at runtime via collider’s OnEnable

4) FIXED TIMESTEP

- The world accumulates deltaTime and steps at [LegacyPhysicsWorld.fixedDeltaTime](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:9)
- Default is 1/60 s
- Hitstop/timeScale modify accumulation but keep deterministic stepping

5) GRAVITY AND MOTION ORDER

Per fixed tick in [LegacyPhysicsWorld](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:148):
1. Apply gravity to non-grounded bodies
2. Clamp fall speed to [LegacyBody2D.maxFallSpeed](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:17)
3. Compute desiredDelta = velocity × dt
4. Call [LP_KinematicController2D.Move(...)](Assets/LegacyPhysics2D/scripts/Core/LP_KinematicController2D.cs:9)
5. Publish grounded state and adjust small residual motion

6) COLLISION RESOLUTION (SWEEP, SLIDE, SNAP)

```mermaid
flowchart TD
    A[desiredDelta] --> B{Broadphase hits?}
    B -- No --> C[Translate to target position]
    B -- Yes --> D[LP_SweptAABB.Cast]
    D --> E{Collision?}
    E -- No --> C
    E -- Yes --> F[Move to contact + skin]
    F --> G[Project remaining along plane]
    G --> H{Ground snap/stabilize?}
    H -- Yes --> I[Snap to top]
    H -- No --> J[Finish]
```

- Skin width: [LegacyPhysicsWorld.skinWidth](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:11)
- Slope limit: [LegacyPhysicsWorld.slopeLimitDeg](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:13)
- Step/iteration cap: [LegacyPhysicsWorld.maxSolverIterations](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:14)

7) LAYERS AND MATERIALS

- 16×16 collision matrix: [LegacyPhysicsWorld.LayerCollides(...)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:273)
- Material influence (friction/restitution) applied in solver when grounded

8) API SURFACE (PRIMARY)

World
- [LegacyPhysicsWorld.Step(float deltaTime)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:89)
- [LegacyPhysicsWorld.Register(LegacyBody2D)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:226)
- [LegacyPhysicsWorld.Unregister(LegacyBody2D)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:232)
- [LegacyPhysicsWorld.RegisterStatic(LegacyCollider2D)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:237)
- [LegacyPhysicsWorld.Broadphase](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:49) (property)

Body/Collider
- [LegacyBody2D.SetGrounded(bool, Vector2)](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:57)
- [LegacyCollider2D.RecalculateAABB()](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:46)

Kinematic
- [LP_KinematicController2D.Move(LegacyPhysicsWorld, LegacyBody2D, Vector2)](Assets/LegacyPhysics2D/scripts/Core/LP_KinematicController2D.cs:9)
- [LP_SweptAABB.Cast(in LP_AABB, in Vector2, in LP_AABB, out float, out Vector2)](Assets/LegacyPhysics2D/scripts/Core/LP_SweptAABB.cs:6)

Motor (optional higher-level)
- [LegacyPhysicsMotor.Move(float,bool)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:181)
- [LegacyPhysicsMotor.RequestJump()](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:187)
- [LegacyPhysicsMotor.RequestFastFall()](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:189)
- [LegacyPhysicsMotor.CutJump(float)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:224)

9) EDITOR AND DEBUGGING

- Optional HUD: Assets/LegacyPhysics2D/scripts/Debug/LegacyPhysicsDebugHUD.cs reads [LegacyPhysicsWorld](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:4) instrumentation
- Gizmos: [LegacyGround2D](Assets/LegacyPhysics2D/scripts/Components/LegacyGround2D.cs:55) draws shape; [LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:46) keeps AABB current

10) INTEGRATION WITH MOVEMENT

Typical control path each frame (from your controller or motor):
- Compute horizontal intent and run toggle
- Call [LegacyPhysicsMotor.Move(float,bool)](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:181) or set [LegacyBody2D.velocity](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:14)
- Request jump via [LegacyPhysicsMotor.RequestJump()](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:187)
- Request fast-fall via [LegacyPhysicsMotor.RequestFastFall()](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:189)
- The world tick applies gravity, clamps, and runs the kinematic solver

11) PERFORMANCE NOTES (TARGETS)

- Spatial hash insert/query: O(k) per collider neighborhood
- Practical scenes (100 bodies + static ground): sub-millisecond broadphase on mid-tier PC
- Narrowphase and solver are bounded by [LegacyPhysicsWorld.maxSolverIterations](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:14)

12) CONFIGURATION

- Tuning is primarily done on:
  - [LegacyPhysicsWorld.fixedDeltaTime](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:9)
  - [LegacyPhysicsWorld.gravity](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:10)
  - [LegacyPhysicsWorld.skinWidth](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:11)
  - [LegacyPhysicsWorld.stepOffset](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:12)
  - [LegacyPhysicsWorld.slopeLimitDeg](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:13)
  - [LegacyPhysicsWorld.maxSolverIterations](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:14)
- Body-level motion feel:
  - [LegacyBody2D.gravityScale](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:15)
  - [LegacyBody2D.maxFallSpeed](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:17)
  - [LegacyBody2D.linearDamping](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:18)
  - Material friction/restitution via LegacyPhysicsMaterial

13) MIGRATION (Rigidbody2D → LegacyPhysics2D)

1) Remove Rigidbody2D/Collider2D from characters
2) Add:
   - [class LegacyBody2D](Assets/LegacyPhysics2D/scripts/Components/LegacyBody2D.cs:6)
   - [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4)
3) Optionally add [class LegacyPhysicsMotor](Assets/LegacyPhysics2D/scripts/Integration/LegacyPhysicsMotor.cs:13) for acceleration/jump/air control convenience
4) Use a movement controller to set velocity/intents; do not move transforms directly
5) Author ground with [class LegacyGround2D](Assets/LegacyPhysics2D/scripts/Components/LegacyGround2D.cs:4) or add [class LegacyCollider2D](Assets/LegacyPhysics2D/scripts/Components/LegacyCollider2D.cs:4) to platforms

14) REFERENCE PSEUDOCODE

World step (simplified)
```csharp
// See: LegacyPhysicsWorld
void Step(float deltaTime) // [LegacyPhysicsWorld.Step(float)](Assets/LegacyPhysics2D/scripts/Core/LegacyPhysicsWorld.cs:89)
{
    // accumulate dt, run fixed ticks
    // each fixed tick:
    // 1) rebuild broadphase from static + dynamic AABBs
    // 2) apply gravity/clamps to bodies
    // 3) LP_KinematicController2D.Move(world, body, body.velocity * fixedDt)
}
```

Kinematic move (simplified)
```csharp
// See: LP_KinematicController2D.Move
void Move(LegacyPhysicsWorld world, LegacyBody2D body, Vector2 desiredDelta) // [LP_KinematicController2D.Move(...)](Assets/LegacyPhysics2D/scripts/Core/LP_KinematicController2D.cs:9)
{
    // penetration pre-pass
    // swept tests to earliest contact (LP_SweptAABB.Cast)
    // move to contact, add skin, project remaining along plane
    // ground snap and stabilization, publish grounded flag
}
```

Swept test (simplified)
```csharp
// See: LP_SweptAABB.Cast
bool Cast(LP_AABB mover, Vector2 vel, LP_AABB target, out float toi, out Vector2 normal) // [LP_SweptAABB.Cast(...)](Assets/LegacyPhysics2D/scripts/Core/LP_SweptAABB.cs:6)
{
    // Minkowski-expanded AABB ray test against target, return earliest time of impact and separating normal
}
```

15) SHIP-READY CHECKLIST

- Zero dependency on Unity Rigidbody2D
- Deterministic fixed tick
- Broadphase + narrowphase + slide/snap solver
- Ground and slope support with limits and skin
- Clear API to plug into your movement/animation systems

This is the authoritative overview of the LegacyPhysics2D engine included with the framework.