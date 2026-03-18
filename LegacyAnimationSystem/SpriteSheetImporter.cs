using UnityEngine;
using UnityEditor;
using System.Linq;
using System.IO;

public class SpriteSheetImporter : EditorWindow
{
    private Texture2D spriteSheet;
    private int columns = 4;
    private int rows = 4;
    private string animationName = "NewAnimation";
    private float frameDuration = 1f;
    
    [MenuItem("AAA Animation System/Sprite Sheet Importer")]
    public static void ShowWindow()
    {
        GetWindow<SpriteSheetImporter>("Sprite Sheet Importer");
    }
    
    void OnGUI()
    {
        GUILayout.Label("SPRITE SHEET IMPORTER", EditorStyles.boldLabel);
        
        EditorGUILayout.Space();
        
        spriteSheet = (Texture2D)EditorGUILayout.ObjectField("Sprite Sheet", spriteSheet, typeof(Texture2D), false);
        
        if (spriteSheet != null)
        {
            EditorGUILayout.BeginHorizontal();
            columns = EditorGUILayout.IntField("Columns", Mathf.Max(1, columns));
            rows = EditorGUILayout.IntField("Rows", Mathf.Max(1, rows));
            EditorGUILayout.EndHorizontal();
            
            animationName = EditorGUILayout.TextField("Animation Name", animationName);
            frameDuration = EditorGUILayout.FloatField("Frame Duration", Mathf.Max(0.01f, frameDuration));
            
            EditorGUILayout.Space();
            
            if (GUILayout.Button("Create Animation", GUILayout.Height(40)))
            {
                CreateAnimationFromSpriteSheet();
            }
            
            // Preview
            EditorGUILayout.Space();
            GUILayout.Label("Preview:", EditorStyles.boldLabel);
            
            Rect rect = GUILayoutUtility.GetRect(200, 200);
            GUI.DrawTexture(rect, spriteSheet, ScaleMode.ScaleToFit);
        }
        else
        {
            EditorGUILayout.HelpBox("Please assign a sprite sheet to import.", MessageType.Info);
        }
    }
    
    void CreateAnimationFromSpriteSheet()
    {
        if (string.IsNullOrEmpty(animationName))
        {
            EditorUtility.DisplayDialog("Error", "Animation name cannot be empty!", "OK");
            return;
        }
        
        // Create animation data
        AnimationData animData = ScriptableObject.CreateInstance<AnimationData>();
        animData.animationName = animationName;
        animData.frameRate = 60f;
        
        // Extract sprites
        string path = AssetDatabase.GetAssetPath(spriteSheet);
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .OrderBy(s => s.name)
            .ToArray();
        
        if (sprites.Length == 0)
        {
            EditorUtility.DisplayDialog("Error", "No sprites found in the sprite sheet!", "OK");
            ScriptableObject.DestroyImmediate(animData);
            return;
        }
        
        // Create frames
        foreach (var sprite in sprites)
        {
            FrameData frame = new FrameData
            {
                frameNumber = animData.frames.Count,
                sprite = sprite,
                duration = frameDuration
            };
            animData.frames.Add(frame);
        }
        
        // Save asset
        string savePath = Path.Combine("Assets/Animations", $"{animationName}.asset");
        string directory = Path.GetDirectoryName(savePath);
        if (!Directory.Exists(directory))
            Directory.CreateDirectory(directory);
            
        AssetDatabase.CreateAsset(animData, savePath);
        AssetDatabase.SaveAssets();
        
        EditorUtility.DisplayDialog("Success", 
            $"Animation '{animationName}' created with {sprites.Length} frames!", 
            "OK");
        
        Selection.activeObject = animData;
    }
}