using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Shared device polling keeps gameplay and IMGUI pointer guards on the same backend.
public static class NorthPoleInput
{
    static bool Blocked => NorthPoleNetwork.Active && (!Application.isFocused || NorthPoleHome.LocalInputBlocked);
    public static bool Held(Key key) => !Blocked && Keyboard.current != null && Keyboard.current[key].isPressed;
    public static bool Pressed(Key key) => !Blocked && Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    public static Vector2 Movement => new Vector2(
        (Held(Key.D) || Held(Key.RightArrow) ? 1 : 0) - (Held(Key.A) || Held(Key.LeftArrow) ? 1 : 0),
        (Held(Key.W) || Held(Key.UpArrow) ? 1 : 0) - (Held(Key.S) || Held(Key.DownArrow) ? 1 : 0));
    public static Vector3 MousePosition => Mouse.current != null ? (Vector3)Mouse.current.position.ReadValue() : Vector3.zero;
    // Input System 1.20 normalizes native platform wheel ticks to one by default.
    public static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0;
    public static bool OrbitModifier => Held(Key.LeftAlt) || Held(Key.RightAlt);
    public static TouchControl PrimaryTouch => Touchscreen.current?.primaryTouch;
    public static bool TouchHeld => PrimaryTouch?.press.isPressed ?? false;
    public static Vector2 PointerPosition => TouchHeld || (PrimaryTouch?.press.wasReleasedThisFrame ?? false)
        ? PrimaryTouch.position.ReadValue() : (Vector2)MousePosition;
    internal static float TapSlop => 12 * NorthPoleGui.Scale;
    static ButtonControl MouseButton(int button)
    {
        var mouse = Mouse.current;
        if (mouse == null) return null;
        return button == 0 ? mouse.leftButton : button == 1 ? mouse.rightButton : mouse.middleButton;
    }
    public static bool MouseHeld(int button) => !Blocked && (MouseButton(button)?.isPressed ?? false);
    public static bool MousePressed(int button) => !Blocked && (MouseButton(button)?.wasPressedThisFrame ?? false);
    public static bool MouseReleased(int button) => !Blocked && (MouseButton(button)?.wasReleasedThisFrame ?? false);
}

internal enum CameraDragMode { Move, Orbit, Zoom }

internal struct CameraDrag
{
    // A null source means no capture. -1 identifies touch, and 0 and 2 identify mouse buttons.
    int? source;
    int touchId;
    Vector2 previous;
    bool touchDragging;
    CameraDragMode mouseMode;

    public bool CapturesLeftMouse => source == 0;
    public static bool HasModifier => Modifier.HasValue;

    static CameraDragMode? Modifier
    {
        get
        {
            if (NorthPoleInput.Held(Key.LeftCtrl) || NorthPoleInput.Held(Key.RightCtrl)) return CameraDragMode.Zoom;
            if (NorthPoleInput.OrbitModifier) return CameraDragMode.Orbit;
            if (NorthPoleInput.Held(Key.LeftShift) || NorthPoleInput.Held(Key.RightShift)) return CameraDragMode.Move;
            return null;
        }
    }

    public bool Read(bool overUi, CameraDragMode touchMode, out CameraDragMode mode, out Vector2 delta)
    {
        var touch = NorthPoleInput.PrimaryTouch;
        bool touching = NorthPoleInput.TouchHeld;
        bool canDrag = Application.isFocused && !overUi;
        var modifier = Modifier;
        mode = modifier ?? touchMode;
        delta = Vector2.zero;

        if (!Application.isFocused || (source == -1
            ? !touching || touch.touchId.ReadValue() != touchId
            : source.HasValue && (touching || !NorthPoleInput.MouseHeld(source.Value))))
            source = null;

        Vector2 position = NorthPoleInput.PointerPosition;
        if (!source.HasValue)
        {
            if (!canDrag) return false;
            if (touching && touch.press.wasPressedThisFrame)
            {
                source = -1;
                touchId = touch.touchId.ReadValue();
                touchDragging = false;
            }
            else if (!touching && NorthPoleInput.MousePressed(2)) source = 2;
            else if (!touching && modifier.HasValue && NorthPoleInput.MousePressed(0)) source = 0;
            mouseMode = modifier ?? CameraDragMode.Move;
            previous = position;
            return false;
        }

        if (source == 0) mode = modifier ?? mouseMode;
        if (source == 2) mode = modifier ?? CameraDragMode.Move;
        delta = position - previous;
        if (source == -1 && !touchDragging)
        {
            if (delta.sqrMagnitude <= NorthPoleInput.TapSlop * NorthPoleInput.TapSlop) return false;
            touchDragging = true;
        }
        previous = position;
        return canDrag && delta.sqrMagnitude > 0;
    }

    public static float ZoomFactor(Vector2 delta) => Mathf.Exp(-4f * delta.y / Mathf.Max(1, Screen.height));
}
