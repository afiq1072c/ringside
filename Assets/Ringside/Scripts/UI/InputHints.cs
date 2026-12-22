using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>Which device the player last used, so button hints can name the right key or pad button.</summary>
    public static class InputHints
    {
        public static bool PadActive { get; private set; }

        public static string For(string key, string pad) => PadActive ? pad : key;

        /// <summary>Set an element's text now and keep it matching the device in use while it is on screen.</summary>
        public static void Bind(TextElement element, Func<string> text)
        {
            element.text = text();
            element.schedule.Execute(() => { var s = text(); if (element.text != s) element.text = s; }).Every(200);
        }

        /// <summary>Call once a frame.</summary>
        public static void Tick()
        {
            var pad = Gamepad.current;
            if (pad != null && PadUsed(pad)) { PadActive = true; return; }
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if ((kb != null && kb.anyKey.wasPressedThisFrame) ||
                (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.delta.ReadValue().sqrMagnitude > 16f)))
                PadActive = false;
            if (pad == null) PadActive = false; // unplugged
        }

        /// <summary>A pad button, d-pad or stick is being used right now.</summary>
        public static bool PadUsed(Gamepad pad) =>
            pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed ||
            pad.startButton.isPressed || pad.selectButton.isPressed || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed ||
            pad.dpad.ReadValue().sqrMagnitude > 0.25f || pad.leftStick.ReadValue().sqrMagnitude > 0.25f || pad.rightStick.ReadValue().sqrMagnitude > 0.25f;
    }
}
