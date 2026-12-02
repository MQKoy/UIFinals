using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif


public static class InputCompat
{
    public enum Act { Sprint, Hit, Interact, Heal, Left, Right, Pause }

    public static bool Pressed(Act a)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        switch (a)
        {
            case Act.Hit:      return k.fKey.wasPressedThisFrame;
            case Act.Interact: return k.eKey.wasPressedThisFrame;
            case Act.Heal:     return k.qKey.wasPressedThisFrame;
            case Act.Pause:    return k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame;
            case Act.Sprint:   return k.spaceKey.wasPressedThisFrame;
            default:           return false;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        switch (a)
        {
            case Act.Hit:      return Input.GetKeyDown(KeyCode.F);
            case Act.Interact: return Input.GetKeyDown(KeyCode.E);
            case Act.Heal:     return Input.GetKeyDown(KeyCode.Q);
            case Act.Pause:    return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            case Act.Sprint:   return Input.GetKeyDown(KeyCode.Space);
            default:           return false;
        }
#else
        return false;
#endif
    }

    public static bool Held(Act a)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        switch (a)
        {
            case Act.Sprint: return k.spaceKey.isPressed;
            case Act.Left:   return k.aKey.isPressed || k.leftArrowKey.isPressed;
            case Act.Right:  return k.dKey.isPressed || k.rightArrowKey.isPressed;
            default:         return false;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        switch (a)
        {
            case Act.Sprint: return Input.GetKey(KeyCode.Space);
            case Act.Left:   return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            case Act.Right:  return Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            default:         return false;
        }
#else
        return false;
#endif
    }
}
