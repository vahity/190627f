# TITAN architecture

## TITAN-010 · Dawnfall

FilmInstall works on an AssetDatabase copy of Boot. Its URP asset, renderer, grade, probes, material variants, actor, terrain maps and camera live under Assets/_Project/Film. FilmSession guards entry before Play Mode, remembers the previous setup in SessionState and restores on exit. The mono film camera is independent of the disabled player camera used as the aim reference. No display resolution switch is needed. The capture RenderTexture owns the output size.

AtaFilmPilot drives IAtaTake. DawnTake uses HoverPilot for flick and leap, FlightMotor for swept movement, ThrowGesture for punch and release and EmberFlight for the actual projectile. StoneKing exposes its committed aim and strike timing. The encounter retains the original Duel, collision, phase transitions, reactions, sounds and damage. DawnCamera reads events from that one simulation. FilmMeadow samples the live ScarField for plant removal. FilmLook owns the transient quality override, reflection updates, grade and lighting.

TakeOutput uses Recorder for PNG and stereo WAV. The linear half-float EXR option uses a synchronous read of the camera target because Recorder 5.1.8 restricts its linear EXR setting to HDRP. Each take uses a unique path under Captures/TITAN-010. See TITAN-010-FILM.md for controls and delivery.

## TITAN-009 · Royal road

KiaInstall and KiaCut project FBX vertices into frontage metres and split panels in the Editor with interpolated UV0. The intact surfaces and cached pieces share materials. KiaBreach owns the swept approach, reveal clock, lighting and restart intent. KiaModule removes the original surface, integrates piece motion and reactivates settled solid fragments. ScarField uses the same Bed as locomotion.

StoneKing owns attack commitments, collapse priority and contact timing. MehrMotion samples the existing direction tracks plus a separate hit layer. Duel owns HP and queues crossings. ThrowGesture passes power through FlightMotor to an individual EmberFlight slot and its EmberHit. AtaHud reads Duel and follows the viewer without writing to the camera. BattleField coordinates reset through LessonRun.

## TITAN-008 · Motion and presentation

WarInstall maps measured pelvis, spine, shoulder, head, limb and foot tracks into Art/War clips. MehrMotion samples a separate Generic Animator by encounter phase. StoneKing controls root travel, foot locking and committed contacts. Three sampled impact envelopes feed additive regional recoil. Health depletion leads to a temporary fall and rise. CombatSound covers player and world banks. MehrDialogue owns the single head voice and DSP music handoff. CombatEffects pools four URP adaptations with optional rings and flash.

To replace Mehr, retain the existing named transforms as a hidden hit rig. Disable their mesh renderers and LODGroups, keeping colliders and sockets active. Parent the new visual under the existing rig at the same scale. In MehrMotion populate Replacement Bindings from the hit rig to corresponding model bones, parent first, and set offsets in the bind pose. Bind visible armor to the detachable plates, check hands, feet and voice height. Keep the driver separate and root motion off.

## TITAN-007 · Mehr B

MehrUpgrade uses the existing Boot encounter and its named rig. The scene and reusable MehrB visual prefab share B mesh assets. Original head and jaw meshes remain available as fallback references. StoneKing controls sector selection, stride plans, committed strikes and delayed stagger. MehrReactions adds bounded impact impulses after the base pose. MehrDialogue owns a head-following voice channel, two DSP-scheduled score layers and an entrance transient. FirstLight keeps its own ambient playheads. The dialogue banks start empty and default to 20–30 seconds between line requests.

FlightMath clamps the player to ±80 m per horizontal axis. ScarField stores a shared 441 × 441 height grid, with 121 independently refreshed terrain meshes and colliders across 176 m including the edge. Grass batches follow the observer. Each added PracticeTarget owns its own damage state. Fracture templates share mesh data until the first impact. The original modular bridge alone controls its skyline LOD. LessonRun resets both terrain and targets.

## TITAN-006B · Shafaq encounter

EmberFlight sweeps against Default practice targets, layer 8 masonry and armor, and layer 9 soil. BattleField routes EmberHit by material. MasonryBake prepares recessed cells from LOD0. BreakBay removes a tunnel along the shot axis, suppresses intact renderers and recooks the bay collider. The first breach replaces the distant shared silhouette with modular LODs. ScarField updates the bounded garden surface, floor collider, grass and FlightMath sampling. ImpactPool owns 48 reusable physics pieces, dust and six voices. StoneKing controls emergence, planted steps, strike cues, recovery and stagger. LessonRun resets the encounter. The Editor-only witness camera exists only in BattlePreview.

## TITAN-006A · Editor dawn

Isfahan edits the existing meadow prefab in place. DawnGeometry writes reusable meshes under Art/Dawn. PracticeTarget labels colliders independently of scenic mesh instances. FlightMath.Ground is shared by the escarpment, projectiles and landing. HoverSettings owns glide, dominant-axis flick, summit, yaw, snap turn and reduced motion. FlightMotor pivots the upright Origin around the tracked head. Right-hand casting keeps its previous path.

## TITAN-005 · Playable meadow history

The saved Boot scene owns one XR Origin, tracked camera, listener and FlightMotor. The live meadow uses Prefabs/FirstLightMeadow.prefab. FirstLightSetup.Install delegates to MeadowPlaytest.Install. Migration and probe baking are explicit Editor operations. Normal startup uses serialized references. The garden, test grabs and PalmLight stay out of normal play.

OpenXRHands consumes XR Hands Dynamic updates. HandDecoder collects each side into a reusable buffer. A valid palm is sufficient for ongoing movement. Curl uses intermediate bend and normalized tip distance, with at least two valid non-thumb fingers, a strict majority at 0.50 and open votes below 0.34. Fist wins over pinch. Independent continuity counters invalidate stale actions. Editor smoke replay feeds joint poses before decoding. It does not exercise the OpenXR provider.

FlightMotor consumes current-frame samples no older than 80 ms. HoverPilot stores the first three open samples as rest and keeps a fixed yaw. The Boot HoverSettings profile uses 5° dead zone, 22° full tilt, 0.12 s response, 3.8 m/s forward and 3 m/s side/back. Low Comfort scales speed to 58%, dodge to 70%, jump height to 60% and range to 65%. Stroke compares local samples over 220 ms. A 7 cm flick triggers 0.9 m in 220 ms with 480 ms cooldown. Two closing samples trigger a 0.65 m jump lasting 720 ms. A recent 8 cm reach or steering intent selects up to ±1.2 m travel. Capsule sweeps protect walls and ceilings. Loss clears planar motion and preserves safe descent.

ThrowGesture latches heading on charge. A 9 cm forward stroke in 280 ms and opening within 360 ms of peak extension release one 14 m/s projectile. EmberFlight sweeps the path, assists toward the practice stone within 12° and emits an EmberHit. EmberView owns reusable trails, charge, impact, sparks, scorch and sound. MotionFeedback responds to locomotion events. FirstLight owns the music and responsive wind. FlightGuide follows the four-stage FlightLesson with 11 s timeouts and free practice. FieldMonitor provides a launch label, wrist prompt, action pulse, live readings and throttled logs.

Editor/EnvImport and MeadowPlaytest map Art/ENV01 to three URP Lit sets, four reusable prefabs, ten collision proxies and an independent practice stone. Sunfall has three LODs. Shafaq has one group covering nine modules per detail level and one mutually exclusive skyline. Courtyard and Arcade supply baked local specular cubemaps. The meadow uses warm direct lighting, cool trilight, packed AO, contact shading and layered fog. No full diffuse lightmap bake was performed.

## TITAN-004 · Native Quest 3 history

Boot keeps one tracked camera, listener, XR Origin and both hand meshes. The Android branch in Assets/XR selects the same OpenXR loader with its own manager and feature settings. Android quality uses Mobile_RPAsset and Mobile_Renderer (Forward). The Windows profile and PC_RPAsset are independent. Editor/QuestBuild.cs owns the Android player recipe, native profile creation when installed, validation, APK build and aapt inspection. XR Hands and Meta Quest Support own manifest contributions.

- HandFrame retains world interaction poses alongside local palm centre, outward normal, frame, epoch, tracking and curl validity. OpenXRHands uses four finger segments and normalized fingertip distances. A closing hand needs at least three finger votes and aggregate curl to jump. Accepted pinch or UI takes priority. Freshness uses the current Dynamic frame and an 80 ms bound. Viewport visibility guides hint placement only.
- Runtime/Gameplay/HoverPilot.cs consumes tracking-space input. The open-hand anchor stores horizontal position, pitch/roll bias and a yaw basis. Neutral height is unrestricted. Movement uses angular hysteresis, acceleration, braking and a 16 m play area. A side roll plus same-side reach inside the time window starts a swept dash. A debounced fist latches recent stable reach on the forward axis for one jump. The lowComfort option reduces excursion. The old TitanGlide steering class is inactive. TitanWake still supplies the blink envelope.
- Runtime/XR/FlightMotor.cs applies only rig translation, smooths the shared analytic meadow surface, rejects steep or discontinuous steps and sweeps a capsule down to ground clearance around the tracked head. Solid obstacles use Default. Re-evaluate the ground sampler before replacing terrain. Tracking loss cancels gesture state and brakes over 0.6 s. Focus loss stops movement immediately. An interrupted jump descends on resume. The renderer and tutorial consume applied motion.
- FlightLesson counts forward/backward travel, both resolved side dodges and an uninterrupted landing. FlightGuide hosts editable prompts. FieldMonitor supports hand-only tutorial controls. Development Android displays four seconds of status after opening and sends periodic tagged diagnostics to logcat. The timed panel inhibits movement. F8 remains a clearly marked simulation option without an active HMD.
- FirstLight owns one wind source and two scheduled voices referencing the same music clip. WakeCue publishes the new DSP start in seconds. Opening replay preserves the music timeline. ScoreLoop defines the windows. The wind low-pass, pitch and level follow FlightMotor.Speed after collision resolution. MotionFeedback pools four cue sources and 21 line renderers for peripheral streaks, ground ripple, dust and rise. Replace its four temporary noise clips and MotionTrail material via Inspector.

## TITAN-001 baseline

Windows x86_64 Player hosts the application. Quest 3 serves as the PCVR headset. The PC OpenXR runtime must expose hand tracking for the selected connection. Unity XR Plug-in Management starts the OpenXR loader on launch. XR Hands starts its subsystem automatically. Boot reads joints directly for pinch recognition. The enabled Hand Interaction Profile is optional for this joint-based path.

Standalone uses the PC quality level and `Assets/Settings/PC_RPAsset.asset`. OpenXR uses Single Pass Instanced. Keep shaders compatible with stereo instancing. ProjectSettings/EditorBuildSettings.asset registers the XR management and OpenXR settings in Assets/XR. Unity owns the loader and feature sub-assets there. The template scene and input actions remain in their original locations.

## Project-owned boundaries

Under `Assets/_Project`, the following boundaries apply.

| Folder | Responsibility |
| --- | --- |
| Runtime/Core | Shared data and small interfaces independent of device and art |
| Runtime/XR | Translate tracking state and hand data into application input |
| Runtime/Gameplay | State and rules consuming input contracts |
| Runtime/Presentation | Render state and play feedback through replaceable references |
| Art, Audio, Prefabs | Swappable content in the Ethereal Fantasy direction |
| Scenes, Settings | Scene composition and project-owned configuration |
| Editor | Explicit configuration and verification commands |
| Tests/Editor | CLI-only Play Mode sequence with simulated frames |

Gameplay should consume input through Core contracts. Device adapters and presentation can change independently. Keep visual object names, mesh hierarchy and animation clips out of gameplay rules.

## TITAN-002 · Boot

- One floor-relative XR Origin owns Camera Offset. Its children are the tracked main camera with one Audio Listener, the official left and right hand tracking prefabs and two pinch interactors. Input System TrackedPoseDriver reads XRHMD center-eye position, rotation and tracking state in Update and before render. Each skinned hand uses XRHandTrackingEvents, XRHandSkeletonDriver and XRHandMeshController with 26 joint mappings. The prefab mesh material is replaceable.
- OpenXRHands samples dynamic XRHandSubsystem updates and maps tracking-space poses through Camera Offset. The SDK-independent HandSource exposes world-space HandFrame values. Valid joint count covers all 26 poses. Interaction additionally requires a tracked wrist, palm, index tip and thumb tip. Missing data, timeouts, pause and focus loss reset the gate. The hand renderers use the package's separate before-render path.
- PinchGate owns thresholds and timing. PinchIntent chooses Grab or Free once. PinchInteractor adapts this decision to the XRI manager. The closest of three serialized colliders within 5.5 cm of the fingertip midpoint wins. Each XRGrabInteractable has a Rigidbody, independent collider and visual child. XRI moves the held body kinematically, preserves the grab offset and restores gravity on release. No launch impulse is applied.
- PalmLight positions the pooled core and additive halo 13 cm vertically above the right palm only during a free pinch. FieldMonitor keeps the toggle listener outside the world canvas. A left free pinch held for one second or F3 toggles it. The panel refreshes four times per second using unscaled frame deltas for application FPS and mean frame time. These are application measurements, not compositor timing. String formatting is confined to visible HUD refreshes.
- The Dawn sky and Halo shaders include Unity stereo macros. Fog, warm light, faceted ridges, trees, a two-metre-high arch spring line and three approximately one-metre stands are prototype scenery. Scene visuals and materials can be replaced without editing hand logic.

## TITAN-003 · First Light history

Boot remains the entry point. The First Light object references the existing rig, camera, hand interactors and diagnostics. Prefabs/FirstLightMeadow.prefab is the initial environment. F4 switches to the retained garden and three physical targets at the current origin when both hands are free. The HUD and garden each inhibit flight. Right free pinch remains independent.

- Runtime/XR/OpenXRHands extends HandFrame with a timestamp, frame number, reset epoch, local palm centre, finger extension and outward normal. The normal comes from the cross product of wrist-to-middle and little-to-index metacarpal vectors in tracking space. Reject degenerate geometry. Dynamic input drives locomotion independently of visual joints.
- Runtime/XR/FlightMotor checks both eye frusta, session focus, input availability and same-frame freshness within 80 ms. Runtime/Gameplay/FlightMath.cs holds the pilot, terrain function and signed-travel lesson. FlightPilot locks horizontal heading on arm and transforms the normal and velocity through the same basis. The supplied TitanGlide runs once per Update with serialized GlideSettings. Stops discard velocity and calibration. Steady level re-arm takes 0.45 seconds.
- Horizontal motion eases to a 16 m radius. Artificial altitude stays within 0–4 m above the authored terrain. The rig stays upright and the HMD controls the camera. A head-aligned capsule tests Default-layer scenery before translation. Keep solid scenery colliders on that layer. The visual terrain samples the same ground function. A lesson credits 10 cm each way along each axis using applied displacement and terrain-relative lift.
- Runtime/Presentation/FirstLight schedules the two stereo sources together and drives the single near-camera TitanEyelids mask. FlightGuide owns the fading world-space cue, editable English labels and animated tray. MeadowWave responds to completion. Art/FirstLight contains the sky, noise, materials and baked mesh patches. MeadowFactory is Editor-only. Grass uses root weights and world-space wind with decreasing density in outer rings.
- FieldMonitor measures XR render passes and eye viewports during camera rendering when available. It logs the first valid pair and refreshes the panel on demand. The desktop preview overrides the tracking-space offset only during development simulation. It restores the offset on leaving simulation and never writes an HMD pose.

## Budgets and machines

- Target PC uses RTX 4060, Intel Core i7-13700K and 32 GB RAM.
- Development PC uses RTX 3050, AMD Ryzen 7 6800H and 16 GB RAM.
- Target 72–90 FPS, approximately 13.89 ms per frame at 72 Hz and 11.11 ms at 90 Hz. Measure CPU, GPU, missed frames and allocations on the target PC with Quest 3. Treat both hardware profiles as supplied specifications.
- Reuse buffers and cache subsystem references. Limit transparent layers, realtime shadows and post-processing based on measured GPU cost. Prefer zero steady-state managed allocations for tracking and interaction.
