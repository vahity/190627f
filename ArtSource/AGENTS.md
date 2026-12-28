# TITAN art source

## Scope

Read the four project documents and ART_STATUS.md before starting. Confirm the canonical root D:\Projet\190627f and check for redirected directories. The TITAN-ART-001 session owns only ArtSource. Keep art notes, working files, scratch renders and logs here. Unity work is concurrent. Leave Assets, Packages, ProjectSettings, builds, root documentation and machine settings to their owners. Use the existing Blender installation and bundled Python modules. Keep reference provenance with any future supplied material in References.

## Visual language

Ethereal Fantasy architecture should read in silhouette from across a room. Combine monumental forms, carved botanical transitions and a small set of recurring celestial motifs. Use a warm chalk ground, muted mineral streaks and worn metal catching light along thin edges. Keep oxidation around damaged gilding and concentrate living growth on shelves that collect water. Vary damage at structural, carving and pore scales. Reserve strong contrast for breaks and intentional focal points. Inspect a whole object and two raking detail views under warm and cool light.

## Files and handoff

- Group masters under Blender/{Characters,Colossus,Architecture,Environment,Props}. Reserve Exports for exchange geometry, Materials for baked PBR maps, Renders for approved PNGs and Temp for drafts.
- Use SM_<category>_<PascalCaseName>_<variant> for static meshes, blend files and FBX exports. ARC identifies architecture. Use M_ARC_<surface> and T_<surface>_<channel>. Append a two-digit view number and view name to previews.
- Work in metres, with the pivot at ground centre. Separate structural work, ornaments, damage, vegetation and studio objects. Preserve editable parts and procedural seeds. Keep hand edits in a versioned copy before regenerating. Rebuild replaces files of the current ID and shared surface names.
- Export a duplicate of the asset collection only. Keep the studio out. Use FBX with Y up, -Z forward, unit conversion, triangles and no animation. Retain the source collection in Blender. Inspect UV density and winding, check for zero-area triangles, reopen the packed file and reimport the FBX. Confirm materials, bounds and triangle count.
- Use UV0 for material sampling. Document any wrap, overlap or need for secondary UVs. Supply sRGB base colour, tangent-space +Y normals and linear metallic with smoothness in alpha. Preserve the alpha channel. Verify Unity material assignment and headset performance separately when authorised.
- Record each task, evidence and limitations in ART_STATUS.md. Treat a detailed master as a source for optimisation. Establish LODs, material consolidation and performance from actual scene use and profiling.

## Pipeline

Run Scripts/run.ps1 from PowerShell. Verify is the default and only refreshes verification logs and scratch state. Draft uses existing maps. Rebuild regenerates maps, the master, export and previews, then verifies them. See ART_STATUS.md for the tested invocation. Keep cache and temporary paths process-local. Do not install extensions or save user preferences.

