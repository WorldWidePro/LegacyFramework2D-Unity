using UnityEditor;
using UnityEngine;
using UnityEditorInternal;
using System.Linq;
using System.Collections.Generic;

[CustomEditor(typeof(AnimationData))]
public class AnimationDataEditor : Editor
{
    SerializedProperty framesProp;
    SerializedProperty loopEndFrameProp;

    ReorderableList framesList;

    void OnEnable()
    {
        framesProp = serializedObject.FindProperty("frames");
        loopEndFrameProp = serializedObject.FindProperty("loopEndFrame");
        BuildFramesList();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Draw all properties except frames with the default inspector
        Editor.DrawPropertiesExcluding(serializedObject, "frames");

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Frames", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Add Blank"))
            {
                AddEmptyFrame();
            }

            if (GUILayout.Button("Add From Selection"))
            {
                var sprites = GetSpritesFromSelection();
                if (sprites.Length > 0)
                    AddFramesFromSprites(sprites);
                else
                    EditorUtility.DisplayDialog("Add From Selection", "Select one or more Sprites or a Sprite Sheet Texture in the Project window.", "OK");
            }

            if (GUILayout.Button("Renumber"))
            {
                RenumberFrames();
            }
        }

        // Draw list that looks/behaves like default, but with safe Add (no overriding)
        framesList.DoLayoutList();

        serializedObject.ApplyModifiedProperties();

        if (GUI.changed)
            EditorUtility.SetDirty(target);
    }

    void BuildFramesList()
    {
        framesList = new ReorderableList(serializedObject, framesProp, true, true, true, true);

        framesList.drawHeaderCallback = rect =>
        {
            EditorGUI.LabelField(rect, $"Frames ({framesProp.arraySize})");
        };

        // Draw elements with the default property UI (foldout with all fields)
        framesList.drawElementCallback = (rect, index, isActive, isFocused) =>
        {
            if (index < 0 || index >= framesProp.arraySize) return;
            var element = framesProp.GetArrayElementAtIndex(index);

            rect.y += 2f;
            rect.height = EditorGUI.GetPropertyHeight(element, true);
            EditorGUI.PropertyField(rect, element, GUIContent.none, true);
        };

        // Let each element grow to its natural height
        framesList.elementHeightCallback = index =>
        {
            if (index < 0 || index >= framesProp.arraySize) return EditorGUIUtility.singleLineHeight + 6f;
            var element = framesProp.GetArrayElementAtIndex(index);
            return EditorGUI.GetPropertyHeight(element, true) + 6f;
        };

        // Safe Add: create a brand-new cleared element (Unity's default duplicates last)
        framesList.onAddCallback = list =>
        {
            AddEmptyFrame();
        };

        framesList.onRemoveCallback = list =>
        {
            if (list.index >= 0 && list.index < framesProp.arraySize)
            {
                if (EditorUtility.DisplayDialog("Remove Frame", "Remove selected frame?", "Remove", "Cancel"))
                {
                    framesProp.DeleteArrayElementAtIndex(list.index);
                    RenumberFrames();
                }
            }
        };

        framesList.onReorderCallback = list =>
        {
            RenumberFrames();
        };
    }

    // IMPORTANT: Grow the array using arraySize++ to avoid Unity's "duplicate last" behavior,
    // then initialize fields so nothing from the previous element "overrides" the new one.
    void AddEmptyFrame()
    {
        int newIndex = framesProp.arraySize;
        framesProp.arraySize = newIndex + 1;   // adds a default-initialized element (not a duplicate)
        var el = framesProp.GetArrayElementAtIndex(newIndex);
        SafeInitFrameElement(el, newIndex, null);

        if (loopEndFrameProp != null && loopEndFrameProp.intValue < 0)
            loopEndFrameProp.intValue = Mathf.Max(0, framesProp.arraySize - 1);

        serializedObject.ApplyModifiedProperties();
        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssets();
    }

    void AddFramesFromSprites(Sprite[] sprites)
    {
        int start = framesProp.arraySize;
        for (int i = 0; i < sprites.Length; i++)
        {
            int newIndex = framesProp.arraySize;
            framesProp.arraySize = newIndex + 1;   // safe grow (no duplicate)
            var el = framesProp.GetArrayElementAtIndex(newIndex);
            SafeInitFrameElement(el, start + i, sprites[i]);
        }

        if (loopEndFrameProp != null && loopEndFrameProp.intValue < 0)
            loopEndFrameProp.intValue = Mathf.Max(0, framesProp.arraySize - 1);

        serializedObject.ApplyModifiedProperties();
        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssets();
    }

    Sprite[] GetSpritesFromSelection()
    {
        var objs = Selection.objects;
        if (objs == null || objs.Length == 0) return System.Array.Empty<Sprite>();

        var sprites = new List<Sprite>();
        foreach (var obj in objs)
        {
            if (obj is Sprite s)
            {
                sprites.Add(s);
            }
            else if (obj is Texture2D tex)
            {
                string path = AssetDatabase.GetAssetPath(tex);
                sprites.AddRange(AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>());
            }
        }

        return sprites
            .Where(s => s != null)
            .Distinct()
            .OrderBy(s => s.texture != null ? s.texture.name : "")
            .ThenBy(s => s.name, new NaturalSortComparer())
            .ToArray();
    }

    void RenumberFrames()
    {
        for (int i = 0; i < framesProp.arraySize; i++)
        {
            var el = framesProp.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("frameNumber").intValue = i;
        }
        serializedObject.ApplyModifiedProperties();
        EditorUtility.SetDirty(target);
    }

    void SafeInitFrameElement(SerializedProperty el, int frameNumber, Sprite sprite)
    {
        el.FindPropertyRelative("frameNumber").intValue = frameNumber;
        el.FindPropertyRelative("sprite").objectReferenceValue = sprite;
        el.FindPropertyRelative("duration").floatValue = 1f;

        el.FindPropertyRelative("offset").vector2Value = Vector2.zero;
        el.FindPropertyRelative("scale").vector2Value = Vector2.one;
        el.FindPropertyRelative("rotation").floatValue = 0f;

        var hitboxes = el.FindPropertyRelative("hitboxes");
        if (hitboxes != null) hitboxes.arraySize = 0;
        var hurtboxes = el.FindPropertyRelative("hurtboxes");
        if (hurtboxes != null) hurtboxes.arraySize = 0;

        el.FindPropertyRelative("spawnEffect").boolValue = false;
        el.FindPropertyRelative("effectPrefab").objectReferenceValue = null;
        el.FindPropertyRelative("effectOffset").vector2Value = Vector2.zero;

        el.FindPropertyRelative("playSound").boolValue = false;
        el.FindPropertyRelative("soundClip").objectReferenceValue = null;
        el.FindPropertyRelative("volume").floatValue = 1f;

        el.FindPropertyRelative("invulnerable").boolValue = false;
        el.FindPropertyRelative("superArmor").boolValue = false;
        el.FindPropertyRelative("counterHit").boolValue = false;
        el.FindPropertyRelative("cancelable").boolValue = false;
    }

    // Natural sort for names like run_1, run_2, run_10
    class NaturalSortComparer : IComparer<string>
    {
        public int Compare(string a, string b)
        {
            return EditorUtility.NaturalCompare(a, b);
        }
    }
}