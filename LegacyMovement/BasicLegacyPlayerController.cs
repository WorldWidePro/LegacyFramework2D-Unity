using System;
using UnityEngine;

/// <summary>
/// BasicLegacyPlayerController
/// - Minimal input + animation driver using LegacyPhysics2D + NextGenMovementController
/// - Only basic states: Idle, Walk, Run, Jump, Fall, Land
/// - No crouch, dash, air specials, or advanced features
/// - Uses CustomAnimationManager (Animator-free)
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("LegacyFramework/Player/Basic Legacy Player Controller (Idle/Walk/Run/Jump/Fall/Land)")]
public class BasicLegacyPlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NextGenMovementController movement;   // required
    [SerializeField] private CustomAnimationManager anim;          // required

    [Header("Clip Names (override here if your assets use different names)")]
    [SerializeField] private string idleClipName = "Idle";
    [SerializeField] private string walkClipName = "Walk";
    [SerializeField] private string runClipName = "Run";
    [SerializeField] private string jumpClipName = "Jump";
    [SerializeField] private string fallClipName = "Fall";
    [SerializeField] private string landClipName = "Landing";

    [Header("Input")]
    public KeyCode leftKey = KeyCode.A;
    public KeyCode rightKey = KeyCode.D;
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode runModifierKey = KeyCode.LeftShift;

    [Header("Run (Double Tap & Hold)")]
    public bool enableDoubleTapRun = true;
    public float doubleTapThreshold = 0.20f;

    [Header("Debug")]
    public bool showDebug = false;
    [Tooltip("Verbose console logs for state transitions and animation requests.")]
    public bool diagnosticLogs = true;
    [Tooltip("Logs around animation Play/PlayFromFrame calls.")]
    public bool animationDebug = true;
    public bool draggableDebugWindow = true;
    public Rect debugWindowRect = new Rect(10, 10, 360, 200);

    // Internal input state
    private float horizontal;
    private bool runHeld;
    private bool jumpDown;
    private bool jumpUp;

    // Double-tap tracking
    private float lastTapTimeRight;
    private float lastTapTimeLeft;
    private bool runToggleRight;
    private bool runToggleLeft;
    private bool isRunningToggle; // double‑tap run state

    // Animation cache
    private string lastAnim = null;
    private float facingSign = 1f;

    private void Awake()
    {
        if (movement == null) movement = GetComponent<NextGenMovementController>();
        if (movement == null) movement = GetComponentInChildren<NextGenMovementController>();

        if (anim == null) anim = GetComponent<CustomAnimationManager>();
        if (anim == null) anim = GetComponentInChildren<CustomAnimationManager>();

        if (movement != null)
        {
            movement.OnStateChanged += HandleStateChanged;
        }
    }

    private void OnDestroy()
    {
        if (movement != null)
            movement.OnStateChanged -= HandleStateChanged;
    }

    private void Start()
    {
        if (anim != null)
        {
            // Prime visible frame and schedule one-frame delayed prime
            anim.Play(idleClipName, true);
            lastAnim = idleClipName;
            if (animationDebug)
            {
                var names = anim.GetAvailableAnimationNames();
                Debug.Log($"[BasicLegacyPlayerController] Available animations on start: {(names != null ? string.Join(", ", names) : "<none>")}");
            }
            StartCoroutine(PrimeNextFrame());
        }
    }

    private System.Collections.IEnumerator PrimeNextFrame()
    {
        yield return null;
        if (anim != null)
        {
            anim.PlayFromFrame(idleClipName, 0);
            lastAnim = idleClipName;
        }
    }

    private void Update()
    {
        if (movement == null) return;

        // Read Inputs
        horizontal = 0f;
        if (Input.GetKey(leftKey)) horizontal -= 1f;
        if (Input.GetKey(rightKey)) horizontal += 1f;

        jumpDown = Input.GetKeyDown(jumpKey);
        jumpUp = Input.GetKeyUp(jumpKey);

        // RUN via Shift or via double‑tap toggle
        runHeld = Input.GetKey(runModifierKey);
        if (enableDoubleTapRun) HandleDoubleTapRun();

        bool runActive = runHeld || isRunningToggle;

        // Drive Movement
        if (diagnosticLogs && Mathf.Abs(horizontal) > 0.01f)
        {
            Debug.Log($"[BasicLegacyPlayerController] Move input x={horizontal:F2}, runActive={runActive}");
        }
        movement.Move(new Vector2(horizontal, 0f), runActive);

        if (jumpDown)
        {
            if (diagnosticLogs) Debug.Log("[BasicLegacyPlayerController] RequestJump()");
            movement.RequestJump();
        }
        if (jumpUp)
        {
            if (diagnosticLogs) Debug.Log("[BasicLegacyPlayerController] NotifyJumpReleased()");
            movement.NotifyJumpReleased();
        }

        // Facing flip
        if (Mathf.Abs(horizontal) > 0.01f)
        {
            facingSign = Mathf.Sign(horizontal);
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * (facingSign >= 0 ? 1f : -1f);
            transform.localScale = s;
        }

        // Optional: animation polling safeguard
        PlayAnimationForState(movement.CurrentState);
    }

    private void HandleDoubleTapRun()
    {
        // Right tap detection
        if (Input.GetKeyDown(rightKey))
        {
            if (Time.time - lastTapTimeRight <= doubleTapThreshold)
            {
                runToggleRight = true;
                runToggleLeft = false;
                isRunningToggle = true;
            }
            lastTapTimeRight = Time.time;
        }

        // Left tap detection
        if (Input.GetKeyDown(leftKey))
        {
            if (Time.time - lastTapTimeLeft <= doubleTapThreshold)
            {
                runToggleLeft = true;
                runToggleRight = false;
                isRunningToggle = true;
            }
            lastTapTimeLeft = Time.time;
        }

        // Release toggles when keys released
        if (Input.GetKeyUp(rightKey) && runToggleRight)
        {
            runToggleRight = false;
            if (facingSign > 0) isRunningToggle = false;
        }
        if (Input.GetKeyUp(leftKey) && runToggleLeft)
        {
            runToggleLeft = false;
            if (facingSign < 0) isRunningToggle = false;
        }

        // Abort run if neither key is held
        if (isRunningToggle)
        {
            bool stillHolding =
                (runToggleRight && Input.GetKey(rightKey)) ||
                (runToggleLeft && Input.GetKey(leftKey));
            if (!stillHolding) isRunningToggle = false;
        }
    }

    private void HandleStateChanged(MovementState state)
    {
        if (diagnosticLogs) Debug.Log($"[BasicLegacyPlayerController] StateChanged → {state}");
        PlayAnimationForState(state);
    }

    private void PlayAnimationForState(MovementState state)
    {
        if (anim == null)
        {
            if (diagnosticLogs) Debug.LogWarning("[BasicLegacyPlayerController] anim reference is NULL");
            return;
        }

        // Desired clip name by basic set
        string desired;
        switch (state)
        {
            case MovementState.Idle:          desired = idleClipName; break;
            case MovementState.Walking:       desired = walkClipName; break;
            case MovementState.Running:       desired = runClipName;  break;

            case MovementState.Jumping:
            case MovementState.Rising:
            case MovementState.DoubleJump:    desired = jumpClipName; break;

            case MovementState.Falling:
            case MovementState.Apex:          desired = fallClipName; break;

            case MovementState.Landing:       desired = landClipName; break;

            default:
                desired = movement.IsGrounded
                    ? (Mathf.Abs(movement.Velocity.x) < 0.05f ? idleClipName : walkClipName)
                    : fallClipName;
                break;
        }

        // Resolve desired against the manager by case-insensitive lookup
        string resolved = ResolveClipName(desired);
        if (resolved == null)
        {
            if (diagnosticLogs)
            {
                var names = string.Join(", ", anim.GetAvailableAnimationNames());
                Debug.LogWarning($"[BasicLegacyPlayerController] Clip '{desired}' not found. Available: {names}");
            }
            return;
        }

        if (lastAnim == resolved) return;

        string before = anim.GetCurrentAnimation();
        anim.Play(resolved, true);
        string after = anim.GetCurrentAnimation();
        if (animationDebug)
        {
            Debug.Log($"[BasicLegacyPlayerController] State={state} Request Play(\"{resolved}\", true) Before={before ?? "None"} After={after ?? "None"}");
        }

        if (after != resolved)
        {
            anim.PlayFromFrame(resolved, 0);
            string afterForce = anim.GetCurrentAnimation();
            if (animationDebug)
                Debug.Log($"[BasicLegacyPlayerController] Fallback PlayFromFrame(\"{resolved}\", 0) AfterForce={(afterForce ?? "None")}");
        }

        lastAnim = resolved;
    }

    // Try exact, then case-insensitive match
    private string ResolveClipName(string desired)
    {
        if (string.IsNullOrEmpty(desired)) return null;

        // Exact
        if (anim.HasAnimation(desired)) return desired;

        // Case-insensitive
        var names = anim.GetAvailableAnimationNames();
        for (int i = 0; i < names.Length; i++)
        {
            if (string.Equals(names[i], desired, System.StringComparison.OrdinalIgnoreCase))
                return names[i];
        }

        // Common alternates for landing/jump naming differences
        if (desired == "Landing")
        {
            if (anim.HasAnimation("Land")) return "Land";
        }
        if (desired == "Jump")
        {
            if (anim.HasAnimation("Jumping")) return "Jumping";
        }

        return null;
    }

    private void OnGUI()
    {
        if (!showDebug) return;

        if (draggableDebugWindow)
        {
            int winId = GetInstanceID() ^ 0xB451C; // stableish id
            debugWindowRect = GUI.Window(winId, debugWindowRect, DrawDebugWindow, "Basic Player Controller");
        }
        else
        {
            DrawDebugWindow(-1);
        }
    }

    private void DrawDebugWindow(int id)
    {
        float x = draggableDebugWindow ? 10f : 10f;
        float y = draggableDebugWindow ? 24f : 10f;
        float w = draggableDebugWindow ? debugWindowRect.width - 20f : 340f;

        if (draggableDebugWindow)
            GUI.DragWindow(new Rect(0, 0, debugWindowRect.width, 20));

        GUI.Label(new Rect(x, y, w, 18), $"State: {movement?.CurrentState.ToString() ?? "None"}"); y += 20f;
        GUI.Label(new Rect(x, y, w, 18), $"Vel: {movement?.Velocity.ToString() ?? "(0,0)"}"); y += 20f;
        GUI.Label(new Rect(x, y, w, 18), $"Run(Shift/2Tap): {(Input.GetKey(runModifierKey) ? "Shift" : (isRunningToggle ? "2Tap" : "Off"))}"); y += 20f;

        // Desired vs Manager
        GUI.Label(new Rect(x, y, w, 18), $"Requested/Last: {lastAnim ?? "None"}"); y += 20f;
        if (anim != null)
        {
            GUI.Label(new Rect(x, y, w, 18), $"Manager: {anim.GetCurrentAnimation() ?? "None"}"); y += 20f;
            GUI.Label(new Rect(x, y, w, 18), $"Manager Frame: {anim.GetCurrentFrame()}"); y += 20f;

            // Show available names for quick diagnosis
            var names = anim.GetAvailableAnimationNames();
            if (names != null && names.Length > 0)
            {
                string joined = string.Join(", ", names);
                GUI.Label(new Rect(x, y, w, 18), $"Available: {joined}");
            }
        }
    }
}