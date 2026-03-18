using UnityEngine;

[CreateAssetMenu(fileName = "MovementData", menuName = "Movement/Movement Data")]
public class MovementData : ScriptableObject
{
    [Header("=== GROUND MOVEMENT ===")]
    [Range(0, 20)] public float walkSpeed = 4f;
    [Range(0, 30)] public float runSpeed = 8f;
    [Range(0, 40)] public float sprintSpeed = 12f;
    public float acceleration = 10f;
    public float deceleration = 15f;
    public float turnSpeed = 20f;
    public AnimationCurve accelerationCurve;

    [Header("=== JUMP SYSTEM ===")]
    [Range(0, 50)] public float jumpHeight = 4f;
    [Range(0, 1)] public float jumpDuration = 0.4f; // informational
    public int maxAirJumps = 1;
    public float doubleJumpHeight = 3.5f;
    public bool variableJumpHeight = true;
    public float jumpBufferTime = 0.1f;
    public float coyoteTime = 0.1f;
    public AnimationCurve jumpCurve;

    [Header("=== AIR MOVEMENT ===")]
    public float airSpeed = 3f;
    public float airAcceleration = 8f;
    public float maxFallSpeed = 20f;
    public float fastFallSpeed = 30f;
    public float gravityScale = 1f;
    public float floatGravityMultiplier = 0.5f;

    [Header("=== DASH SYSTEM ===")]
    public float dashDistance = 5f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 0.5f;
    public int maxAirDashes = 1;
    public AnimationCurve dashSpeedCurve;
    public bool dashThroughEnemies = false;
    public bool invulnerableDuringDash = false;

    [Header("=== ADVANCED MOVEMENT ===")]
    public bool canWallJump = true;
    public bool canWallSlide = true;
    public bool canLedgeGrab = true;
    public bool canCrouch = true;
    public bool canCrawl = false;
    public bool canFly = false;
    public float flightSpeed = 6f;
    public float flightDuration = 5f;

    [Header("=== PHYSICS (Info) ===")]
    public float mass = 1f;
    public float linearDrag = 0f;
    public float angularDrag = 0.05f;
    public PhysicsMaterial2D physicsMaterial; // Not used by LegacyPhysics; kept for data parity

    [Header("=== COLLISION (Info) ===")]
    public LayerMask groundLayer;
    public LayerMask wallLayer;
    public LayerMask ceilingLayer;
    public float groundCheckRadius = 0.1f;
    public Vector2 groundCheckOffset;
    public float wallCheckDistance = 0.5f;
    public float ledgeCheckDistance = 1f;
}