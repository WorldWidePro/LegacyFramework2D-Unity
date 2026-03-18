using System.Collections.Generic;
using UnityEngine;

public enum CharacterClass { Fighter, Boss, NPC, Custom }

[CreateAssetMenu(fileName = "CharacterProfile", menuName = "Movement/Character Profile")]
public class CharacterMovementProfile : ScriptableObject
{
    [Header("=== CHARACTER INFO ===")]
    public string characterName = "Goku";
    public CharacterClass characterClass = CharacterClass.Fighter;

    [Header("=== MOVEMENT PROFILES ===")]
    public MovementData baseMovement;
    public MovementData poweredUpMovement;
    public MovementData exhaustedMovement;

    [Header("=== SPECIAL ABILITIES ===")]
    public List<MovementAbility> specialAbilities;

    [Header("=== TRANSFORMATIONS ===")]
    public List<ScriptableObject> transformations;

    [Header("=== MOVEMENT MODIFIERS ===")]
    public float speedMultiplier = 1f;
    public float jumpMultiplier = 1f;
    public float gravityMultiplier = 1f;

    [Header("=== UNIQUE FEATURES ===")]
    public bool canInstantTransmission = false;
    public bool canAfterImage = false;
    public bool hasKiFlightUnlocked = false;
    public bool hasSuperSpeed = false;
}