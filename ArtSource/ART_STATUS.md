# TITAN-ART-001 · Sunfall Pillar A

## TITAN-007 · Mehr B

Blender 5.2.1 opened A and saved a separate editable Blender/Colossus/SM_COL_Mehr_B.blend. Scripts/Mehr007.py authors new face and jaw contours, lids, eyes, ears, facial hair, mouth and a beveled body with the existing attachment tree. The four local photographs and the paired guardian design informed the sculpt. This is a procedural interpretation. Keep the references private. Logs/Mehr007.log records 102,484 head and 44,118 jaw triangles. Exports/MehrB contains the binary transfer, FBX and lighter 30,744/13,234 triangle facial meshes. Reduced relief uses vertex pigmentation and object-space shading in place of a normal-map bake. The preliminary normals pass stalled, so the final export preserves authored winding. Blender's external thumbnail write failed. The master and exports succeeded. No FBX reimport or new Blender render. Scripts/MehrScore007.py produced two circular 32 s instrumental layers, an impact cue and ten temporary nonverbal sounds.

The Editor inspection showed a duplicate quad corner on the chin. The generator and the detailed Unity Jaw.asset indices were corrected after capture. B source and transfer artifacts, including the reduced jaw, remain as originally exported per the resume constraint. The preserved exports predate the correction.

## TITAN-006B · Mehr

Blender 5.2.1, Scripts/Mehr006B.py, Blender/Colossus/SM_COL_Mehr_A.blend and Exports/Colossus. See Logs/Mehr006B.log. 17 articulated pieces and 38,668 triangles. Four local TitanBoss reference views informed facial profiles and mass. No photographs are embedded. The Unity transfer file stores parent-relative pivots, normals, triangles and mineral colors. Shading uses object coordinates. FBX is an exchange copy. The script also synthesizes Stone, Rumble and Roar. No separate render or FBX reimport in the Editor-only budget. A thumbnail cache write failed outside the project. Master and exports were saved.

2026-12-26 · Original Ethereal Fantasy architectural master. Work confined to D:\Projet\190627f\ArtSource. The directory was absent at preflight. Read-only project checks found Unity 6000.7.1f1 (d6f3d73be958), matching package lock pins and Standalone PC_RPAsset with URP 17.7.0. No Unity launch or import was performed.

## Delivery

- [Editable master](Blender/Architecture/SM_ARC_SunfallPillar_A.blend) with 29 mesh objects in four asset collections, a separate studio, three cameras and packed maps.
- [FBX](Exports/SM_ARC_SunfallPillar_A.fbx) with one static mesh, four material slots, ground-centred origin and approximately 1.741 × 1.740 m footprint at 5.180 m height. Carry [Materials](Materials/) with the FBX.
- Cycles PNGs at 1920 × 1080 with up to 64 samples, adaptive sampling and denoising. [Full silhouette](Renders/SM_ARC_SunfallPillar_A_01_Hero.png) · [Fractured crown](Renders/SM_ARC_SunfallPillar_A_02_Crown.png) · [Plinth and ornament](Renders/SM_ARC_SunfallPillar_A_03_Socle.png).

## Process and history

1. Located D:\app\Blender\blender.exe through the installed launcher shortcut. [Background probe](Logs/probe.log) confirmed Blender 5.2.1 LTS, Python 3.13.13, NumPy 2.3.4 and the RTX 3050 Laptop GPU with OptiX.
2. Built the limestone around twenty tapering flutes with worn mouldings, guilloche bands, a double-sided solar seal, carved leaf and spiral courses, stained gold and small colonies of moss. An inclined cut with a missing wedge defines the crown. No external asset or service was used.
3. Inspected drafts and corrected the visible horizon, clipped detail framing, repeated crack placement, fillet exposure, support under the relief, UV distortion on the broken wall and inverted moss cap UVs. Rebuilt and inspected all three final PNGs. Early background attempts reported blocked extension cache and thumbnail writes. The final run directs cache state to Temp and disables file previews in the build process. An intermediate shutdown reported one tiny unfreed block. These diagnostics did not recur in the final build and verification logs.
4. [Scripts/run.ps1](Scripts/run.ps1) ran Rebuild successfully. [Final render log](Logs/final.log) · [source geometry](Logs/source.json) · [verification results](Logs/verified.json) · [round trip](Logs/verify.log).

## VERIFIED

The saved master reopened with 12 packed PNGs matching the files byte for byte. All three PNG previews decoded at target size. A separate empty scene imported the triangulated FBX, preserving 156,198 triangles, overall bounds and the four expected material slots. UV0 was finite with no zero-area faces, collapsed UV triangles or negative UV winding in either asset. Recalculated tangents were finite. UV0 spans approximately -2.492 to 10.020. Repeated surfaces intentionally share texture space. The drum wall has a dedicated cylindrical layout. This is a material UV set with overlap.

## Reproduction

From D:\Projet\190627f in PowerShell, use the following commands. Rebuild regenerates the named outputs. Preserve manual variants first.

```powershell
.\ArtSource\Scripts\run.ps1 -Mode Verify
.\ArtSource\Scripts\run.ps1 -Mode Draft
.\ArtSource\Scripts\run.ps1 -Mode Rebuild
```

[Surface baking](Scripts/surfaces.py) rasterises seeded mineral noise, faults, tarnish, growth and height gradients into texture maps. [Pipeline](Scripts/pipeline.py) handles parametric UV strips, materials, duplicate-only consolidation, export and metrics. [Pillar](Scripts/pillar.py) owns forms and ornament. [Studio](Scripts/studio.py) defines lighting and views. [Build](Scripts/build.py) assembles the source in a fresh Blender process. [Verification](Scripts/verify.py) checks delivered files. Draft regenerates geometry using existing maps and writes only low-resolution previews in Temp plus logs and scratch state.

## IMPLEMENTED BUT UNTESTED · Unity handoff

The four M_ARC_ slots map to T_<surface>_* files. Drum is 2048², Ivory 1024², Electrum and Lichen 512² each. For URP Lit assign BaseColor as sRGB, Normal as a tangent-space +Y normal map, and MetallicSmoothness as linear data with metallic in red and smoothness in alpha. Use Repeat wrapping. These are baked procedural material maps. Relief remains in geometry. Explicit map assignment may be needed because FBX cannot carry the Blender node graph intact.

The detailed master has overlapping component shells, fine gold wires and small faceted moss clumps. Extreme close views can expose local texture seams on the split and repeated relief. No unique lightmap UV, collision mesh, lower LODs or in-engine material assets are supplied. Evaluate these for the intended placement. Unity import, scene lighting, stereo readability, draw cost and Quest PCVR frame time remain untested.

## BLOCKED

No outstanding Blender delivery blocker. Unity integration is outside this art-only task.


## TITAN-ART-ENV-01 · Revision 2 · 2026-12-26

### Checkpoint 1 · Preflight
Verified D:\Projet\190627f, no redirected art paths, Blender 5.2.1 LTS, Unity 6000.7.1f1 and URP 17.7.0. PC and Android point to distinct PC and Mobile RP assets. No Editor launched. Logs/ENV01-before.csv records hashes for the protected art files including the existing 156,198-triangle Sunfall master and FBX. New derivatives belong in Exports/ENV01 and Materials/ENV01 only. Next bake the original relief and author the crossing. Native Quest readability, memory, stereo and frame time require later device testing.

### Checkpoint 2 · Surface bake
Scripts/ENV01/maps.py opened the original packed master and traced 2048 × 1792 radial samples against all 156,198 triangles. Relief normals and local horizon occlusion are rasterised in Materials/ENV01/T_SunfallQ_{BaseColor,Normal,MetalAO}.png. Shared T_Shafaq and T_Kashi sets in the same folder encode the coursed limestone, eight-point mosaic, metal, roof glaze and sun motif. Logs/ENV01-maps.log finished successfully. Next build LODs, secondary UVs and collision proxies. Hardware validation remains pending.

### Checkpoint 3 · Geometry and Quest interchange
Built Blender/Environment/SM_ARC_Shafaq_A.blend and Exports/ENV01 with 12 module LODs, 4 separate UCX proxies and a single skyline. First reimport caught a bevel at the deck seam and overlapping pillar cap UVs. Replaced the shared deck bevel with flush edges and triangulated the caps radially. The repeat in Logs/ENV01-verify.log passed all 17 FBXs including the lightmap overlap check. Pending visual comparisons, refinement and hardware checks.

### Checkpoint 4 · Visual refinement and Unity handoff
Corrected mosaic sampling across the sun discs, restored slot assignments on the FBX preview objects and adjusted fog, cove and type placement after inspecting draft images. The saved source contains independent PC masters with 17,116 triangles for Span, 44,380 for Pavilion and 7,004 for Terminal. Shafaq | Assembly links the PC parts. Unhide individual source collections for the isolated meshes. Quest collections and collision layers are hidden in the assembled view.

**Unity handoff for TITAN-005** · Use [ENV01 exports](Exports/ENV01/) with [ENV01 texture maps](Materials/ENV01/). Geometry is in metres. Module X is the bridge axis. Pivots sit at deck centre, deck elevation 0, with piers extending down to −8.25 m. Sunfall has its pivot at the foot. Keep the same transform across a module’s three levels. These are native Quest candidates. Use the existing Sunfall blend only for detail authoring.

| FBX filename in Exports/ENV01 | LOD0 | LOD1 | LOD2 | Slots |
| --- | ---: | ---: | ---: | --- |
| SM_ARC_Span_A_LOD{0,1,2}.fbx | 4,868 | 964 | 348 | Shafaq, Kashi |
| SM_ARC_Pavilion_A_LOD{0,1,2}.fbx | 15,580 | 3,988 | 1,172 | Shafaq, Kashi |
| SM_ARC_Terminal_A_LOD{0,1,2}.fbx | 2,412 | 548 | 316 | Shafaq, Kashi |
| SM_ARC_Sunfall_A_LOD{0,1,2}.fbx | 10,560 | 3,120 | 736 | SunfallQ |

Place Pavilion at X 0, Span at −36, −28, −20, −12, 12, 20 and 28, Terminal at 36. The terminal socket is X −4 locally and the break faces +X. Use 8 m pitch and 16 m for the pavilion, allowing the projecting cornices to overlap. The stitched deck centre is clear. Preserve the 0 m floor. The whole crossing excluding the separate pillar costs 52,068 / 11,284 / 3,924 triangles for uniform levels. [SM_ARC_Skyline_A.fbx](Exports/ENV01/SM_ARC_Skyline_A.fbx) replaces the entire crossing for the distant front-side vista at 1,732 triangles, two slots and the pavilion pivot. It omits rear galleries and minor details. Keep it out of close views. Swap it as a group rather than drawing both versions. The varied projection and isolated cap heights can cause visible LOD transitions. Tune distance thresholds in headset.

The four separate UCX_ARC_{Span,Pavilion,Terminal,Sunfall}_A.fbx files contain 108 / 168 / 84 / 92 triangles respectively. Assign to static collision objects at the corresponding module pivots and disable their renderers. They approximate the floor and principal obstacles. They do not model every lip, arch shoulder or broken edge. Verify user clearance and safe end bounds before allowing travel there.

**URP Lit** · All surfaces opaque. Match M_ARC_<key> to Materials/ENV01/T_<key>_{BaseColor,Normal,MetalAO}.png. Use Shafaq and Kashi at 1024², SunfallQ at 2048². BaseColor sRGB, normal as tangent-space +Y normal map, MetalAO linear with preserved alpha. Bind MetalAO to both metallic and occlusion inputs, R metallic, G occlusion, B unused, A smoothness. Use metallic alpha for smoothness. Use Repeat sampling, mipmaps, unit tiling and zero offset. Remap explicitly because the FBX material slots do not reproduce the Blender node graph. UV0 uses shared repeat and trim space. Preserve the second Lightmap UV set as Unity UV2, with no automatic regeneration. Check actual padding after selecting atlas resolution. All visible meshes have two UV sets. Proxies need none.

### Checkpoint 5 · Reimport and matched cameras
[Verification report](Logs/ENV01-verified.json) and [Handoff.json](Exports/ENV01/Handoff.json) come from Scripts/ENV01/verify.py. The manifest contains the assembly X coordinates read from the saved master, all relative paths under ArtSource, material slots and triangle totals. Source and imported counts match. The check covered the 17 mesh files, dimensions, zero origins, unit normal lengths, selected façade directions, pass-through rays under the vaults, centre lane joins, collision floor heights and UV tangents. Blender selected zero overlapping faces on all 13 secondary UV sets. No zero-area triangles, flipped or collapsed UV triangles were reported. The four collision-only meshes have no materials or UVs. The nine packaged images matched the external PNG files, including the alpha channel format on the three MetalAO maps. All protected art hashes matched.

At deck-relative eye height 1.60 m the sun is fully framed by the central opening. At 2.20 m the top clearance narrows and slightly more deck is visible. The reveal works without a jump in these two monoscopic Blender views. To reproduce the alignment use Blender XYZ (−6, −49, 1.6) aimed at (0, 0, 2.7), horizontal 36 mm sensor and 22.5 mm lens. The second view translates vertically by 0.6 m with identical rotation and lens. Sun direction from the viewer is proportional to (6, 49, 2.95). For runtime placement keep the eye and sun sightline through the opening. Use actual tracked headset projection. Sky, cypresses, ridges and volumetric mist are presentation elements in render.py, excluded from the bridge FBX files. Unity still needs separate mood, collision and on-device verification.

### Reproduction
Use PowerShell from D:\Projet\190627f. Blender is D:\app\Blender\blender.exe (5.2.1 LTS). [ENV01 runner](Scripts/ENV01/run.ps1) uses factory startup and process-local temporary paths. Preserve local variants before regenerating. The original Sunfall generator is not called.

```powershell
.\ArtSource\Scripts\ENV01\run.ps1 -Mode verify
.\ArtSource\Scripts\ENV01\run.ps1 -Mode draft -Views 12345
.\ArtSource\Scripts\ENV01\run.ps1 -Mode all
```

The verify command checks the saved blend and imports FBXs into fresh scenes. It refreshes Logs/ENV01-verified.json and Exports/ENV01/Handoff.json. Draft places smaller views in Temp. All regenerates the maps, source, runtime meshes, verification reports and nine numbered renders. To run individual stages, maps writes Temp/ENV01-depth.npy which build consumes. The geometry library is [kit.py](Scripts/ENV01/kit.py), the architectural profiles are in [crossing.py](Scripts/ENV01/crossing.py), and the pillar retopology and FBX writer are in [build.py](Scripts/ENV01/build.py). [maps.py](Scripts/ENV01/maps.py) bakes relief height, normals and local occlusion. [render.py](Scripts/ENV01/render.py) reimports FBXs for views 1–8 and uses the detailed Blender assembly for view 9.

### Final checkpoint · TITAN-ART-ENV-01
**VERIFIED** · All nine final 1920 × 1080 PNGs decoded and were visually reviewed. [Rest](Renders/ENV01/ENV01_01_Rest.png) and [apex](Renders/ENV01/ENV01_02_Apex.png) share the sightline. [Sunfall tiers](Renders/ENV01/ENV01_03_Sunfall.png), [module comparison](Renders/ENV01/ENV01_04_Comparison.png), [skyline](Renders/ENV01/ENV01_05_Skyline.png), [pavilion](Renders/ENV01/ENV01_06_Pavilion.png), [terminal](Renders/ENV01/ENV01_07_Terminal.png), [relief](Renders/ENV01/ENV01_08_Relief.png) and [PC master](Renders/ENV01/ENV01_09_Master.png) complete the inspection. The comparison sheet scales each asset family for readability and keeps the same scale within each column. The terminal inspection lowers mist to show the fracture. Final protected-file comparison matched all 27 original files. No Unity work performed.

**IMPLEMENTED BUT UNTESTED** · The sun seal and cracks survive the bake. Grazing angles show flatter ornament and reduced crown detail at lower levels. The distant arch contours are visibly angular up close. The mist masks the end and pier feet in the vista. Keep cloud cover below the central opening. Native Quest 3 LOD transitions, stereo readability, URP texture appearance, lightmap bleed, collision fit and GPU cost need testing after integration.

**BLOCKED** · No remaining art delivery blocker. Next step for the Unity owner is to use the handoff above when that integration task is authorised.
