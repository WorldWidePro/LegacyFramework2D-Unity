using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "AnimationData", menuName = "Animation System/Animation Data")]
public class AnimationData : ScriptableObject
{
    [Header("=== ANIMATION INFO ===")]
    public string animationName = "Idle";
    public AnimationType animationType = AnimationType.Loop;
    public int priority = 0;
    
    [Header("=== FRAME DATA ===")]
    public List<FrameData> frames = new List<FrameData>();
    public float frameRate = 60f; // Frames per second
    public int totalFrames => frames.Count;
    
    [Header("=== PLAYBACK SETTINGS ===")]
    public bool loop = false;
    public bool pingPong = false;
    public float playbackSpeed = 1f;
    public int loopStartFrame = 0;
    public int loopEndFrame = -1; // -1 means last frame
    
    [Header("=== BLEND SETTINGS ===")]
    public bool allowBlending = false;
    public float blendDuration = 0.1f;
    public AnimationCurve blendCurve = AnimationCurve.Linear(0, 0, 1, 1);
    
    [Header("=== CANCEL OPTIONS ===")]
    public bool canBeCanceled = true;
    public int cancelWindowStart = 0;
    public int cancelWindowEnd = -1;
    public List<string> cancelInto = new List<string>();
    
    [Header("=== ROOT MOTION ===")]
    public bool hasRootMotion = false;
    public AnimationCurve rootMotionX;
    public AnimationCurve rootMotionY;
    
    [Header("=== EVENTS ===")]
    public List<AnimationEvent> animationEvents = new List<AnimationEvent>();
}

[System.Serializable]
public class FrameData
{
    [Header("Frame Info")]
    public int frameNumber;
    public Sprite sprite;
    public float duration = 1f; // In frame units (1 = 1/60 second at 60fps)
    
    [Header("Transform")]
    public Vector2 offset = Vector2.zero;
    public Vector2 scale = Vector2.one;
    public float rotation = 0f;
    
    [Header("Hitboxes")]
    public List<HitboxData> hitboxes = new List<HitboxData>();
    public List<HurtboxData> hurtboxes = new List<HurtboxData>();
    
    [Header("Effects")]
    public bool spawnEffect = false;
    public GameObject effectPrefab;
    public Vector2 effectOffset;
    
    [Header("Sound")]
    public bool playSound = false;
    public AudioClip soundClip;
    public float volume = 1f;
    
    [Header("Properties")]
    public bool invulnerable = false;
    public bool superArmor = false;
    public bool counterHit = false;
    public bool cancelable = false;
}

[System.Serializable]
public class AnimationEvent
{
    public int frame;
    public string eventName;
    public AnimationEventType eventType;
    public float floatParameter;
    public string stringParameter;
    public Object objectParameter;
}

public enum AnimationType
{
    OneShot,
    Loop,
    PingPong,
    ClampForever
}

public enum AnimationEventType
{
    Custom,
    SpawnProjectile,
    ScreenShake,
    SlowMotion,
    CameraZoom,
    PlaySound,
    SpawnEffect
}