using UnityEngine;
using UnityEngine.InputSystem;

public partial class LastStandGame
{
    public bool IsScreenshotMode { get; private set; }
    bool combatWasVisible;

    void SetScreenshotMode(bool enabled)
    {
        if (enabled) combatWasVisible = combat.gameObject.activeSelf;
        IsScreenshotMode = enabled;
        combat.gameObject.SetActive(enabled ? false : combatWasVisible);
        Show(page);
    }

    void UpdateCamera(Keyboard keys, Mouse mouse, float dt)
    {
        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue() * sensitivity * .09f;
            yaw = Mathf.Repeat(yaw + delta.x, 360f);
            pitch = Mathf.Clamp(pitch - delta.y, -90f, 90f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        }
        if (keys == null) return;
        Vector3 input = new Vector3((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0), 0,
            (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
        Vector3 position = transform.position + Quaternion.Euler(0, yaw, 0) * input.normalized * (dt * 4.6f);
        transform.position = LimitMovement(position);
    }
}