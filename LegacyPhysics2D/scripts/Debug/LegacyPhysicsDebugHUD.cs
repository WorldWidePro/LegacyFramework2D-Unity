using UnityEngine;

[AddComponentMenu("LegacyFramework/Physics2D/Legacy Debug HUD")]
public class LegacyPhysicsDebugHUD : MonoBehaviour
{
    public bool show = true;
    public Color panelColor = new Color(0, 0, 0, 0.6f);

    private GUIStyle _label;
    private Rect _rect = new Rect(10, 10, 320, 200);

    private void OnGUI()
    {
        var world = LegacyPhysicsWorld.Instance;
        if (!show || world == null) return;
        if (_label == null) _label = new GUIStyle(GUI.skin.label) { normal = { textColor = Color.white } };

        GUI.color = panelColor;
        GUI.Box(_rect, GUIContent.none);
        GUI.color = Color.white;

        float y = _rect.y + 8f;
        float x = _rect.x + 10f;

        GUI.Label(new Rect(x, y, 300, 18), $"LegacyPhysics Debug", _label); y += 18;
        GUI.Label(new Rect(x, y, 300, 18), $"Fixed dt: {world.FixedDt:F4}", _label); y += 18;
        GUI.Label(new Rect(x, y, 300, 18), $"Gravity: {world.gravity}", _label); y += 18;
        GUI.Label(new Rect(x, y, 300, 18), $"Skin/Step/Slope: {world.skinWidth:F3}/{world.stepOffset:F2}/{world.slopeLimitDeg:F0}", _label); y += 18;
        GUI.Label(new Rect(x, y, 300, 18), $"Bodies/Static: {world.BodyCount}/{world.StaticCount}", _label); y += 18;
#if UNITY_EDITOR
        GUI.Label(new Rect(x, y, 300, 18), $"Candidates/Hits: {world.lastCandidateCount}/{world.lastNarrowHits}", _label); y += 18;
        GUI.Label(new Rect(x, y, 300, 18), $"Avg TOI: {world.lastAvgTOI:F3}", _label); y += 18;
#endif
    }
}