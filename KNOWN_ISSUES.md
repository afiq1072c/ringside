# Known issues and status

Updated at every milestone.

## Milestone 0: scaffold (current)

**Works**
- Folder structure per spec; three assemblies (`Ringside.Core` pure C#, `Ringside.Runtime`, `Ringside.Editor`) plus the EditMode test assembly.
- `Ringside.Core` has `noEngineReferences: true`, and a test asserts it references no UnityEngine/UnityEditor assembly.
- Headless solution: `dotnet test Tools/Ringside.Headless.sln` passes (2 smoke tests). Career-log harness runs and writes a header-only log.
- First-open editor script creates URP 2D pipeline asset, the placeholder scene, and Build Settings entry.

**Not verified yet**
- Unity-side compile and Play were not run here (no Unity editor in the build environment). First real check is when you open the project. If the automatic URP step fails, it logs the manual fallback and the scene still runs.

**Placeholder**
- `ScaffoldBootstrap` (6 colored rects with sine squash/stretch). Deleted in Milestone 3 when the PoseAnimator arrives.
- `Balance.cs` has section headers only.

**Needs a manual step**
- DOTween must be imported from the Asset Store (not available on Unity's package registry).

**Deliberately cut (per spec)**
- Count-outs, timeout draws, No-DQ/Cage/Iron Man, promo click-minigame, popularity decay and promotion patience clocks (v1).
