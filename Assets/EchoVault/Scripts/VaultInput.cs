// ECHO VAULT - keyboard input.
// Works with the new Input System (default in Unity 6) and with the old Input Manager.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EchoVault
{
    public static class VaultInput
    {
#if ENABLE_INPUT_SYSTEM
        static bool Pressed(Key key)
        {
            Keyboard kb = Keyboard.current;
            return kb != null && kb[key].wasPressedThisFrame;
        }

        public static bool Up()      { return Pressed(Key.W) || Pressed(Key.UpArrow); }
        public static bool Down()    { return Pressed(Key.S) || Pressed(Key.DownArrow); }
        public static bool Left()    { return Pressed(Key.A) || Pressed(Key.LeftArrow); }
        public static bool Right()   { return Pressed(Key.D) || Pressed(Key.RightArrow); }
        public static bool Echo()    { return Pressed(Key.Space); }
        public static bool Restart() { return Pressed(Key.R); }
        public static bool Pause()   { return Pressed(Key.Escape); }
        public static bool Confirm() { return Pressed(Key.Enter) || Pressed(Key.NumpadEnter); }
#else
        public static bool Up()      { return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow); }
        public static bool Down()    { return Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow); }
        public static bool Left()    { return Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow); }
        public static bool Right()   { return Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow); }
        public static bool Echo()    { return Input.GetKeyDown(KeyCode.Space); }
        public static bool Restart() { return Input.GetKeyDown(KeyCode.R); }
        public static bool Pause()   { return Input.GetKeyDown(KeyCode.Escape); }
        public static bool Confirm() { return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter); }
#endif

        /// <summary>Returns true and the direction if a move key was pressed this frame.</summary>
        public static bool Move(out Cell dir)
        {
            if (Up())    { dir = Cell.Up;    return true; }
            if (Down())  { dir = Cell.Down;  return true; }
            if (Left())  { dir = Cell.Left;  return true; }
            if (Right()) { dir = Cell.Right; return true; }
            dir = new Cell(0, 0);
            return false;
        }
    }
}
