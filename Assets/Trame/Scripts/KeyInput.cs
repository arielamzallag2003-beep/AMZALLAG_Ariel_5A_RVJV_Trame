using UnityEngine;
using UnityEngine.InputSystem;

// Lecture du clavier et de la souris avec le paquet Input System.
// Les touches de déplacement suivent la position physique : Key.W est la touche Z d'un clavier AZERTY, donc ZQSD en AZERTY = WASD en QWERTY.
public static class KeyInput
{
    public static bool Held(Key k) { var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
    public static bool Down(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }
    public static bool RightMouse => Mouse.current != null && Mouse.current.rightButton.isPressed;
    public static Vector2 MouseDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
}
