using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Shared device polling keeps gameplay and IMGUI pointer guards on the same backend.
public static class NorthPoleInput
{
    public static bool Held(Key key) => Keyboard.current != null && Keyboard.current[key].isPressed;
    public static bool Pressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    public static Vector2 Movement => new Vector2(
        (Held(Key.D) || Held(Key.RightArrow) ? 1 : 0) - (Held(Key.A) || Held(Key.LeftArrow) ? 1 : 0),
        (Held(Key.W) || Held(Key.UpArrow) ? 1 : 0) - (Held(Key.S) || Held(Key.DownArrow) ? 1 : 0));
    public static Vector3 MousePosition => Mouse.current != null ? (Vector3)Mouse.current.position.ReadValue() : Vector3.zero;
    // Input System 1.20 normalizes native platform wheel ticks to one by default.
    public static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0;
    public static bool OrbitModifier => Held(Key.LeftAlt) || Held(Key.RightAlt);
    static ButtonControl MouseButton(int button)
    {
        var mouse = Mouse.current;
        if (mouse == null) return null;
        return button == 0 ? mouse.leftButton : button == 1 ? mouse.rightButton : mouse.middleButton;
    }
    public static bool MouseHeld(int button) => MouseButton(button)?.isPressed ?? false;
    public static bool MousePressed(int button) => MouseButton(button)?.wasPressedThisFrame ?? false;
    public static bool MouseReleased(int button) => MouseButton(button)?.wasReleasedThisFrame ?? false;
}
