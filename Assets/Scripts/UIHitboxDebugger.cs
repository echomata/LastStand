using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UIHitboxDebugger : MonoBehaviour
{
    [Tooltip("F7 toggles the button outlines in Play Mode and in the build.")]
    [SerializeField] bool showHitboxes;
    [SerializeField] Key toggleKey = Key.F7;
    readonly Vector3[] corners = new Vector3[4];
    GUIStyle label;

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && toggleKey != Key.None && keyboard[toggleKey].wasPressedThisFrame)
            showHitboxes = !showHitboxes;
    }

    void OnGUI()
    {
        if (!showHitboxes || Event.current.type != EventType.Repaint) return;
        if (TryGetComponent<LastStandGame>(out var game) && game.IsScreenshotMode) return;
        label ??= new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
        label.normal.textColor = Color.white;
        var oldMatrix = GUI.matrix;
        var oldColor = GUI.color;
        int oldDepth = GUI.depth;
        GUI.matrix = Matrix4x4.identity;
        GUI.depth = -10000;
        foreach (var button in GetComponentsInChildren<Button>())
        {
            var canvas = button.GetComponentInParent<Canvas>();
            if (!canvas || !canvas.isActiveAndEnabled || !button.isActiveAndEnabled) continue;
            var rect = (RectTransform)button.transform;
            rect.GetWorldCorners(corners);
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            Rect area = Rect.MinMaxRect(min.x, Screen.height - max.y, max.x, Screen.height - min.y);
            Vector2 pointer = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.negativeInfinity;
            bool hover = RectTransformUtility.RectangleContainsScreenPoint(rect, pointer, camera);
            Color color = !button.IsInteractable() ? Color.red : hover ? Color.yellow : Color.green;
            Draw(area, new Color(color.r, color.g, color.b, .18f));
            Draw(new Rect(area.x, area.y, area.width, 2), color);
            Draw(new Rect(area.x, area.yMax - 2, area.width, 2), color);
            Draw(new Rect(area.x, area.y, 2, area.height), color);
            Draw(new Rect(area.xMax - 2, area.y, 2, area.height), color);
            GUI.color = Color.white;
            GUI.Label(new Rect(area.x, area.y, area.width, 24), button.name, label);
        }
        Draw(new Rect(8, 8, 350, 30), new Color(0, 0, 0, .85f));
        GUI.color = Color.white;
        GUI.Label(new Rect(16, 10, 335, 26), $"F7 hitboxes   |   {Screen.width} × {Screen.height}", label);
        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
        GUI.depth = oldDepth;
    }

    static void Draw(Rect area, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
    }
}