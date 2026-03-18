using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CustomAnimationManager : MonoBehaviour
{
    [Header("=== CONFIGURATION ===")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private bool autoPlay = true;
    [SerializeField] private string defaultAnimation = "Idle";

    [Header("=== ANIMATION DATA ===")]
    [SerializeField] private List<AnimationData> animations = new List<AnimationData>();
    private Dictionary<string, AnimationData> animationDict;

    [Header("=== DEBUG ===")]
    [SerializeField] private bool showDebugInfo = true;
    [SerializeField] private bool visualizeHitboxes = true;
    [SerializeField] private bool draggableDebugWindow = true;
    [SerializeField] private Rect debugWindowRect = new Rect(10, 10, 260, 170);
    [SerializeField] private bool verboseLogging = false;

    // Current Animation State
    private AnimationData currentAnimation;
    private AnimationData queuedAnimation;
    private int currentFrame = 0;
    private float frameTimer = 0f;
    private bool isPlaying = false;
    private bool isPaused = false;
    private float playbackSpeed = 1f;
    private int frameDirection = 1;

    /*private void ReversePlayback()
    {
        // Simply toggle a backwards flag (add this field at the top of your variables)
        isPlayingForward = !isPlayingForward;
    }*/

    // Frame Interpolation
    private bool useInterpolation = true;
    private Sprite previousSprite;
    private Sprite nextSprite;
    private float interpolationProgress = 0f;

    // Blending
    private bool isBlending = false;
    private float blendTimer = 0f;
    private AnimationData blendFromAnimation;
    private int blendFromFrame;

    // Events
    public System.Action<string> OnAnimationStart;
    public System.Action<string> OnAnimationComplete;
    public System.Action<int> OnFrameChanged;
    public System.Action<AnimationEvent> OnAnimationEvent;

    // AAA ComboSystem integration: notify external systems when a per-frame hitbox GameObject is created
    public System.Action<GameObject, HitboxData> OnHitboxSpawned;

    // Hitbox Management
    private List<GameObject> activeHitboxes = new List<GameObject>();
    private List<GameObject> activeHurtboxes = new List<GameObject>();

    // Render root to apply per-frame offsets/scale/rotation (do NOT move physics root)
    [Header("=== RENDER ROOT (OPTIONAL) ===")]
    [SerializeField] private Transform renderRoot; // defaults to spriteRenderer.transform
    private Vector3 baseLocalPos;
    private Vector3 baseLocalScale;
    private Quaternion baseLocalRot;

    // Keep a reference to a SpriteRenderer that might live on the root, so we can re-enable it on disable
    private SpriteRenderer rootSpriteRenderer;

    // Ensure we have a SpriteRenderer to display frames
    private void EnsureSpriteRenderer()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
    }

    // Ensure a dedicated render root child exists so per-frame transforms never move the physics root
    private void EnsureRenderRoot()
    {
        EnsureSpriteRenderer();

        // If renderRoot is unset or still pointing to this root, create/find a child and copy SR settings
        if (renderRoot == null || renderRoot == transform)
        {
            // Try to find an existing child named "Render"
            Transform existing = transform.Find("Render");
            GameObject renderGO;
            if (existing == null)
            {
                renderGO = new GameObject("Render");
                renderGO.transform.SetParent(transform, false);
                renderGO.transform.localPosition = Vector3.zero;
                renderGO.transform.localRotation = Quaternion.identity;
                renderGO.transform.localScale = Vector3.one;
            }
            else
            {
                renderGO = existing.gameObject;
            }

            // Ensure a new SR on the child
            var newSR = renderGO.GetComponent<SpriteRenderer>();
            if (newSR == null) newSR = renderGO.AddComponent<SpriteRenderer>();

            // If we currently have a SR on the root, copy values over and DISABLE it (do not destroy)
            if (spriteRenderer != null && spriteRenderer.transform == transform)
            {
                rootSpriteRenderer = spriteRenderer; // keep reference to re-enable on disable

                newSR.sprite = rootSpriteRenderer.sprite;
                newSR.color = rootSpriteRenderer.color;
                newSR.flipX = rootSpriteRenderer.flipX;
                newSR.flipY = rootSpriteRenderer.flipY;
                newSR.sharedMaterial = rootSpriteRenderer.sharedMaterial;
                newSR.sortingLayerID = rootSpriteRenderer.sortingLayerID;
                newSR.sortingOrder = rootSpriteRenderer.sortingOrder;
                newSR.drawMode = rootSpriteRenderer.drawMode;

                // Do NOT disable the root SpriteRenderer here.
                // We only disable it after the child renderer displays a valid frame.
            }

            // Use child SR for rendering
            spriteRenderer = newSR;
            renderRoot = renderGO.transform;

            // Reset base transforms for renderRoot
            baseLocalPos = Vector3.zero;
            baseLocalScale = Vector3.one;
            baseLocalRot = Quaternion.identity;
        }
    }

    #region Initialization

    void Awake()
    {
        EnsureSpriteRenderer();
        EnsureRenderRoot();

        if (renderRoot != null)
        {
            baseLocalPos = renderRoot.localPosition;
            baseLocalPos.z = 0f; // lock Z for 2D
            renderRoot.localPosition = baseLocalPos;

            baseLocalScale = renderRoot.localScale;
            baseLocalRot = renderRoot.localRotation;
        }
        BuildAnimationDictionary();
    }

    void OnEnable()
    {
        EnsureSpriteRenderer();
        if (spriteRenderer != null) spriteRenderer.enabled = true;

        EnsureRenderRoot();
        if (renderRoot != null)
        {
            var p = renderRoot.localPosition;
            p.z = 0f;
            renderRoot.localPosition = p;
        }

        BuildAnimationDictionary();

        // Pick default if empty
        if (string.IsNullOrEmpty(defaultAnimation) && animations != null)
        {
            for (int i = 0; i < animations.Count; i++)
            {
                if (animations[i] != null && !string.IsNullOrEmpty(animations[i].animationName))
                {
                    defaultAnimation = animations[i].animationName;
                    break;
                }
            }
        }

        // Prime first frame so object is visible when enabling the component
        if (!string.IsNullOrEmpty(defaultAnimation) && animationDict != null && animationDict.ContainsKey(defaultAnimation))
        {
            SetAnimation(animationDict[defaultAnimation]); // SetAnimation() sets isPlaying = true
        }
        else if (animations != null)
        {
            for (int i = 0; i < animations.Count; i++)
            {
                if (animations[i] != null)
                {
                    SetAnimation(animations[i]); // SetAnimation() sets isPlaying = true
                    break;
                }
            }
        }

        // Hide root SR while manager is active
        if (rootSpriteRenderer != null); // // rootSpriteRenderer.enabled = false; // deferred: keep root SR visible until child SR shows a valid frame  // defer disabling until child SR shows a valid frame
    }

    void OnDisable()
    {
        // Re-enable original root SpriteRenderer so the character remains visible when manager is disabled
        if (rootSpriteRenderer != null) rootSpriteRenderer.enabled = true;
    }

    void Start()
    {
        // Make sure dictionary is valid at runtime
        BuildAnimationDictionary();

        // If no default specified but we have clips, pick the first valid one
        if (string.IsNullOrEmpty(defaultAnimation) && animations != null)
        {
            for (int i = 0; i < animations.Count; i++)
            {
                if (animations[i] != null && !string.IsNullOrEmpty(animations[i].animationName))
                {
                    defaultAnimation = animations[i].animationName;
                    break;
                }
            }
        }

        // Auto play default if requested and available
        if (autoPlay && !string.IsNullOrEmpty(defaultAnimation))
        {
            Play(defaultAnimation);
        }
        else if (autoPlay && (currentAnimation == null) && animations != null)
        {
            // As last resort, try the first assigned clip
            for (int i = 0; i < animations.Count; i++)
            {
                if (animations[i] != null)
                {
                    SetAnimation(animations[i]);
                    break;
                }
            }
        }
    }

    // Keep dictionary fresh in editor when values change
    void OnValidate()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        BuildAnimationDictionary();
        // Auto-pick a default if none provided but we have clips
        if (string.IsNullOrEmpty(defaultAnimation) && animations != null)
        {
            for (int i = 0; i < animations.Count; i++)
            {
                if (animations[i] != null && !string.IsNullOrEmpty(animations[i].animationName))
                {
                    defaultAnimation = animations[i].animationName;
                    break;
                }
            }
        }
    }

    void BuildAnimationDictionary()
    {
        animationDict = new Dictionary<string, AnimationData>();
        foreach (var anim in animations)
        {
            if (anim != null && !animationDict.ContainsKey(anim.animationName))
            {
                animationDict[anim.animationName] = anim;
            }
        }
    }

#if UNITY_EDITOR
    // Called from the custom inspector after edits (e.g., Add Slot, Drag & Drop)
    public void RebuildDictionaryInEditor()
    {
        BuildAnimationDictionary();
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif

    // Runtime helpers for diagnostics
    public bool HasAnimation(string animationName)
    {
        if (string.IsNullOrEmpty(animationName)) return false;
        if (animationDict == null || animationDict.Count == 0) BuildAnimationDictionary();
        return animationDict != null && animationDict.ContainsKey(animationName);
    }

    public string[] GetAvailableAnimationNames()
    {
        if (animationDict == null || animationDict.Count == 0) BuildAnimationDictionary();
        return animationDict != null ? animationDict.Keys.ToArray() : new string[0];
    }

    #endregion

    #region Update Loop

    void Update()
    {
        if (!isPlaying || isPaused) return;

        UpdateAnimation(Time.deltaTime);
    }

    void UpdateAnimation(float deltaTime)
    {
        if (currentAnimation == null) return;

        // Update frame timer
        float frameDuration = GetFrameDuration();
        frameTimer += deltaTime; // playback speed handled inside GetFrameDuration()

        // Check if we should advance frame
        if (frameTimer >= frameDuration)
        {
            // In case of large dt, advance multiple frames (rare, but safe)
            while (frameTimer >= frameDuration && frameDuration > 0f)
            {
                frameTimer -= frameDuration;
                AdvanceFrame();
                frameDuration = GetFrameDuration(); // may change if clip changed
            }
        }

        // Update interpolation
        if (useInterpolation)
        {
            interpolationProgress = frameTimer / frameDuration;
            UpdateSpriteInterpolation();
        }

        // Update blending
        if (isBlending)
        {
            UpdateBlending(deltaTime);
        }

        // Process frame events
        ProcessFrameEvents();

        // Update hitboxes
        UpdateHitboxes();
    }

    void AdvanceFrame()
    {
        int previousFrame = currentFrame;
        currentFrame += frameDirection;

        // Handle animation end (both directions)
        if (currentFrame >= currentAnimation.totalFrames || currentFrame < 0)
        {
            HandleAnimationEnd();
        }
        else
        {
            // Update sprite
            UpdateSprite();

            // Fire frame changed event
            OnFrameChanged?.Invoke(currentFrame);
        }
    }

    void HandleAnimationEnd()
    {
        switch (currentAnimation.animationType)
        {
            case AnimationType.OneShot:
                Stop();
                OnAnimationComplete?.Invoke(currentAnimation.animationName);
                break;

            case AnimationType.Loop:
                currentFrame = currentAnimation.loopStartFrame;
                UpdateSprite();
                break;

            case AnimationType.PingPong:
                ReversePlayback();
                // Clamp to bounce inside the range so we don't repeat end frames
                if (frameDirection < 0)
                    currentFrame = Mathf.Clamp(currentAnimation.totalFrames - 2, 0, currentAnimation.totalFrames - 1);
                else
                    currentFrame = Mathf.Clamp(1, 0, currentAnimation.totalFrames - 1);
                UpdateSprite();
                break;

            case AnimationType.ClampForever:
                // Clamp to nearest bound depending on direction
                if (frameDirection >= 0)
                    currentFrame = currentAnimation.totalFrames - 1;
                else
                    currentFrame = 0;
                UpdateSprite();
                break;
        }

        // Check for queued animation
        if (queuedAnimation != null)
        {
            var queued = queuedAnimation;
            queuedAnimation = null;
            Play(queued.animationName);
        }
    }

    // Toggle playback direction for PingPong animations
    void ReversePlayback()
    {
        frameDirection = -frameDirection;
    }

    #endregion

    #region Playback Control

    public void Play(string animationName, bool forceRestart = false)
    {
        // Guard empty
        if (string.IsNullOrEmpty(animationName))
        {
            // Try default if empty name provided
            if (!string.IsNullOrEmpty(defaultAnimation))
            {
                animationName = defaultAnimation;
            }
            else
            {
                // Try first available
                for (int i = 0; i < animations.Count; i++)
                {
                    if (animations[i] != null && !string.IsNullOrEmpty(animations[i].animationName))
                    {
                        animationName = animations[i].animationName;
                        break;
                    }
                }
                if (string.IsNullOrEmpty(animationName))
                {
                    Debug.LogWarning("[CustomAnimationManager] No animations assigned.");
                    return;
                }
            }
        }

        // Ensure dictionary is in sync
        if (animationDict == null || animationDict.Count == 0 || !animationDict.ContainsKey(animationName))
        {
            BuildAnimationDictionary();
        }

        // Resolve animation name (case-insensitive fallback before default)
        string resolvedName = animationName;

        if (!animationDict.ContainsKey(resolvedName))
        {
            // try case-insensitive match
            foreach (var kv in animationDict)
            {
                if (string.Equals(kv.Key, animationName, StringComparison.OrdinalIgnoreCase))
                {
                    resolvedName = kv.Key;
                    break;
                }
            }

            if (!animationDict.ContainsKey(resolvedName))
            {
                // Fallback to default if available
                if (!string.IsNullOrEmpty(defaultAnimation) && animationDict.ContainsKey(defaultAnimation))
                {
                    if (verboseLogging)
                        Debug.LogWarning($"[CustomAnimationManager] '{animationName}' not found. Using default '{defaultAnimation}'.");
                    resolvedName = defaultAnimation;
                }
                else
                {
                    // Log available names to help user wire clips
                    System.Text.StringBuilder sb = new System.Text.StringBuilder("Available: ");
                    foreach (var kv in animationDict) sb.Append(kv.Key).Append(", ");
                    Debug.LogWarning($"[CustomAnimationManager] Animation '{animationName}' not found. {sb}");
                    return;
                }
            }
        }

        var newAnimation = animationDict[resolvedName];
        if (verboseLogging)
            Debug.Log($"[CustomAnimationManager] Play request name='{animationName}' resolved='{resolvedName}' forceRestart={forceRestart} current='{currentAnimation?.animationName}'");

        // Check if already playing (no restart requested)
        if (currentAnimation == newAnimation && !forceRestart)
            return;

        // If restart is requested, bypass priority/queue/blend and hard switch
        if (forceRestart)
        {
            isBlending = false;
            queuedAnimation = null;
            SetAnimation(newAnimation);
            return;
        }

        // Priority gate (only when not forceRestart)
        if (currentAnimation != null &&
            currentAnimation.priority > newAnimation.priority &&
            isPlaying)
        {
            // Queue the animation; will switch when current clip ends
            queuedAnimation = newAnimation;
            return;
        }

        // Start blending if enabled
        if (currentAnimation != null && newAnimation.allowBlending && isPlaying)
        {
            StartBlending(newAnimation);
        }
        else
        {
            // Immediate switch
            SetAnimation(newAnimation);
        }
    }

    public void PlayFromFrame(string animationName, int frame)
    {
        Play(animationName, true);
        currentFrame = Mathf.Clamp(frame, 0, currentAnimation.totalFrames - 1);
        frameTimer = 0f;
        isPlaying = true;
        isPaused = false;
        frameDirection = 1; // ensure forward playback when jumping to a frame
        UpdateSprite();
    }

    public void Stop()
    {
        isPlaying = false;
        currentAnimation = null;
        currentFrame = 0;
        frameTimer = 0f;
        ClearHitboxes();
    }

    public void Pause()
    {
        isPaused = true;
    }

    public void Resume()
    {
        isPaused = false;
    }

    public void SetPlaybackSpeed(float speed)
    {
        playbackSpeed = Mathf.Max(0f, speed);
    }

    void SetAnimation(AnimationData animation)
    {
        currentAnimation = animation;
        currentFrame = 0;
        frameTimer = 0f;
        isPlaying = true;
        isPaused = false;
        frameDirection = 1; // always start new clips playing forward

        UpdateSprite();
        OnAnimationStart?.Invoke(animation.animationName);
    }

    #endregion

    #region Frame Management

    void UpdateSprite()
    {
        if (currentAnimation == null || currentFrame >= currentAnimation.frames.Count)
            return;

        var frame = currentAnimation.frames[currentFrame];

        // Ensure renderer exists
        EnsureSpriteRenderer();

        // Assign sprite
        if (spriteRenderer != null && frame.sprite != null)
        {
            previousSprite = spriteRenderer.sprite;
            spriteRenderer.sprite = frame.sprite;
            nextSprite = GetNextFrameSprite();
        }
        else if (showDebugInfo && spriteRenderer != null && frame.sprite == null)
        {
            Debug.LogWarning($"[CustomAnimationManager] Frame {currentFrame} of '{currentAnimation.animationName}' has no sprite assigned.");
        }

        // Apply authored per-frame transform to the render root (not physics root)
        if (renderRoot != null)
        {
            Vector3 pos = baseLocalPos + (Vector3)frame.offset;
            pos.z = 0f; // lock Z to avoid disappearing behind camera
            renderRoot.localPosition = pos;

            renderRoot.localScale = new Vector3(
                baseLocalScale.x * (frame.scale.x == 0f ? 1f : frame.scale.x),
                baseLocalScale.y * (frame.scale.y == 0f ? 1f : frame.scale.y),
                baseLocalScale.z
            );
            renderRoot.localRotation = baseLocalRot * Quaternion.Euler(0, 0, frame.rotation);
        }

        // Apply frame properties
        ApplyFrameProperties(frame);
    }

    void ApplyFrameProperties(FrameData frame)
    {
        // Spawn effect
        if (frame.spawnEffect && frame.effectPrefab != null)
        {
            var effect = Instantiate(frame.effectPrefab,
                transform.position + (Vector3)frame.effectOffset,
                Quaternion.identity);
            Destroy(effect, 2f); // Auto cleanup
        }

        // Play sound
        if (frame.playSound && frame.soundClip != null)
        {
            AudioSource.PlayClipAtPoint(frame.soundClip, transform.position, frame.volume);
        }
    }

    Sprite GetNextFrameSprite()
    {
        if (currentAnimation == null) return null;

        int step = frameDirection >= 0 ? 1 : -1;
        int nextFrame = currentFrame + step;

        if (nextFrame >= currentAnimation.totalFrames)
        {
            if (currentAnimation.animationType == AnimationType.PingPong)
            {
                nextFrame = currentFrame - 1;
            }
            else if (currentAnimation.loop)
            {
                nextFrame = currentAnimation.loopStartFrame;
            }
            else
            {
                return currentAnimation.frames[currentFrame].sprite;
            }
        }
        else if (nextFrame < 0)
        {
            if (currentAnimation.animationType == AnimationType.PingPong)
            {
                nextFrame = 1;
            }
            else
            {
                return currentAnimation.frames[currentFrame].sprite;
            }
        }

        return currentAnimation.frames[nextFrame].sprite;
    }

    float GetFrameDuration()
    {
        if (currentAnimation == null || currentFrame >= currentAnimation.frames.Count)
            return 1f / 60f;

        var frame = currentAnimation.frames[currentFrame];

        // Fallback to 60 FPS if frameRate is not set or invalid
        float clipFps = currentAnimation.frameRate;
        if (clipFps <= 0f) clipFps = 60f;

        // Combine global playbackSpeed and per-clip playbackSpeed if present
        float clipSpeed = 1f;
        // Try to read a per-clip speed if AnimationData defines it; if not, assume 1
        try { clipSpeed = Mathf.Max(0.0001f, (float)currentAnimation.playbackSpeed); } catch { clipSpeed = 1f; }

        float speedMul = Mathf.Max(0.0001f, playbackSpeed) * clipSpeed;

        float durFrames = Mathf.Max(0.0001f, frame.duration);
        // Effective duration per frame: (frames / (fps * speed))
        return durFrames / (clipFps * speedMul);
    }

    #endregion

    #region Sprite Interpolation

    void UpdateSpriteInterpolation()
    {
        if (!useInterpolation || previousSprite == null || nextSprite == null || renderRoot == null)
            return;

        // For smooth motion, interpolate position (lock Z to 0 for 2D)
        if (currentFrame > 0 && currentFrame < currentAnimation.totalFrames - 1)
        {
            var currentFrameData = currentAnimation.frames[currentFrame];
            var nextFrameData = currentAnimation.frames[Mathf.Min(currentFrame + 1, currentAnimation.totalFrames - 1)];

            Vector2 interpolatedOffset = Vector2.Lerp(
                currentFrameData.offset,
                nextFrameData.offset,
                interpolationProgress
            );

            Vector3 pos = baseLocalPos + (Vector3)interpolatedOffset;
            pos.z = 0f; // never push the render child on Z
            renderRoot.localPosition = pos;
        }
    }

    #endregion

    #region Blending

    void StartBlending(AnimationData targetAnimation)
    {
        isBlending = true;
        blendTimer = 0f;
        blendFromAnimation = currentAnimation;
        blendFromFrame = currentFrame;

        SetAnimation(targetAnimation);
    }

    void UpdateBlending(float deltaTime)
    {
        blendTimer += deltaTime;
        float blendProgress = blendTimer / currentAnimation.blendDuration;

        if (blendProgress >= 1f)
        {
            isBlending = false;
            return;
        }

        // Apply blend curve
        float curveValue = currentAnimation.blendCurve.Evaluate(blendProgress);

        // Blend sprite alpha
        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = curveValue;
            spriteRenderer.color = color;
        }
    }

    #endregion

    #region Hitbox Management

    void UpdateHitboxes()
    {
        if (currentAnimation == null || currentFrame >= currentAnimation.frames.Count)
            return;

        var frame = currentAnimation.frames[currentFrame];

        // Clear previous hitboxes
        ClearHitboxes();

        // Create hitboxes for current frame
        foreach (var hitbox in frame.hitboxes)
        {
            CreateHitbox(hitbox);
        }

        // Create hurtboxes for current frame
        foreach (var hurtbox in frame.hurtboxes)
        {
            CreateHurtbox(hurtbox);
        }
    }

    void CreateHitbox(HitboxData data)
    {
        GameObject hitboxObj = new GameObject("Hitbox");
        hitboxObj.transform.SetParent(renderRoot != null ? renderRoot : transform);
        hitboxObj.transform.localPosition = data.offset;

        var collider = hitboxObj.AddComponent<BoxCollider2D>();
        collider.size = data.size;
        collider.isTrigger = true;

        // If an external combat system is listening, register with it instead of adding a legacy Hitbox component
        if (OnHitboxSpawned != null)
        {
            OnHitboxSpawned?.Invoke(hitboxObj, data);
        }
        else
        {
            // Legacy path for standalone animation demo
            var hitbox = hitboxObj.AddComponent<Hitbox>();
            hitbox.damage = data.damage;
            hitbox.hitType = data.hitType;
            hitbox.hitstun = data.hitstun;
        }

        hitboxObj.layer = LayerMask.NameToLayer("Hitbox");
        activeHitboxes.Add(hitboxObj);

        // Visual debug
        if (visualizeHitboxes)
        {
            var renderer = hitboxObj.AddComponent<SpriteRenderer>();
            renderer.color = new Color(1, 0, 0, 0.3f);
        }
    }

    void CreateHurtbox(HurtboxData data)
    {
        GameObject hurtboxObj = new GameObject("Hurtbox");
        hurtboxObj.transform.SetParent(renderRoot != null ? renderRoot : transform);
        hurtboxObj.transform.localPosition = data.offset;

        var collider = hurtboxObj.AddComponent<BoxCollider2D>();
        collider.size = data.size;
        collider.isTrigger = true;

        hurtboxObj.layer = LayerMask.NameToLayer("Hurtbox");
        activeHurtboxes.Add(hurtboxObj);

        // Visual debug
        if (visualizeHitboxes)
        {
            var renderer = hurtboxObj.AddComponent<SpriteRenderer>();
            renderer.color = new Color(0, 0, 1, 0.3f);
        }
    }

    void ClearHitboxes()
    {
        foreach (var hitbox in activeHitboxes)
        {
            if (hitbox != null) Destroy(hitbox);
        }
        activeHitboxes.Clear();

        foreach (var hurtbox in activeHurtboxes)
        {
            if (hurtbox != null) Destroy(hurtbox);
        }
        activeHurtboxes.Clear();
    }

    #endregion

    #region Events

    void ProcessFrameEvents()
    {
        if (currentAnimation == null) return;

        foreach (var evt in currentAnimation.animationEvents)
        {
            if (evt.frame == currentFrame)
            {
                ExecuteEvent(evt);
            }
        }
    }

    void ExecuteEvent(AnimationEvent evt)
    {
        OnAnimationEvent?.Invoke(evt);

        switch (evt.eventType)
        {
            case AnimationEventType.SpawnProjectile:
                SpawnProjectile(evt);
                break;

            case AnimationEventType.ScreenShake:
                TriggerScreenShake(evt.floatParameter);
                break;

            case AnimationEventType.SlowMotion:
                Time.timeScale = evt.floatParameter;
                break;

            case AnimationEventType.PlaySound:
                if (evt.objectParameter is AudioClip clip)
                {
                    AudioSource.PlayClipAtPoint(clip, transform.position);
                }
                break;
        }
    }

    void SpawnProjectile(AnimationEvent evt)
    {
        if (evt.objectParameter is GameObject prefab)
        {
            Instantiate(prefab, transform.position, transform.rotation);
        }
    }

    void TriggerScreenShake(float intensity)
    {
        // Implement camera shake
        Camera.main.GetComponent<CameraShake>()?.Shake(intensity);
    }

    #endregion

    #region Queries

    public bool IsPlaying() => isPlaying;
    public bool IsPaused() => isPaused;
    public string GetCurrentAnimation() => currentAnimation?.animationName;
    public int GetCurrentFrame() => currentFrame;
    public float GetAnimationProgress() => currentAnimation != null ?
        (float)currentFrame / currentAnimation.totalFrames : 0f;

    public bool CanCancel()
    {
        if (currentAnimation == null || !currentAnimation.canBeCanceled)
            return false;

        int cancelStart = currentAnimation.cancelWindowStart;
        int cancelEnd = currentAnimation.cancelWindowEnd == -1 ?
            currentAnimation.totalFrames : currentAnimation.cancelWindowEnd;

        return currentFrame >= cancelStart && currentFrame <= cancelEnd;
    }

    public bool CanCancelInto(string animationName)
    {
        if (!CanCancel()) return false;

        return currentAnimation.cancelInto.Contains(animationName);
    }

    #endregion

    #region Debug

    void OnGUI()
    {
        if (!showDebugInfo) return;

        if (draggableDebugWindow)
        {
            // Unique window id using instance id with a constant salt
            int winId = GetInstanceID() ^ 0xA11A71;
            debugWindowRect = GUI.Window(winId, debugWindowRect, DrawAnimationDebugWindow, "Animation Debug");
        }
        else
        {
            // Non-draggable fallback using the same content
            DrawAnimationDebugWindow(-1);
        }
    }

    private void DrawAnimationDebugWindow(int id)
    {
        Rect r = draggableDebugWindow ? new Rect(10, 25, debugWindowRect.width - 20, debugWindowRect.height - 35) : new Rect(10, 10, 240, 150);
        if (draggableDebugWindow)
        {
            // Title bar drag area
            GUI.DragWindow(new Rect(0, 0, debugWindowRect.width, 20));
        }

        // Labels (use absolute positions relative to the window)
        float x = draggableDebugWindow ? 10f : 10f;
        float y = draggableDebugWindow ? 28f : 10f;
        float w = draggableDebugWindow ? debugWindowRect.width - 20f : 230f;

        GUI.Label(new Rect(x, y, w, 18), $"Current: {currentAnimation?.animationName ?? "None"}");              y += 20f;
        GUI.Label(new Rect(x, y, w, 18), $"Frame: {currentFrame}/{currentAnimation?.totalFrames ?? 0}");        y += 20f;
        GUI.Label(new Rect(x, y, w, 18), $"Progress: {GetAnimationProgress():P}");                              y += 20f;
        GUI.Label(new Rect(x, y, w, 18), $"Speed: {playbackSpeed:F2}x");                                        y += 20f;
        GUI.Label(new Rect(x, y, w, 18), $"Can Cancel: {CanCancel()}");                                         y += 20f;
        GUI.Label(new Rect(x, y, w, 18), $"Blending: {isBlending}");
    }

    void OnDrawGizmos()
    {
        if (!visualizeHitboxes || !Application.isPlaying) return;

        // Draw hitboxes
        Gizmos.color = Color.red;
        foreach (var hitbox in activeHitboxes)
        {
            if (hitbox != null)
            {
                var collider = hitbox.GetComponent<BoxCollider2D>();
                if (collider != null)
                {
                    Gizmos.DrawWireCube(hitbox.transform.position, collider.size);
                }
            }
        }

        // Draw hurtboxes
        Gizmos.color = Color.blue;
        foreach (var hurtbox in activeHurtboxes)
        {
            if (hurtbox != null)
            {
                var collider = hurtbox.GetComponent<BoxCollider2D>();
                if (collider != null)
                {
                    Gizmos.DrawWireCube(hurtbox.transform.position, collider.size);
                }
            }
        }
    }

    #endregion
}