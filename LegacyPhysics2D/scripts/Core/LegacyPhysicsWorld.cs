using System.Collections.Generic;
using UnityEngine;

public sealed class LegacyPhysicsWorld : MonoBehaviour
{
    public static LegacyPhysicsWorld Instance { get; private set; }

    [Header("World Settings")]
    [Tooltip("Fixed timestep in seconds")] public float fixedDeltaTime = 1f / 60f;
    [Tooltip("Gravity vector")] public Vector2 gravity = new Vector2(0, -30f);
    [Tooltip("Small inset to prevent re-penetration")] public float skinWidth = 0.01f;
    [Tooltip("Max ground step (ledges)")] public float stepOffset = 0.25f;
    [Tooltip("Max slope angle in degrees considered ground")] public float slopeLimitDeg = 50f;
    [Tooltip("Max solver iterations per Move()")] public int maxSolverIterations = 3;
    [Tooltip("Spatial hash cell size")] public float hashCellSize = 1.0f;

    [Header("Layer Matrix (16x16)")]
    public string[] layerNames = new string[16]
    {
        "Default","Player","Enemy","Ground","Platform","OneWay","Projectile","Pickup",
        "Hitbox","Hurtbox","Trigger","Sensor","Water","Ladder","CustomA","CustomB"
    };
    [SerializeField] private bool[,] layerMatrix = new bool[16, 16];

    [Header("Runtime (Read-only)")]
    [SerializeField] private float accumulator;
    [SerializeField] private float timeScale = 1f;
    [SerializeField] private int tickCount;

    private readonly List<LegacyBody2D> bodies = new List<LegacyBody2D>();
    private readonly List<LegacyCollider2D> staticColliders = new List<LegacyCollider2D>();
    private LP_SpatialHash spatial;
    private float hitstopTimer;

    // Instrumentation snapshot
    [System.NonSerialized] public int lastCandidateCount;
    [System.NonSerialized] public int lastNarrowHits;
    [System.NonSerialized] public float lastAvgTOI;

    // Accumulators
    private int _accumCandidates;
    private int _accumHits;
    private float _accumTOI;
    private int _toiSamples;

    // Properties for helpers
    public int BodyCount => bodies.Count;
    public int StaticCount => staticColliders.Count;
    public float FixedDt => Mathf.Max(1e-6f, fixedDeltaTime);
    public LP_SpatialHash Broadphase => spatial;

    private void Reset()
    {
        InitializeLayerMatrixDefaults();
    }

    private void InitializeLayerMatrixDefaults()
    {
        layerMatrix = new bool[16, 16];
        for (int i = 0; i < 16; i++)
        for (int j = 0; j < 16; j++)
        {
            bool collide = true;
            if ((i == 8 && j == 8) || (i == 9 && j == 9)) collide = false; // Hitbox-Hitbox, Hurtbox-Hurtbox off
            layerMatrix[i, j] = collide;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        EnsureInitialized();

        // In case Ground enabled before World, register any existing static colliders now.
        RegisterExistingStaticColliders();
    }

    private void Update()
    {
        Step(Time.deltaTime);
    }

    public void Step(float deltaTime)
    {
        EnsureInitialized();

        float scaledDt = deltaTime * timeScale;
        accumulator += scaledDt;

        if (hitstopTimer > 0f)
        {
            hitstopTimer -= deltaTime;
            accumulator = 0f;
            return;
        }

        int maxSubSteps = 4;
        int substeps = 0;

        while (accumulator >= FixedDt && substeps < maxSubSteps)
        {
            FixedTick(FixedDt);
            accumulator -= FixedDt;
            tickCount++;
            substeps++;
        }
    }

    // Check if any entry in the layer matrix is 'true'
    private bool IsLayerMatrixEmpty()
    {
        if (layerMatrix == null) return true;
        int len0 = layerMatrix.GetLength(0);
        int len1 = layerMatrix.GetLength(1);
        for (int i = 0; i < len0; i++)
        {
            for (int j = 0; j < len1; j++)
            {
                if (layerMatrix[i, j]) return false;
            }
        }
        return true;
    }

    // Scan scene for LegacyCollider2D without LegacyBody2D and register as static.
    private void RegisterExistingStaticColliders()
    {
        var allCols = Object.FindObjectsOfType<LegacyCollider2D>(true);
        for (int i = 0; i < allCols.Length; i++)
        {
            var col = allCols[i];
            if (col == null) continue;
            // Only static if no body on the same object
            if (col.GetComponent<LegacyBody2D>() == null)
            {
                col.RecalculateAABB();
                RegisterStatic(col);
            }
        }
    }

    private void FixedTick(float dt)
    {
        EnsureInitialized();

        // Reset instrumentation
        _accumCandidates = 0;
        _accumHits = 0;
        _accumTOI = 0f;
        _toiSamples = 0;

        spatial.Clear();

        // 1) Static colliders
        for (int i = staticColliders.Count - 1; i >= 0; i--)
        {
            var sc = staticColliders[i];
            if (sc == null)
            {
                staticColliders.RemoveAt(i);
                continue;
            }
            if (!sc.isActiveAndEnabled) continue;
            sc.RecalculateAABB();
            spatial.Insert(sc, sc.WorldAABB);
        }

        // 2) Dynamic bodies' colliders
        for (int i = bodies.Count - 1; i >= 0; i--)
        {
            var b = bodies[i];
            if (b == null)
            {
                bodies.RemoveAt(i);
                continue;
            }
            if (b.EnabledAndReady)
            {
                spatial.Insert(b.Collider, b.Collider.WorldAABB);
            }
#if UNITY_EDITOR
            else
            {
                if (b != null && b.Collider == null)
                    Debug.LogError($"[LegacyPhysics] Body '{b.name}' has no LegacyCollider2D assigned.", b);
            }
#endif
        }

        // 3) Integrate and solve
        for (int i = 0; i < bodies.Count; i++)
        {
            var body = bodies[i];
            if (!body.EnabledAndReady) continue;

            if (body.applyGravity && !body.Grounded)
            {
                body.velocity += gravity * body.gravityScale * dt;
            }

            if (body.maxFallSpeed > 0 && body.velocity.y < -body.maxFallSpeed)
            {
                body.velocity.y = -body.maxFallSpeed;
            }

            Vector2 desiredDelta = body.velocity * dt;

            LP_KinematicController2D.Move(this, body, desiredDelta);
        }

        // Publish snapshot
#if UNITY_EDITOR
        lastCandidateCount = _accumCandidates;
        lastNarrowHits = _accumHits;
        lastAvgTOI = (_toiSamples > 0) ? (_accumTOI / _toiSamples) : 0f;
#endif
    }

    // World helpers
    public void Register(LegacyBody2D body)
    {
        if (!bodies.Contains(body))
            bodies.Add(body);
    }

    public void Unregister(LegacyBody2D body)
    {
        bodies.Remove(body);
    }

    public void RegisterStatic(LegacyCollider2D col)
    {
        if (col == null) return;
        if (!staticColliders.Contains(col))
            staticColliders.Add(col);
    }

    public void UnregisterStatic(LegacyCollider2D col)
    {
        staticColliders.Remove(col);
    }

    public void PushHitstop(float duration)
    {
        hitstopTimer = Mathf.Max(hitstopTimer, duration);
    }

    public void SetTimeScale(float scale)
    {
        timeScale = Mathf.Max(0f, scale);
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public void IncrementCandidateCount(int count) { _accumCandidates += count; }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public void IncrementTOISample(float toi, bool hit)
    {
        if (hit)
        {
            _accumHits++;
            _accumTOI += toi;
            _toiSamples++;
        }
    }

    public bool LayerCollides(int a, int b)
    {
        if (a < 0 || a >= 16 || b < 0 || b >= 16) return false;
        return layerMatrix[a, b];
    }

    // Lazy initialization guard to avoid NullReference if Awake hasn't completed or data was not serialized properly.
    private void EnsureInitialized()
    {
        if (layerMatrix == null || layerMatrix.Length == 0 || IsLayerMatrixEmpty())
        {
            InitializeLayerMatrixDefaults();
        }
        if (spatial == null)
        {
            spatial = new LP_SpatialHash(hashCellSize);
        }
    }
}