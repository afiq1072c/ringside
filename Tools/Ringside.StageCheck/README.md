# Ringside.StageCheck

Plays 150 whole matches through the real `MatchDirector` and `PoseAnimator` (against a stand-in UnityEngine in `Shim/`)
and fails if anyone is drawn 24 px or more from where they were one frame before. It also prints the smaller steps, grouped.

    cd Tools && dotnet test Ringside.StageCheck -nodeReuse:false --logger "console;verbosity=normal"

To follow one match frame by frame: `STAGE_TRACE=seed:fromFrame:toFrame dotnet test Ringside.StageCheck --filter Trace`.

If the director starts using a UnityEngine or game type the stand-ins lack, the build fails: add it to `Shim/`.
