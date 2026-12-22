// Just enough of UnityEngine to run the match director headless (no rendering, no audio). Not Unity.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z = 0f) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static bool operator ==(Color x, Color y) => x.r == y.r && x.g == y.g && x.b == y.b && x.a == y.a;
        public static bool operator !=(Color x, Color y) => !(x == y);
        public override bool Equals(object o) => o is Color c && c == this;
        public override int GetHashCode() => (r, g, b, a).GetHashCode();
        public static Color white => new Color(1, 1, 1);
        public static Color black => new Color(0, 0, 0);
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color Lerp(Color x, Color y, float t) => new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
    }

    public static class Mathf
    {
        public static float Abs(float v) => Math.Abs(v);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float MoveTowards(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        public static float Round(double v) => (float)Math.Round(v);
        public static int RoundToInt(double v) => (int)Math.Round(v);
        public static float Round(float v) => (float)Math.Round(v);
        public static int RoundToInt(float v) => (int)Math.Round(v);
        public static int CeilToInt(float v) => (int)Math.Ceiling(v);
        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Sqrt(float v) => (float)Math.Sqrt(v);
    }

    public static class Time
    {
        public static float deltaTime = 1f / 60f;
        public static float unscaledDeltaTime = 1f / 60f;
        public static float time;
        public static float unscaledTime => time;
        public static int frameCount;
    }

    public static class Debug
    {
        public static readonly List<string> Errors = new List<string>();
        public static void Log(object o) { }
        public static void LogWarning(object o) { }
        public static void LogError(object o) => Errors.Add(o?.ToString());
        public static void LogException(Exception e) => Errors.Add(e.ToString());
    }

    public class Object
    {
        public static void Destroy(Object o) { }
        public static T FindAnyObjectByType<T>() where T : class => null;
    }

    public struct Quaternion { public static Quaternion Euler(float x, float y, float z) => new Quaternion(); }

    public class Transform : Object
    {
        public Vector3 localPosition, localScale;
        public Quaternion rotation;
        public Vector3 position { get => localPosition; set => localPosition = value; } // everything sits under unmoved parents
        public GameObject gameObject;
        public void SetParent(Transform parent, bool worldPositionStays) { }
    }

    public class GameObject : Object
    {
        public readonly Transform transform = new Transform();
        public GameObject(string name = "") { transform.gameObject = this; }
        public T AddComponent<T>() where T : class, new()
        {
            var c = new T();
            if (c is Component comp) comp.gameObject = this;
            return c;
        }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Component() { gameObject = new GameObject(); }
        public Transform transform => gameObject.transform;
    }

    public sealed class Coroutine
    {
        public readonly Stack<IEnumerator> Stack = new Stack<IEnumerator>();
        public float WaitLeft;
    }

    public sealed class WaitForSeconds { public readonly float Seconds; public WaitForSeconds(float s) { Seconds = s; } }

    public class MonoBehaviour : Component
    {
        readonly List<Coroutine> _routines = new List<Coroutine>();

        public Coroutine StartCoroutine(IEnumerator e)
        {
            var c = new Coroutine();
            c.Stack.Push(e);
            if (Run(c)) _routines.Add(c); // Unity runs up to the first yield at once
            return c;
        }

        public void StopAllCoroutines() => _routines.Clear();

        /// <summary>The part of a frame after Update: resume every waiting coroutine.</summary>
        public void RunCoroutines()
        {
            foreach (var c in _routines.ToArray())
            {
                if (!_routines.Contains(c)) continue;
                if (c.WaitLeft > 0f) { c.WaitLeft -= Time.deltaTime; continue; }
                if (!Run(c)) _routines.Remove(c);
            }
        }

        static bool Run(Coroutine c)
        {
            while (c.Stack.Count > 0)
            {
                var top = c.Stack.Peek();
                if (!top.MoveNext()) { c.Stack.Pop(); continue; }
                if (top.Current is IEnumerator nested) { c.Stack.Push(nested); continue; }
                if (top.Current is WaitForSeconds w) c.WaitLeft = w.Seconds;
                return true;
            }
            return false;
        }
    }

    public class Sprite : Object { }
    public class SpriteRenderer : Component { public Sprite sprite; public bool enabled, flipX; public int sortingOrder; }
    public class TextAsset : Object { public string text; }
    public static class Resources { public static T Load<T>(string path) where T : class => null; }
    public static class Screen { public static int width = 1920, height = 1080; }
}

namespace UnityEngine.Rendering.Universal
{
    public class Light2D : UnityEngine.Component { public enum LightType { Global } public LightType lightType; public float intensity; }
}

namespace UnityEngine.InputSystem
{
    public sealed class ButtonControl { public bool wasPressedThisFrame; }
    public sealed class Gamepad { public static Gamepad current => null; public ButtonControl buttonSouth; }
    public sealed class Keyboard { public static Keyboard current => null; public ButtonControl spaceKey, enterKey, numpadEnterKey; }
    public sealed class Vector2Control { public UnityEngine.Vector2 ReadValue() => default; }
    public sealed class Mouse { public static Mouse current => null; public ButtonControl leftButton; public Vector2Control position; }
}

namespace UnityEngine.UIElements
{
    public class VisualElement
    {
        public VisualElement parent;
        public IPanel panel;
        public void RemoveFromHierarchy() { }
    }
    public class Button : VisualElement { }
    public interface IPanel { VisualElement Pick(UnityEngine.Vector2 p); }
    public static class RuntimePanelUtils { public static UnityEngine.Vector2 ScreenToPanel(IPanel p, UnityEngine.Vector2 s) => s; public static UnityEngine.Vector2 CameraTransformWorldToPanel(IPanel p, UnityEngine.Vector3 w, object cam) => default; }
}
