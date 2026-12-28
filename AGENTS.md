# TITAN project instructions

## Before every task

- Keep TITAN-010 in Assets/_Project/Film. Use Tools/TITAN/Film for Dawnfall. Preserve Boot, its VR settings, the existing cast and the ArtSource/TITAN010 originals. Use only a temporary XR startup override for the isolated film. Never auto-render a full take. Preserve previous captures and respect the current verification budget.

- For TITAN-009 preserve the existing Mehr rig and show ATA in game. Keep ArtSource/TITAN009 masters outside Unity. Preserve Boot, its imported Kia UVs, the staged breach and the shared combat reset. KiaInstall.Run is an explicit Editor migration. Use the current task's verification budget. Never automatically rerun a completed scenario.

- Preserve the TITAN-008 Boot bindings, Generic motion driver, supplied audio banks, optional vendor demo isolation and URP effects. Keep damage independent from replacement visuals. WarInstall.Run and WarPreview are explicit Editor tools. Observe the task's current verification budget.

- For TITAN-007 preserve the saved Boot director, inspector clips, original A and edited B. Keep all five reference images private outside Unity. MehrUpgrade.Run migrates an existing 006B scene and MehrPreview provides the limited Editor witness. Never regenerate finished assets as a verification step. Respect the current task's test and capture limits.

- Preserve the TITAN-006B Boot encounter and left controls. Keep the four local character references out of Assets, logs and external services. BattleInstall.Run is the explicit Editor migration and BattlePreview is the focused synthetic check. Respect the requested capture and test budget.

- For TITAN-006A and 006B follow TITAN-006-Editor.md Revision 4 and only the requested section. Its Editor-only budget supersedes the older full checks, builds and audio replay requirements. Preserve right-hand casting and the existing Boot. Use the short BootSmoke.Run replay for the saved 006A scene, with no more than two Game View captures.

- Read this file, PROJECT_STATUS.md, ARCHITECTURE.md and DECISIONS.md in the project root. Confirm current files and logs before relying on earlier results.
- The only authorized project root is `D:\Projet\190627f`. Confirm the canonical working directory and check for redirected paths before writing. Never inspect, copy from or edit any unrelated project, including Piano-Meta, PianoVR or Viora. Keep artifacts and logs here. Do not edit machine-wide settings, user preferences or unrelated files.
- Verify ProjectSettings/ProjectVersion.txt, the matching installed Editor, package resolution and the active URP asset before modifying the project. Preserve existing work, GUIDs, scene references, input actions and unrelated settings. Review the initial state and final differences. Never discard work to obtain a clean build.
- TITAN-Playtest.md Revision 3 supersedes conflicting TITAN-Next.md instructions starting at TITAN-005. Run only the requested ID. Preserve native Quest 3, Windows Editor Link preview, desktop profile, XR package pins, original music and diagnostic garden. Keep ArtSource outside Unity work and preserve the original masters. No unrelated gameplay, SDKs, upgrades, commits, headset installation or publishing without explicit authorization.

## Engineering rules

- Keep project-owned content in Assets/_Project. Keep Unity-managed XR settings in their package locations. Prefer small modules with explicit dependencies. Keep UnityEditor code under Editor.
- Isolate XR device access from gameplay. Keep rules and state independent of presentation. Replace visual prefabs, meshes, materials and animation through serialized references without changing gameplay. Keep controller-free native Quest 3 as the primary path. Maintain distinct Android and desktop profiles and verify each target independently.
- Target 72–90 FPS. Minimize CPU and GPU cost, overdraw and draw calls. Avoid managed allocations in frame loops, repeated scene searches, LINQ, string formatting and per-frame instantiation. Cache references and reuse buffers. Profile on the target before claiming performance.
- Use the pinned Editor and project-local logs. Run relevant compilation, validation and regression checks. Never force-close an Editor, delete a lock or silence validation to claim a pass.
- For Boot changes, run Titan.Editor.FirstLightSetup.Verify on the saved scene. It includes BootChecks.Verify. Exercise input changes with the CLI Play Mode test in PROJECT_STATUS.md. Keep its synthetic hand injection and XR startup override confined to that test. F8 simulation requires a development context without a running display. Preserve previous build directories. Choose a new output directory for each release or revision.
- Keep Staging-TITAN-003 and standalone Checks outside Assets. Maintain a single imported copy of the supplied sources and separate audio clips. Extend the installed prefab and serialized references in place. Never replace a live scene to repeat setup.
- Apply artificial locomotion only to the upright XR Origin. Use fresh tracking-space samples, session focus and stable yaw. Preserve automatic open-palm rest across tracking drops. Keep palm, finger and pinch validity separate. No visibility, height, tutorial or return-to-center gate. On palm loss stop planar travel immediately, cancel dodge, discard gesture history and descend safely. Freeze on focus loss. Re-arm on an open hand. Verify both eyes on device before reporting stereo, sharpness or performance.
- Run MeadowPlaytest.Verify after FirstLightSetup.Verify for ENV01. Preserve the active Boot references, exclusive bridge LODs, replacement assets, hand-only diagnostics and build stamp. Inspect real Game View captures before handoff. Keep simulated observations distinct from XR hardware evidence. Use the root Build-TITAN-005.ps1 for this Android release only.
- Preserve the shared FirstLight audio owner. Use WakeCue for synchronized additions. Repeat the two live loop seek checks when changing sound. Android builds use Titan.Editor.QuestBuild.Build with a fresh destination. Check native libraries and merged manifest before claiming APK success. Keep device claims separate from simulation.
- Keep hand input controller-free. Require an open hand to arm after tracking loss, reserve a pinch for one action until release and cancel invalid selections. Preserve one XR Origin, tracked stereo camera and listener. Do not duplicate the XR Hands sample GUIDs via a second sample import.

## After implementation

Checkpoint each Unity milestone in PROJECT_STATUS.md with results, paths, pending checks and the next step. Update all four root documents after implementation. Retain still-valid rules. Record evidence and untested behavior separately. Report concisely in Persian in at most 20 lines. Include task ID, verified root, changes, relevant versions and files, actual tests, errors, blockers and strictly necessary manual actions. Separate VERIFIED, IMPLEMENTED BUT UNTESTED and BLOCKED. Never infer headset success from a build.
