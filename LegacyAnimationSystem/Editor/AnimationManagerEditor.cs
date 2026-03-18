#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace LegacyFramework.Animator.EditorTools
{
    // Renamed to avoid collision with the CustomEditor class in Assets/Editor/AnimationManagerEditor.cs
    // Provides a simple tools window entry-point without conflicting class names.
    public class AnimationManagerEditorWindow : EditorWindow
    {
        [MenuItem("LegacyFramework/Animator/Animation Manager Tools")]
        public static void Open()
        {
            GetWindow<AnimationManagerEditorWindow>("Animation Tools");
        }

        private void OnGUI()
        {
            GUILayout.Label("Animation Manager Tools", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Use the CustomAnimationManager inspector to manage animations.\n" +
                "This tools window is reserved for future utilities (batch import, validation, etc.).",
                MessageType.Info
            );
        }
    }
}
#endif
