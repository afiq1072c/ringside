// Silent stand-ins for the parts of the game the director talks to but which never move a wrestler.
using System;
using System.Collections.Generic;
using Ringside.Animation.Pixel;
using Ringside.Data;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.Animation
{
    public static class AnimationDataLoader
    {
        static AnimationDatabase _db;
        public static AnimationDatabase Database => _db ?? (_db = AnimationDatabase.Load(a => null, null, new List<string>()));
    }

    public sealed class PixelWrestlerView
    {
        public string CurrentSprite;
        public int SortingBase, Facing = 1, Lift;
        public bool Visible = true;
        public static PixelWrestlerView Build(Transform parent, PixelLook look) => new PixelWrestlerView();
        public void SetSortingBase(int order) => SortingBase = order;
        public void SetBlood(int level) { }
        public void Wear(PixelLook look) { }
        public void FlashWhite(int frames) { }
        public void FrameTick() { }
        public void SetVisible(bool visible) => Visible = visible;
        public void Show(string sprite, int facing, int liftPx = 0, int shakePx = 0, bool shadow = true) { CurrentSprite = PixelPoseMap.SpriteFor(sprite); Facing = facing; Lift = liftPx; }
    }

    public static class PixelSprites
    {
        public static PixelLook LookFrom(WrestlerLook look, Archetype a, string name) => default;
        public static Sprite ToSprite(PixelCanvas c, string name, Vector2 pivot) => new Sprite();
        public static Vector2 PivotOf(PixelCanvas c) => default;
    }

    public sealed class WrestlerRig
    {
        public static WrestlerRig Build(Transform parent, string name, WrestlerLook look, int order) => new WrestlerRig();
        public void SetSortingBase(int order) { }
        public void ApplyPose(Pose p) { }
    }
}

namespace Ringside.UI
{
    public static class PadNav { public static int ConsumedFrame = -1; }
    public static class UiFormat { public static string ArchetypeName(Archetype a) => a.ToString(); }
}

namespace Ringside.Presentation
{
    public static class UiKit
    {
        public static Color Gold, TeamA, TeamB;
        public static VisualElement Root => null;
    }

    public static class MatchTime
    {
        public static float Speed = 1f;
        public static float DeltaTime => Time.deltaTime * Speed;
    }

    public static class Music
    {
        public static void BeginMatchShaping(bool quietStart) { }
        public static void DropOut() { }
        public static void PlayComeback() { }
        public static void PlayDefeat() { }
        public static void PlayEntrance(Archetype a) { }
        public static void PlayFightBed() { }
        public static void PlayRivalEntrance() { }
        public static void PlayShowdown(float level = 1f) { }
        public static void PlaySting() { }
        public static void SetMatchShape(float goal) { }
        public static void SlamBack() { }
    }

    public sealed class CameraRig
    {
        public readonly Transform transform = new Transform();
        public Vector2? FocusPx;
        public float TargetX;
        public object Cam => null;
        public static CameraRig Ensure() => new CameraRig();
        public Vector2 SpanPx;
        public readonly FightCamera View = new FightCamera();
        public FightShot Shot { get => View.Shot; set => View.Shot = value; }
        public void SetPixelMode(bool on) => View.SnapTo(FightShot.Wide, Balance.PixelRingCenterX, Balance.PixelFeetY - Balance.PixelCameraFeetBias, Screen.width, Screen.height);
        public void SetBackground(Color c) { }
        public void Shake(float amplitude) { }
        public void PunchZoom(float fraction) { }
        public void Nudge(int px, int frames = 2) { }
        public void SnapTo(float x) { }
    }

    public interface IArenaView
    {
        Color SkyColor { get; }
        void SetIntensity(float crowd);
        void Pop(float strength = 1f);
        void HandsUp(float seconds);
        void Ovation(float seconds);
        void SettleCrowd();
    }

    public class ArenaView : IArenaView
    {
        public Color SkyColor => default;
        public static ArenaView Build(Transform parent, int tier, int seed) => new ArenaView();
        public void SetIntensity(float crowd) { }
        public void Pop(float strength = 1f) { }
        public void HandsUp(float seconds) { }
        public void Ovation(float seconds) { }
        public void SettleCrowd() { }
    }

    public sealed class PixelArenaView : ArenaView
    {
        public static PixelArenaView Build(Transform parent, int tier, int seed, ArenaVenue venue) => new PixelArenaView();
        public void SetStory(Ringside.Career.StoryCorner story) { }
        public static List<RopeFlex> Ropes;
        /// <summary>The house lights are down (ClipTests draws the hall dark).</summary>
        public static bool Dark;
        public void HouseLights(bool up) => Dark = !up;
        public void SetRopes(List<RopeFlex> flex) => Ropes = flex;
        public void SetTitantron(Color c) { }
        public void ShakeBarricade() { }
        public void FrameTick() { }
    }

    public sealed class PixelFx : Component
    {
        /// <summary>Someone filming the match (ClipTests) draws the effects.</summary>
        public static Action<PixelFxKind, Vector3, bool> Spawned;
        public void Spawn(PixelFxKind kind, Vector3 world, bool flip = false) => Spawned?.Invoke(kind, world, flip);
        public void FrameTick() { }
    }

    public sealed class ImpactFx : Component { public void SpeedLines(Vector3 at, float strength, Color color) { } }

    public sealed class PixelRefCount
    {
        public static PixelRefCount Build(Transform parent, Transform camera) => new PixelRefCount();
        public int Count { get; private set; }
        public void Show(int count) => Count = count;
        public void Hide() => Count = 0;
        public void FrameTick() { }
    }

    public sealed class MatchAudio
    {
        public static MatchAudio Ensure(Transform parent) => new MatchAudio();
        public void StartCrowd(float intensity01) { }
        public void StopAll() { }
        public void SetCrowd(double crowd) { }
        public void Roar(float strength) { }
        public void Gasp() { }
        public void Sting() { }
        public void Fanfare() { }
        public void RingBell() { }
        public void Pop(float strength = 1f) { }
        public void Impact(bool heavy) { }
        public void Chair() { }
        public void Table() { }
        public void Horn() { }
        public void Tick() { }
    }

    public sealed class SubmissionCueStub
    {
        string _line;
        public bool Visible => _line != null;
        public void Hide() { if (_line != null) StageLog.Add("hold", ""); _line = null; }
        public void Set(float tension, float pulse, string line) { if (_line != line) StageLog.Add("hold", line); _line = line; }
    }

    /// <summary>What the player was told, and when (seconds from the start of the match): move names, banners, commentary.</summary>
    public static class StageLog
    {
        public static readonly List<(float At, string Kind, string Text)> Lines = new List<(float, string, string)>();
        public static void Add(string kind, string text) => Lines.Add((Time.time, kind, text));
    }

    public sealed class MatchHud
    {
        public Action<float> OnSpeed; public Action OnSkip, OnSkipEntrance;
        public MatchPauseMenu Pause;
        public readonly VisualElement Root = new VisualElement();
        public readonly SubmissionCueStub Submission = new SubmissionCueStub();
        public bool CaptionVisible => false;
        public void AddCommentary(string line, Color? color = null) => StageLog.Add("say", line);
        public void Banner(string text, string sub, Color color, float realSeconds) => StageLog.Add("banner", text + (string.IsNullOrEmpty(sub) ? "" : " / " + sub));
        public void MoveCaption(string text, string sub, Color accent, bool heavy, float realSeconds) => StageLog.Add("move", text + (string.IsNullOrEmpty(sub) ? "" : " / " + sub));
        public void PlaceCaption(Vector2 panelPos) { }
        public void HideCaption() => StageLog.Add("unlabel", "");
        public void ClearCommentary() => StageLog.Add("clear", "");
        public void EndCommentaryBefore(float time) => StageLog.Add("next", time.ToString(System.Globalization.CultureInfo.InvariantCulture));
        public void Destroy() { }
        public void Flash(float alpha, float realSeconds) { }
        public void HideBanner() => StageLog.Add("unbanner", "");
        public void HideEntranceCard() { }
        public void ShowEntranceCard(string name, string line2, string line3, Color accent) { }
        public void SetClock(double seconds) { }
        public void SetCrowd(double crowd) { }
        public void SetEntranceMode(bool on) { }
        public void SetFalls(string score) { }
        public void SetMode(string mode) { }
        public void SetMomentum(double a, double b) { }
        public void SetNames(string a, string b) { }
        public void SetSkipLabel(string text) { }
        public void EndPlay() { }
        public void SetSpeed(float speed) { }
        public void SetTitle(string t) { }
        public void ShowControls(bool speed) { }
        public void Tick() { }
    }

    public sealed class MatchPauseMenu
    {
        public static bool IsOpen => false;
        public MatchPauseMenu(Action<float> pick, Func<float> speed, Action skip) { }
    }

    public static class ResultsPanel
    {
        public static void Hide() { }
        public static void Show(MatchSummary s, Action onHighlights, Action onReplay, Action onContinue) { }
        public static VisualElement StarsCard(double stars, string title) => new VisualElement();
    }
}
