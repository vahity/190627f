# TITAN project status

## TITAN-010 · Dawnfall · Editor only

The interrupted work resumed with the film scripts present and no generated scene. Completed FilmSession and returned the swept displacement to the shared FlightMotor lesson logic. The first dependency import stopped at CS0619 in Timeline 1.8.7 before Play Mode. Logs/TITAN-010/dawnfall.log retains that error. After normal exit from the Safe Mode prompt, the Editor's built-in Timeline 6.7.0 resolved it. UPM resolved Recorder 5.1.8 and OpenImageIO bindings 1.0.2. The focused project compile completed. No XR package change, build or full render.

Assets/_Project/Film/Dawnfall.unity saved with 26 material copies plus actor and foliage materials. The serialized film assets use Forward+, HDR, four cascades, 4096 main shadows at 126 m, SSAO after opaque, depth and high TAA. The inexpensive check used 1024 shadows and sparse rendering outside capture windows. Boot SHA-256 remained 1D898B7D6E3E4DED1A1F55BEC6D8464E218C2CD610E46722F1A7EAFB6792773A. PC_RPAsset remained FE9C5BD39E2A865F660F6007A32DBFF0964FB50E2A9090E55E4EFD0EB2273F2E.

One autonomous preview in Logs/TITAN-010/take.log, one active mono camera and listener, XR initialization off and simulated 30/60 Hz. The offering broke at 6.27 s. Approach triggered at 12.10 s. The player reached the 31 m mark and Roar at 17.57 s. BattleLoop was playing at 22.50 s with 19600 loop samples and offline audio time 22.485 s. Observed charged and quick impacts, stagger, dodges, leap at 35.13 s and continuous Fall framing from 42.23 to 51.50 s with return to stride. Inspected both 960×540 frames at Captures/TITAN-010/check-20261228-105122-51b5a3ab/breach.png and combat.png. They show the rupture and upper-body impact without HUD. Depth and motion vector requests were logged. The two stills do not establish temporal stability.

Preview failed by timeout at 119.03 s, exit 1. Twenty launches included one scenery break and 19 damaging hits. No more shots followed 58.60 s, ATA remained at 627 HP and the player at 88 HP. Boot, XR startup and PC_RPAsset were restored. After the run, corrected two possible failure paths in DawnTake and AtaFilmPilot. Late release now retains at least 11.5 cm for the 9 cm punch threshold. Rejected charges require an open sample before a new fist even during recovery. Added interruption and cadence logs. The original trace did not identify the precise rejected input. No second preview or compile after this edit.

Next authorized check should confirm continued attacks beyond 60 s, both collapses, victory and final hold before any long export. No exported sequence, WAV sync at the last impact, linear EXR, GI bake, quality-scale performance or temporal review was verified. See TITAN-010-FILM.md. No TITAN-011 work.

## TITAN-009 · ATA breaks through · Editor only

KiaInstall.Run saved the existing Assets/_Project/Scenes/Boot.unity in Unity 6000.7.1f1 with PC URP 17.7.0. Assets/_Project/Art/Kia holds the three runtime inputs, Travertine shader, materials and Frontage.asset. The source FBX supplied 19 meshes. Boot has 21 breakable groups including three pavement zones, 637 baked pieces and 1064 target bindings overall. Keep the existing Mehr rig. Tune Duel on StoneKing, KiaBreach and AtaHud on Mehr | encounter and roll trim on FlightMotor.

One compile and one accelerated synthetic Play Mode session exited 0. Logs/TITAN-009/ata.log records 6° raw and neutral, 0 strafe, 5.000 m integrated and free, 3.717 m into the wall. Synthetic holds of 0, 1 and 2 s plus punch released 0.028, 0.528 and 1.000 power. Two swept 120 m/s bolts at preset minimum and maximum power removed 12 and 50 HP. Hurl took 15 HP. Stagger occurred. Subsequent accelerated direct contacts crossed both thresholds at 1038 and 488 HP. Both falls and rises returned to stride. At 0 HP ATA remained down for the observed 5.70 s. Lesson reset restored 1500/100, all module visibility and colliders, origin, Practice and daylight parameter.

Final rig samples showed arm and wrist motion during emergence, roar, walk, stagger, throw, recovery, fall and get-up. Mask 0x1F93 confirms nine driver states including the two reaction overlays. Retreat, run, punch and pound were not observed in this session. Battle playback was flagged active. The run did not verify audio quality, sustained fights, player defeat, pinch restart, all targets or headset behavior.

Reviewed Logs/TITAN-009/Kia.png and ATA.png. The signs are legible, with Daily Market on the left. Fourteen groups fractured and seven remained intact during Rise. The boss bar overlapped the forehead and reflected windows and shafts were bright. Raised the bar and near waypoint, reduced sky and glass brightness, added a pavement tree surround and adjusted Editor API and static cleanup warnings after capture. No second compile, preview or build. The log also contains nonblocking licensing token and D3D12 diagnostics. Next check both eyes, approach and fast casts, dash braking, melee telegraphs, fall recovery and pinch restart on device.

## TITAN-008 · Combat · Editor only

One background Blender read sampled 13 Mixamo skeletons, with root travel removed from locomotion. Logs/TITAN-008 has ReadMotion.py, pose samples, motion.log and sounds.tsv. Audio inventory covers all 50 spatial effects, Arrival (12 s), BattleLoop (58 s) and the alternate Battle (64 s). Keep FirstLight and MeadowWind for exploration. Approved visual references stay outside Assets. No giant model changes.

Unity 6000.7.1f1 / PC URP 17.7.0 saved Boot. First Light / FlightMotor contains 12/9/14 m/s, 5 m in 0.2 s, 0.45 s cooldown, 20 m leap and 120 m/s cast. FirstLightMeadow / Mehr | encounter hosts StoneKing, MehrMotion, CombatSound, CombatEffects and MehrDialogue with empty CombatDialogues. One session exited 0. Logs/TITAN-008/combat.log records synthetic charge and release, two separate rock cuts, chest hit, Roar, Hurl, Run, battle playback, 407 targets and 292 local bays. Inspected emergence.png and impact.png. No compiler error or exception observed. Token refresh and DX12 warnings were nonblocking.

Synthetic dash displacement was only 0.12 m. The cause was not logged. After the pass, requested the peripheral shader under closed lids and changed future observation to elapsed time with rejection logging. No retest. Check a clear lateral lane first, with continuous tracking. Keep tracking, focus and collision stops. Full loop seam, sustained combos, every prop, reset, XR visuals and hardware performance remain unverified. No build.

## TITAN-007 · Mehr B · Editor only

- Art checkpoint. Existing Blender B, relief and 13 WAV exports in ArtSource/Exports/MehrB retained on resume. ArtSource/Logs/Mehr007.log records generation. Logs/TITAN-007/before.csv identifies unchanged control scripts and source A. The 006B scene had not yet been migrated on resume.
- Unity checkpoint. Unity 6000.7.1f1 with PC URP 17.7.0 saved Assets/_Project/Scenes/Boot.unity through MehrUpgrade.Run. The B meshes, Carving shader, MehrB prefab, 121 terrain sections, 407 targets including 292 BreakBay instances, five roar banks and two 1,024,000-sample loops are integrated. FirstLightMeadow / Mehr | encounter / MehrDialogue / CombatDialogues has seven empty arrays, 20–30 s. The original meadow prefab, ThrowGesture, HoverPilot, FlightMotor, A master and A generator matched their initial hashes.
- Single Editor pass, exit 0. Logs/TITAN-007/mehr.log records the F10 handler, a 50 m spawn, Roar, separate hits on stone-01 and stone-05, Hurl, a wound and recovery into renewed movement. Both score sources were playing. No compiler error or runtime exception was logged. Licensing token refresh and DX12 info queue warnings did not block the pass. Inspected emergence.png from the simulated eye and face-inspection.png from a detached camera, both 1600 × 900. No other captures or builds.
- Close-up exposed triangular gaps in the chin. Corrected the sculpt generator and reconnected 3,572 existing triangles in the Unity high-detail Jaw.asset index buffer after the pass. The preview predates this fix. The completed B master, transfer files and reduced LOD were preserved. Do not overwrite the fixed Unity jaw with the original export. Next inspect the corrected chin and distant transition, judge likeness, test sustained combat, directional reactions, audio loops, future dialogue, reset and device comfort. The sky, ridgeline and clouds remain scenic. Small loose stones use whole-object removal. No hardware evidence.

## TITAN-006B · Editor only · Revision 4

- Surface checkpoint. Logs/TITAN-006B/shader-before.txt preserves the DX12 VertexPositionInputs error. DawnSurface now includes URP Core before Lighting. Casts previously filtered to Default, travelled up to 56 m and relied on simplified UCX. The new path uses the bridge face mesh, explicit collision mask, straight sweeps and 9 s lifetime. Gesture thresholds are unchanged.
- Encounter checkpoint. Mehr006B.py authored the 17-part Blender hierarchy and three synthetic sounds. BattleInstall binds the scene, prepared break cells, terrain, pools and StoneKing. Tutorial completion allows 13 s of practice. F10 starts the encounter in Editor. Hold left pinch to open the panel, then hold right pinch one second and release to reset.
- One Editor pass in Logs/TITAN-006B/mehr.log saved Boot with nine playable bays and 30 cypresses. Direct EmberFlight launches broke the practice rock, hit shafaq-48 on layer 8 and crossed the opening on shot two at z=52.28. The encounter reached Roar. The original DawnSurface error did not recur. ThrowGesture and HoverPilot hashes match. FlightMotor now signals replay. No builds.
- The pass exited 1. The collapsed Game View produced unusable 1456×18 breach.png and roar.png. A reserved HLSL identifier in Mehr and native MaterialPropertyBlock construction before Awake were corrected. The witness now has a fixed target for future use. Only the corrected compile ran afterwards. Logs/TITAN-006B/compile.log records DX12 success, exit 0. No second Play Mode run or additional images. JobTempAlloc warnings occurred on shutdown. Visual fidelity, final colors, likeness, debris motion, attacks, armor, terrain contact, reset and hardware remain unverified. Next check a full-size view on the headset, including firing through a breach while turning.

## TITAN-006A · Editor only · Revision 4

- Input checkpoint. HoverSettings, HoverPilot, FlightMotor and FlightGuide now use open flicks for dash and leap, a latched left fist for yaw and F9 for reduced motion. Right throw source and projectile settings retained. See Logs/TITAN-006A/before.csv.
- Art checkpoint. Editor/Isfahan and DawnGeometry target the existing Boot and FirstLightMeadow. Two captures and a brief joint replay are the verification budget. The 005 validation and build instructions below are historical.
- Editor checkpoint. Fixed MotionFeedback CS0136 before Play Mode. Logs/TITAN-006A/after-fix.log records one synthetic pass in saved Boot, 17 targets, 19.991 m lift, landing and 27.79° pivot without head displacement. PC_RPAsset ran at scale 1, 4x MSAA, no post AA and 68 m soft shadows. ThrowGesture and EmberFlight hashes match. No build or full suite.
- Capture review. Logs/TITAN-006A/rest.png and apex.png show the sun and bridge but predate a material fix. Dawn.mat had resolved the original sky shader, hiding the new ground, plants and cliffs. Corrected its GUID and noise binding, gave DawnSurface a unique name and changed the installer to load by path. Confirmed the GUID on disk only. No further compile or render under the budget. Next check the meadow, upward flick and head-centred turn while casting in one headset session.

## TITAN-005 · Revision 3

### Checkpoint 1 · Input and content audit

Root D:\Projet\190627f, 6000.7.1f1, URP 17.7.0. All original project hashes matched the last 004 inventory. Boot is the first enabled global scene, followed by SampleScene. Windows inherits that list. The last user Editor.log loaded Boot at line 425, identified Oculus at 1842, listed XR_EXT_hand_tracking and Hand Tracking Subsystem at 1849 and 1881 and emitted a TITAN-004 render target of 1824×1968 at 1940–44. The 1×1 eye readings were normalized viewports. See Logs/TITAN-005/previous-session.txt. No developer joint recording or APK was available. Cannot attribute the physical failures to any one cause. The local builds predate 004. ENV01 was absent from Unity. The old garden was inactive, with one active locomotion owner. FirstLightSetup creates the old meadow only on explicit install. No normal startup generator was found.

Logs/TITAN-005/baseline.log records a simulation using the actual serialized 004 settings. Missing finger curl disarmed a valid palm, then returning open 10 cm off center stayed disarmed. Stage 0 disabled both gestures. OpenXRHands.Capture also required the thumb, index, wrist and every curl segment. HoverPilot required pinch arming, near-level angle, 450 ms and return within 6.5 cm, with dash requiring roll and translation. Loss, time gaps and pinch reset several independent gates. XR Hands Dynamic updates feed the source before MonoBehaviour.Update. PinchInteractor (-200) and FieldMonitor (-150) previously consumed the pinch before FlightMotor (-100). BeforeRender drives visuals. Previous CLI gesture tests bypassed joint decoding. Next replace these gates and test both sides through the decoder. Imported 17 derivative FBXs and nine PNGs from ArtSource via Assets/_Project/Art/ENV01. AndroidPlayer and bundled SDK, NDK and JDK still absent.

### Checkpoint 2 · Controls and decoder

Logs/TITAN-005/input2.log records successful compilation and 115 assertions including simulated 72/90 Hz movement, two-finger fists, flick/return, invalidation, throw release and tutorial timeout. One second of forward input covered 3.598/3.593 m including acceleration. The previous generator's removed prompt reference was corrected after the first compile. HandDecoder now separates palm position and rotation from finger and pinch data. HoverPilot and ThrowGesture consume independently of lesson stage. Next verify actual scene links, synthetic joint replay through OpenXRHands, art, live audio and screenshots. Physical thresholds remain provisional.

### Checkpoint 3 · Active scene integration

Logs/TITAN-005/art4.log records the migration of the existing Boot and FirstLightMeadow prefab. The exported ENV01 files are bound to three URP Lit surface sets, the ten UCX instances, Sunfall and the Shafaq crossing. The single bridge LODGroup swaps 9/9/9 modules for 1 distant skyline. The source assembly remains untouched. A first absolute-path bake failed and the next required explicit cubemap import. Relative asset paths and TextureImporterSettings produced Courtyard and Arcade 128 px specular EXRs. The saved scene has 484 objects, 17 FBX and 9 PNG dependencies, one rig, one camera, one listener and no missing references. Stamp 20261226-2353Z. Next inspect Play Mode captures and collisions. Device visibility remains untested.

### Checkpoint 4 · Input replay and review

The initial batch run could render the camera but had no real Game View. A dedicated -titanGameView Editor run in Logs/TITAN-005/view2.log passed both directions, three jumps, collisions, throw, menu and loop checks. Its images are archived in Logs/TITAN-005/review-before. The impact looked too circular. Replaced its opaque disk with a feathered scorch and pooled sparks. Extended coverage to a tilted rest and a late release. Logs/TITAN-005/checks.log reports 121 motion assertions, 12 pinch checks and 362 audio gain samples. One subsequent Editor run in finalview.log failed the stationary jump threshold with a displayed peak of 0.62 m. Cause unconfirmed. Keep the >0.62 m assertion and collect more precision.

The replay had used the same left finger order for both hands and an inverted fallback rotation. XR Hands 1.10 Runtime/Gestures/XRHandOrientationUtility.cs defines the palm face as local −Y. The left wrist-to-middle cross little-to-index vector points dorsally. Matched fallback to +Y, mirrored the simulated right hand and now check retained 22° tilt when fingers disappear. The sign of the initial rest is retained throughout motion. Next rerun live checks and inspect the new Game View images.

### Checkpoint 5 · Verified Editor play and capture review

Logs/TITAN-005/replay5.log passed the jump checks and both audio seeks. A Game View render-target size mismatch left a stale bridge PNG. BootSmoke now restores the prior camera target before requesting screenshots, retries the bridge capture if necessary and checks all six timestamps and file sizes. The final Logs/TITAN-005/gameplay.log exited 0 with 38 Play Mode assertions including six fresh screenshots. No threshold was lowered. Simulated joint poses pass through OpenXRHands, HandDecoder and live Update in Boot with local XR startup temporarily disabled. This run tested low palm, mirrored sides, pitch with missing fingers, dropout, closed return, open off center, both flick directions, no reverse trigger, pinch isolation, three jumps, one per fist, ceiling and landing, pillar collision, charge, stationary and loss suppression, one shot on the stone and a second distinct throw into the ground. Measured peaks were 0.6499, 0.6499 and 0.6500 m with forward displacements 0, +1.20 and −1.20 m. Diagnostics, tutorial replay, skip, continuous wind and both playing music transitions at 37.771 and 60.768 s passed.

Reviewed Logs/TITAN-005/{launch,spawn,bridge,pillar,flight,impact}.png at 728×322. These are actual Windows Editor Game View images from synthetic play. The separate *-camera.png renders are 1600×900. The opening frames the sun through the arch with the pillar on the right. The bridge close view shows the tiled pavilion. The stone retains a feathered scorch after impact. Small text is easier to read in launch-camera.png. The stone, diagram hints, impact cues and procedural fire remain provisional. No stereo, headset response or sustained 72 Hz claim.

### Checkpoint 6 · Quest handoff

Logs/TITAN-005/validated.log exited 0 after final Play Mode. Boot and Windows validation passed again, including all 484 objects and 121 movement checks. Of 264 prior Unity files, 21 changed and none disappeared. All 91 additions including metadata are under Assets/_Project. The sole ProjectSettings difference is AndroidBundleVersionCode from 1 to 5.

Android validation from the Windows Editor uses the Android settings group. Zero blocking issues and two recommendations remain. Touch pairing is optional for this controller-free player. The OpenXR package checks SSAO across renderers, including the preserved desktop path. Mobile Forward has no SSAO. The Unity licensing access token warning did not block Editor testing. Logs/TITAN-005/preserved.txt confirms all 930 protected files unchanged and all 26 imported FBX/PNG hashes identical to source. The root documents and Build-TITAN-005.ps1 accompany the Unity file lists in Logs/TITAN-005/modified.txt and added.txt.

BLOCKED. Logs/TITAN-005/android-toolchain.txt shows no AndroidPlayer, SDK, NDK or OpenJDK for 6000.7.1f1. No APK, Android build profile, merged manifest, ABI inspection or headset result exists. In Unity Hub select Installs → 6000.7.1f1 → Add modules → Android Build Support with Android SDK & NDK Tools and OpenJDK. With Unity closed, run `.\Build-TITAN-005.ps1` from this root. The intended new Development output is Builds/TITAN-005/Quest3/TITAN-005.apk, com.titan.firstlight.quest, 0.1.0 code 5. The script runs QuestBuild.Build including Android validation, Boot-only profile, ARM64 library and aapt manifest checks. Review Logs/TITAN-005/android.log and AndroidManifest.txt after success.

On an authorized Quest 3 test, enable hand tracking and confirm the startup label reads TITAN-005 / 20261226-2353Z / Android with mobile quality. Relax the left hand open and low, tilt in four directions, flick sideways and return. Close once at rest, while steering forward and while steering backward. Hide and return a closed hand, then reopen. Check for no stale action or drift. Close the right hand, thrust at the stone and open. Compare a stationary release. Hold left pinch one second to toggle diagnostics. With the panel open, tap left pinch to recenter, tap right pinch to skip or hold right pinch one second and release to replay. Check eye sizes, tracking, comfort, sound and impact frame times on device. Stop at TITAN-005.

## TITAN-004 · Native Quest 3 hands and movement history

The following build commands document earlier revisions only. The current Android entry point is Build-TITAN-005.ps1.

**VERIFIED in Windows Editor** · A, B and C checkpoints completed for the installed tools. **BLOCKED** · No Android module, APK, merged manifest or device run. The intended output is `Builds/TITAN-004/Quest3/Titan004.apk`. The file does not exist. See the final checkpoint below.

### A · Android configuration checkpoint

- Read TITAN-Next.md revision 2. Root D:\Projet\190627f, Editor 6000.7.1f1, URP 17.7.0 and XR versions unchanged. The operator reported working hands in Editor Link and missing hands in the TITAN-003 Windows Player. Android is now primary. Preserved the existing Windows profile and build history.
- QuestBuild.Configure wrote Android-only player settings, one OpenXR loader on startup, Meta Quest Support with Quest 3 enabled, Hand Interaction Profile, automatic Hand Tracking Subsystem and single-pass rendering. Mobile uses Forward, scale 0.8, 1x MSAA. The first run exposed missing automatic Android settings creation without the module. The next exposed a package check reading the selected group. The fix creates the missing project subasset and scopes the group selection to validation, restoring it in finally.
- Logs/Titan004-config2.log passed cross-target checks in Windows Editor. Three nonfatal recommendations concern Touch pairing, SSAO and input polling. Mobile has no SSAO. Logs/Titan004-startup.log passed the baseline simulated Boot and interactions before motion replacement. Added timed Android development status and periodic TITAN-004 logcat output.
- BLOCKED on native BuildProfile creation, Android compilation, merged manifest, APK and hardware checks. This Editor installation has Windows support only. No Android Build Support, bundled SDK, NDK or OpenJDK. Unity requires an installed platform GUID for BuildProfile.CreateBuildProfile. QuestBuild contains the profile recipe. Next implement and verify horizontal movement.

### B · Movement checkpoint

- Boot now uses HoverPilot and FlightMotor for relaxed calibration, proportional planar tilt, two lateral dodges, single fist-edge jumps, temporary descent and re-arm. FlightGuide teaches signed travel, both flicks and a fist. FieldMonitor supports hand-only skip, replay and recenter. No viewport gate or height steering remains active.
- Logs/Titan004-motion3.log recorded 293 deterministic assertions including 72/90 Hz movement, 12 pinch checks and 34 simulated Play Mode assertions. At those rates a second of steering covered 1.058/1.056 m and tracking-loss braking covered 0.409/0.411 m. The first obstacle fixture began inside the canopy. Moving it outside exposed small repeated acceleration attempts at contact. Clearing the motion gate now requires neutral re-arm. Retest approached 0.378 m and stopped at 0.0000 m/s. A separate low ceiling shortened the jump and the rig returned to ground.
- Pending physical hand and comfort checks. Next integrate motion sound, visual cues, continuous music and run the complete verification.

### C · Motion feedback and verification checkpoint

- MotionFeedback, MotionTrail, FirstLight and ScoreLoop add pooled directional sound, a jump ripple, peripheral trails and speed-dependent air. The two original WAVs are unchanged. MotionFeedback generates four temporary, replaceable non-musical noise cues at startup. WakeCue exposes the scheduled DSP start. Opening replay does not restart the music.
- A first live Editor DSP test (Logs/Titan004-sound.log) found that the reused deck at transition two played from the intro. Queue now resets the finished voice before seeking. Logs/Titan004-loops.log passed 40 synthetic Play Mode assertions including hand-only skip/replay, timed development status, jump cues, speed-dependent wind, both DSP boundaries and voice position. Transitions at 37.771 s and 60.768 s reached samples 708992 and 708864 respectively. Maximum seek discrepancy rounded to 0.000 s. 362 gain samples passed. Device audio balance and perceived looping remain unverified.
- Next recheck toolchain availability, configuration idempotence, validation and preservation of earlier builds. Android package and device checks depend on Android Build Support.

### Final checkpoint and next step

- Logs/Titan004-final.log records exit 0 on the repeated installation. Android settings queried from Windows Editor have zero reported validation errors and two nonfatal OpenXR recommendations (Touch pairing and SSAO across renderers). Input priority is now enabled. Windows validation had no issues. The scene passed 419-object checks with one rig, camera and listener, 2 × 26 joint bindings and no missing references or scripts. The final run passed 12 pinch checks, 293 movement assertions and 362 gain samples. Unity still reported licensing client validation and token messages without blocking the Editor.
- Logs/Titan004-preservation.txt records 264 project files unchanged across repeat installation and 903 earlier build files unchanged since the initial inventory. Windows profile, PC URP, existing Standalone XR subassets, WAVs and packages were preserved. Logs/Titan004-preview.png is a simulated desktop view. Logs/Titan004-settings.txt is the desktop configuration. Neither establishes headset performance.
- Logs/Titan004-toolchain.txt records the missing module. In Unity Hub select Installs, the gear for 6000.7.1f1, Add modules, Android Build Support with Android SDK & NDK Tools and OpenJDK. After installation, check the module versions, close the project Editor and run the command below in this root. The recipe creates a separate TITAN Quest 3 native profile for Boot, checks settings with Android active, builds a fresh Development APK and runs InspectApk. It refuses to overwrite an existing output directory. Review Logs/Titan004-AndroidManifest.txt for one com.oculus.permission.HAND_TRACKING, one oculus.software.handtracking, VR headtracking and Quest 3 support. Confirm the selected Android API levels and ARM64 IL2CPP libraries. These steps have not run here. Do not install on the headset as part of this automation.

```powershell
& 'D:\Unity Data\6000.7.1f1\Editor\Unity.exe' -batchmode -nographics -quit -projectPath $PWD.Path -buildTarget Android -executeMethod Titan.Editor.QuestBuild.Build -logFile "$PWD\Logs\Titan004-apk.log" | Out-Null
```

### IMPLEMENTED BUT UNTESTED on Quest 3

1. On a separately provisioned Quest 3, enable hand tracking, clear the play area and launch the native app without controllers. Check both eyes, pose, music, missing-hand messaging and the four-second status. Capture on-device logs with `adb logcat -s Unity | Select-String 'TITAN-004'`. Verify runtime, EXT, subsystem, left and right tracking, fresh palm/curl, frame time and eye targets. Measure actual FPS and comfort separately from Editor.
2. Rest the left elbow by the ribs. Hold the open palm steady and up for 0.45 s. Test height-only motion and head turns. Tilt forward and back, then roll and slide at least 12 cm to the same side in 250 ms, returning to neutral between sides. Open then close a fist once in place. Retry after landing and reopening with the palm 8–12 cm forward or back before closure. Check tracking loss midair, recapture closed, focus loss and safe landing. Check that pinch alone cannot jump.
3. Hold a free left pinch for one second, then release to use the panel. Tap left to recalibrate, tap right to skip or hold right for one second and release to replay the lesson. Hold left again to dismiss. Right free pinch still lights the orb. Listen through both crossfades and confirm no replay stacking. Test the Windows Editor garden separately with F4. F3 panel, F5 wake replay, F6 blink skip and F7 lesson reset remain available. F8 without a running display starts development simulation. Use WASD to tilt, Shift+A/D to dodge, E/Q to reach forward/back, F for fist and Space for loss.

## TITAN-003 · First Light history

**VERIFIED**

- Root `D:\Projet\190627f`. Unity 6000.7.1f1, URP 17.7.0 and the XR stack in the foundation table are unchanged. The six archive entries were staged under Staging-TITAN-003 outside Assets. TitanGlide.cs, TitanEyelids.shader, FirstLight.wav and MeadowWind.wav each have a single SHA-256-identical import. Checks remained outside Assets.
- Assets/_Project/Scenes/Boot.unity starts in the switchable FirstLightMeadow prefab. Runtime/Core, Gameplay, XR and Presentation connect the existing hands to flight, the opening, the adaptive lesson and on-demand render diagnostics. Art/FirstLight and Audio hold the replaceable content. Editor/FirstLightSetup.cs and MeadowFactory.cs author the scene and assets. Repeating installation preserved the scene and prefab hashes. See Logs/Titan003-repeat.log.
- The standalone RunGlideChecks passed 74 assertions. Logs/Titan003-final.log records 12 pinch checks, 58 flight assertions and zero OpenXR or project validation issues. Travel across 30, 72, 90 and 120 Hz simulations ranged from 1.1707 to 1.1910 m. Saved scene verification covered 418 objects, one rig, one tracked stereo camera, one listener, two 26-joint maps, materials, audio imports, dependencies and missing references. No missing scripts or broken references were reported.
- Logs/Titan003-play.log records 32 passing Editor Play Mode assertions using synthetic input. Coverage includes closed mask and blink completion, preview height, settled wind gain, signed travel through all three lessons, upright rig, altitude hold on loss, tree collision, the orb, all three physical grabs and HUD toggles. Logs/Titan003-closed.png, Titan003-preview.png and Titan003-high.png are 1920×1080 mono Editor captures before opening, after opening and after a simulated climb above 3.92 m.
- New Windows x64 Development build at `Builds/TITAN-003/Win64/Titan.exe`. Logs/Titan003-build.log records success with zero errors and one XRI sample cache warning about absent Assets/Samples. Boot, the three new shaders and both WAVs appear in the report. AMD64 headers were checked on the executable, UnityPlayer, OpenXR loader, UnityOpenXR and UnityOpenXRHands. boot.config selects UnityOpenXR. The Player was inspected on disk only.
- Restored incidental Unity-generated settings changes after building. All 248 pre-build files in Assets, Packages and ProjectSettings and all 556 prior build files matched their recorded hashes after final verification. The six modified pre-existing project files in Assets are Boot.unity, BootChecks.cs, BootSmoke.cs, HandSource.cs, OpenXRHands.cs and FieldMonitor.cs.
- Logs/Titan003-settings.txt reports PC / PC_RPAsset, URP scale 1.00, MSAA 1x, dynamic resolution off, camera AA None, post off and SPI. No second project-side scale reduction identified. Actual XR buffers were unavailable in this run.

**IMPLEMENTED BUT UNTESTED on Quest 3**

Live display gating, stereo coverage, audio timing and loop continuity by ear, hand alignment, palm sign, comfort, in-headset readability, player tracking and 72–90 FPS require hardware. The Editor captures cannot establish headset sharpness.

**BLOCKED** · No live PCVR session was available for separate Editor and Player measurements. No compile or build blocker remains. Unity logged LicensingClient validation and unavailable token messages again. UPM registered the cached packages. No machine-level changes were made.

### Headset acceptance for TITAN-003

1. Connect Quest 3 with hand tracking to a PC OpenXR runtime exposing XR_EXT_hand_tracking. Put controllers aside. Clear the area, recenter at floor level and keep the app focused. Test Boot in Editor and then the Win64 Player separately.
2. Check both eyes for full darkness before two blinks over 3.45 seconds, no flash, free head movement and matched stereo. Listen for simultaneous music and wind, quieter wind by 8 s, continuous wind at 20 s and no score restart at 42 s. Check the guide after five quiet seconds.
3. Use F3 or hold a free left pinch for one second to inspect runtime, 26 joints per hand, left normal (+Y level, +X with right edge lowered), viewports, target size, scales, AA, application FPS and ms. Record Editor and Player values separately. Close the panel to permit flight.
4. Hold the open left palm level in view for 0.45 s. Tilt forward/back and left/right, then raise/lower while flat. Cover 10 cm each way. Check the single silver wave, neutral hover, locked heading while looking around, soft bounds and trunk clearance. Hide, pinch or invert the hand or lose focus. Check immediate stop and steady re-arm without unintended climb.
5. Test the right free pinch orb. F4 switches to the diagnostic garden. Repeat the TITAN-002 grab and loss checks below. Release before switching back. Development shortcuts are F5 replay, F6 skip blinks and F7 reset lesson. With no running display, F8 starts logged simulation, WASD tilts, E/Q raises or lowers and Space removes tracking. F3 labels simulation SIM.

## TITAN-002 · Boot prototype history

**VERIFIED**

- Project root `D:\Projet\190627f`. Unity 6000.7.1f1, URP 17.7.0 and all TITAN-001 package pins remain in use. See the table below. Boot is the first enabled build scene. SampleScene remains intact.
- Assets/_Project/Scenes/Boot.unity contains a floor-based rig, stereo tracked camera and Audio Listener, articulated sample hands, three physical targets, an optional world display and a temporary palm light. Art contains the hand assets and license, URP materials, shaders and two simple landscape meshes. Runtime contains Core, Gameplay, XR and Presentation. Editor/BootChecks.cs and Tests/Editor/BootSmoke.cs cover validation and simulated interaction.
- Logs/Titan002-play.log records a Unity Play Mode pass with 21 assertions using synthetic world-space hand frames. Coverage includes each XRI grab, actual Rigidbody lift, exclusive ownership, cancellation on tracking loss, ordinary left release, free orb activation, release and loss, preventing mid-pinch transfer, HUD hide and restore. Logs/Titan002-preview.png is a mono Editor view with the HUD hidden. Neither the preview nor the simulated test measures headset performance.
- The saved scene check covers 219 objects, one rig, camera and listener, HMD pose bindings, two complete 26-joint maps, mesh bones, targets, HUD, orb and missing references. Twelve deterministic input checks exercise timing, hysteresis, invalid data, reacquisition and pinch ownership.
- Windows x64 Development build succeeded at `Builds/TITAN-002/Win64/Titan.exe`. Logs/Titan002-build.log records zero errors and one warning. XRI analytics could not update the sample cache because Assets/Samples does not exist. The build report lists Boot, both hand models, Moonstone, Dawn and Halo. The executable, UnityPlayer, OpenXR loader, UnityOpenXR and UnityOpenXRHands have AMD64 PE headers. boot.config selects UnityOpenXR. No Player launch was performed.
- Logs/Titan002-final.log records exit 0 with no OpenXR or XR Project Validation issues after restoring incidental Unity build changes. All 161 pre-build files in Assets, Packages and ProjectSettings matched their recorded hashes after verification. The only modified pre-existing file in those folders is ProjectSettings/EditorBuildSettings.asset, which adds Boot first. All 211 previous TITAN-001 build files matched their initial hashes.

**BLOCKED** · No compile, scene validation or build blocker remains. Hardware acceptance needs a live Quest 3 PCVR session. Licensing and UPM installation diagnostics recur without preventing builds. See DECISIONS.md for evidence and the removed Meta dependency chain.

**IMPLEMENTED BUT UNTESTED on Quest 3**

Actual PCVR runtime startup, correct eye rendering, live hand orientation, thumb and finger alignment, real-world pinch thresholds, tracking recovery, physical reach and 72–90 FPS remain to be tested. The mock frames bypass the device adapter and real headset pose. The application reads XR_EXT_hand_tracking joints directly. A PCVR connection that exposes only controllers cannot supply these joints.

### Headset acceptance

1. Enable hand tracking on Quest 3 and connect to a PC OpenXR runtime that forwards XR_EXT_hand_tracking. Set controllers aside. Stand in a clear area, face forward and recenter with floor height calibrated. Launch the Win64 executable with its entire adjacent data directory intact. Keep its window focused.
2. Verify correct depth in both eyes and smooth head motion. Look slightly left for the runtime name, then show both hands open for a moment. Check left and right labels, valid poses and counts up to 26 per hand. Curl fingers individually. Confirm handedness, wrist positions, tracking visibility and finger articulation. If the panel reports offline or no hands, verify the PC connection and runtime's hand extension first.
3. Pinch thumb to index within 5.5 cm of a prop surface. Lift and release each prop with either hand. Test a simultaneous attempt with the opposite hand. Check that a grab produces no orb. Pinch in free space with the right hand and check the light follows the palm, disappears on release and never grabs mid-pinch.
4. While holding a prop or light, hide the hand. It should release. Bring it back pinched and check that nothing reactivates until opening and pinching again. Hold a free left pinch for one second, release, then repeat to restore the panel. F3 is the desktop shortcut. Record application FPS and milliseconds per frame on target hardware.

### Repeatable checks for the current Boot scene

With the Editor closed, run these from the project root. The second command needs a graphics session. The smoke test temporarily disables XR startup in memory for its isolated Play Mode session and exits automatically. It regenerates the TITAN-005 captures. Its source is excluded from Player builds. Use the root Build-TITAN-005.ps1 for the Android player.

```powershell
$editor = 'D:\Unity Data\6000.7.1f1\Editor\Unity.exe'
& $editor -batchmode -force-d3d11 -quit -projectPath $PWD.Path -buildTarget Win64 -executeMethod Titan.Editor.MeadowPlaytest.Finish -logFile "$PWD\Logs\TITAN-005\recheck.log" | Out-Null
& $editor -titanGameView -force-d3d11 -screen-width 1600 -screen-height 900 -titanSmoke -projectPath $PWD.Path -buildTarget Win64 -executeMethod Titan.Editor.BootSmoke.Run -logFile "$PWD\Logs\TITAN-005\replay.log" | Out-Null
```

## TITAN-001 · Foundation history

The verified project root is `D:\Projet\190627f`. Unity 6.7 Editor 6000.7.1f1 (d6f3d73be958) matches ProjectVersion.txt. The Windows PC quality level uses URP 17.7.0. See ARCHITECTURE.md for hardware, frame budgets, input and module boundaries. See DECISIONS.md for package removal and XR choices.

### VERIFIED

| Direct package | Resolved version |
| --- | --- |
| com.unity.xr.management | 6.0.0 |
| com.unity.xr.openxr | 1.19.0 |
| com.unity.xr.hands | 1.10.0 |
| com.unity.xr.interaction.toolkit | 3.7.0 |
| com.unity.inputsystem | 6.7.0 |
| com.unity.render-pipelines.universal | 17.7.0 |

- The Editor packaged manifest supplied compatible stable versions. Packages/manifest.json and Packages/packages-lock.json contain no Meta SDK dependencies. Removing the old sample dependency cleared eight pre-existing CS0619 errors. Unity compiled the Editor assemblies successfully.
- Standalone Windows 64-bit Player, PC_RPAsset, Input System, OpenXR-only startup, Single Pass Instanced, Hand Tracking Subsystem with auto-start and Hand Interaction Profile passed the Editor checks.
- The first validation reported a background input warning. Enabling Run In Background cleared it. The repeated configuration produced the same XR settings hashes. Logs/Titan001-configure2.log records zero OpenXR issues and zero XR Project Validation issues.
- Assets/_Project holds the new structure and Editor utility. Unity generated Assets/XR and registered its settings in ProjectSettings/EditorBuildSettings.asset. ProjectSettings/ProjectSettings.asset enables background execution.
- Unity rejected the first Player output path under Library. The retry succeeded with the existing SampleScene at `Builds/TITAN-001/Win64/Titan.exe`. See Logs/Titan001-player.log. PE headers identify the Player, openxr_loader.dll, UnityOpenXR.dll and UnityOpenXRHands.dll as AMD64. The built boot.config selects UnityOpenXR for pre-initialization.
- After the build, unrelated generated settings were set aside or restored against the initial file hashes. All 38 existing files under Assets match the baseline. Builds and logs are local verification artifacts. Unity may regenerate temporary settings on later builds.
- Final independent Editor run after cleanup passed with exit code 0 and zero issues in both validation queries. See Logs/Titan001-final.log. The only change within ProjectSettings/ProjectSettings.asset is runInBackground.

### IMPLEMENTED BUT UNTESTED

The original foundation did not contain a rig, rendered hands or gameplay. TITAN-002 adds these prototype features in Boot. Device acceptance remains outstanding.

### BLOCKED and diagnostics

No outstanding project compilation, XR validation or build blocker. Device acceptance needs a live headset test. The PC Player was built without launching it. The Editor reported a licensing client validation and access token issue before resolving entitlements. Logs/upm.log also reports missing built-in package fingerprint files, which disables change detection for affected packages. Package resolution, compilation and the Player build completed. The Editor installation and global settings were left alone.

### Verification procedure

With the Editor closed, use the matching Unity executable from PowerShell in this root. For a configuration repair, replace Verify with Configure. Both commands check the target and pipeline. Verify reads the settings without invoking Configure.

```powershell
& 'D:\Unity Data\6000.7.1f1\Editor\Unity.exe' -batchmode -nographics -quit -projectPath 'D:\Projet\190627f' -buildTarget Win64 -executeMethod Titan.Editor.PcvrFoundation.Verify -logFile 'D:\Projet\190627f\Logs\Titan001-verify.log' | Out-Null
```

With the Editor open, use Tools > TITAN > Verify PCVR. For the later device check, connect Quest 3 over a PCVR path providing both hand extensions. Confirm stereo pose response, a running XRHandSubsystem and tracked joints on both hands without controllers. Check tracking reacquisition and focus changes. Measure frame timing on the target PC using representative content.
