# Ringside

A 2D wrestling **manager auto-battler** for PC (Unity 6, C#). You manage one wrestler from backyard shows to a big NJPW-style promotion, then watch ~7 minute simulated matches play out (1x, 2x, 3x or skip). The career never ends: rise, peak, fall, climb back.

> Status: **Milestone 0, scaffold only.** The full README (RNG philosophy, 5-Star Formula, Fall cycle, Anti-Annoyance Rules, state/ScriptableObject split, procedural commentary, odds visibility, PoseAnimator and sprite-swap guide) is written as each system lands. See `KNOWN_ISSUES.md` for what exists today.

## Open in Unity
1. Unity Hub → **Add project from disk** → pick this folder. Any Unity 6 (6000.x) editor works; the version file suggests 6000.0.58f1.
2. On first open, `RingsideProjectSetup` runs automatically: it creates a URP asset with the 2D Renderer, assigns it, creates `Assets/Ringside/Scenes/Main.unity` and adds it to Build Settings. Re-run any time from **Ringside → Run Project Setup**.
3. Open `Main.unity`, press **Play**. You should see a 6-rect placeholder wrestler breathing (squash/stretch) and the label `RINGSIDE: Milestone 0 scaffold`.
4. **DOTween** (camera and UI tweens only, never wrestler bodies): import *DOTween (HOTween v2)* free from the Asset Store, run its setup panel, then **Ringside → Run Project Setup** to add the `RINGSIDE_DOTWEEN` define. DOTween is not on Unity's package registry, so it can't be pinned in `Packages/manifest.json`.

## The two tuning loops (one command each)
Requires the .NET 8 SDK. Both compile the exact same source files Unity compiles; nothing is copied.

```bash
dotnet test Tools/Ringside.Headless.sln                      # all NUnit tests (same files as Unity Test Runner EditMode)
dotnet run --project Tools/CareerLogHarness -- 500 12345     # headless career log -> Tools/CareerLogHarness/output/career_log.txt
```

## Layout
```
Assets/Ringside/
  Scripts/
    Sim/ Quality/ Career/ World/   -> assembly Ringside.Core (noEngineReferences: pure C#, enforced by Unity AND a test)
    Animation/ Presentation/ Data/ UI/ -> assembly Ringside.Runtime (MonoBehaviours, ScriptableObject definitions)
    Editor/                        -> Ringside.Editor (project setup)
  Tests/EditMode/                  -> NUnit tests, shared by Unity Test Runner and `dotnet test`
  Data/{Poses,Moves,Wrestlers,TierIntros}/  -> static definitions (data, not code)
  Scenes/ Art/Placeholder/ Audio/
Tools/
  Ringside.Headless.sln            -> Ringside.Core (shared sources), Ringside.Tests, CareerLogHarness
```

`Balance.cs` (in `Scripts/Sim`) is the single home for every tuning constant.
