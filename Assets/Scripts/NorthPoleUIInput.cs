using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

// Native UI owns a contact from its first press through release. World gestures
// can use a different finger while the movement pad or Work button is held.
public interface INorthPoleLocalUI { }

public static class NorthPoleUIInput
{
    static readonly Dictionary<int, int> captured = new();
    static readonly List<RaycastResult> hits = new();
    static readonly List<int> expired = new();
    static int updated = -1, blockedThrough = -1;
    static bool mouseCaptured;
    static int mouseThrough = -1;
    static bool multiple;
    static int multipleThrough = -1;
    public static bool SuppressWorldTap { get { UpdateContacts(); return multiple || Time.frameCount <= multipleThrough; } }
    public static Vector2 Movement { get; internal set; }
    public static bool WorkHeld { get; internal set; }
    public static bool Run { get; internal set; }
    public static bool Jump { get; internal set; }
    public static bool AimAtGround { get; internal set; }
    public static float ScalePreference { get; set; } = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        captured.Clear(); updated = blockedThrough = -1;
        ResetActions(); Run = AimAtGround = multiple = mouseCaptured = false; multipleThrough = mouseThrough = -1; ScalePreference = 1;
    }
    public static void ResetActions() { Movement = Vector2.zero; WorkHeld = Jump = false; }
    public static void ConsumeRelease() { blockedThrough = Time.frameCount + 1; }
    public static bool Hit(Vector2 position)
    {
        if (EventSystem.current == null) return false;
        hits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
        foreach (var hit in hits) if (hit.module is GraphicRaycaster) return true;
        return false;
    }
    static void UpdateContacts()
    {
        if (updated == Time.frameCount) return;
        updated = Time.frameCount;
        expired.Clear();
        foreach (var pair in captured) if (pair.Value < Time.frameCount) expired.Add(pair.Key);
        foreach (int id in expired) captured.Remove(id);
        if (!Application.isFocused) { captured.Clear(); multiple = mouseCaptured = false; ResetActions(); return; }
        var mouse = Mouse.current;
        if (mouse != null)
        {
            if ((mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame) && Hit(mouse.position.ReadValue())) mouseCaptured = true;
            if (mouseCaptured && !mouse.leftButton.isPressed && !mouse.rightButton.isPressed && !mouse.middleButton.isPressed) { mouseCaptured = false; mouseThrough = Time.frameCount + 1; }
        }
        if (Touchscreen.current == null) return;
        foreach (var touch in Touchscreen.current.touches)
        {
            int id = touch.touchId.ReadValue();
            if (id == 0) continue;
            if (touch.press.wasPressedThisFrame && Hit(touch.startPosition.ReadValue())) captured[id] = int.MaxValue;
            if (captured.ContainsKey(id) && (touch.press.wasReleasedThisFrame || touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled))
                captured[id] = Time.frameCount + 1;
        }
        int worldCount = 0, recentCount = 0;
        foreach (var touch in Touchscreen.current.touches)
        {
            if (captured.ContainsKey(touch.touchId.ReadValue())) continue;
            if (touch.press.isPressed) worldCount++;
            if (touch.press.isPressed || touch.press.wasPressedThisFrame) recentCount++;
        }
        if (recentCount > 1) multiple = true;
        if (multiple && worldCount == 0) { multiple = false; multipleThrough = Time.frameCount + 1; }
    }
    public static bool Owns(TouchControl touch)
    {
        UpdateContacts();
        return touch != null && captured.ContainsKey(touch.touchId.ReadValue());
    }
    public static TouchControl WorldTouch
    {
        get
        {
            UpdateContacts();
            if (Touchscreen.current == null) return null;
            foreach (var touch in Touchscreen.current.touches)
                if ((touch.press.isPressed || touch.press.wasReleasedThisFrame) && !Owns(touch)) return touch;
            return null;
        }
    }
    public static int WorldTouchCount
    {
        get
        {
            UpdateContacts(); int count = 0;
            if (Touchscreen.current != null) foreach (var touch in Touchscreen.current.touches)
                if (touch.press.isPressed && !Owns(touch)) count++;
            return count;
        }
    }
    public static bool BlocksWorld
    {
        get
        {
            UpdateContacts();
            if (Time.frameCount <= blockedThrough) return true;
            var world = WorldTouch;
            if (world != null) return Hit(world.position.ReadValue());
            if (Touchscreen.current != null) foreach (var touch in Touchscreen.current.touches)
                if (touch.press.isPressed || touch.press.wasReleasedThisFrame) return true;
            return mouseCaptured || Time.frameCount <= mouseThrough || Mouse.current != null && Hit(Mouse.current.position.ReadValue());
        }
    }
}
