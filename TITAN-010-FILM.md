# Dawnfall · Editor take

Use the pinned Windows Editor. Open Tools → TITAN → Film → Preview Take or play Assets/_Project/Film/Dawnfall.unity directly. The film controls the player, camera and listener. Leave other open scenes saved when switching from the menu. Stop and Restore ends an active take. Never start a full render as a validation step.

On DAWNFALL | Film, DawnTake.continuousPOV locks to the participant. AtaFilmPilot exposes seed, target and timeout. FilmLook.combatSample starts the five-second excerpt at first damaging contact instead of during the breach. FilmLook.msaaFallback selects 4× MSAA if TAA leaves trails. Review moving grass, limbs, clouds, shadows under feet and thin detail at a cut. FilmLook.linearEXR selects half RGBA ZIP, disables the tone curve and retains the other grade effects. Review a short export for range before grading. No camera shake or motion blur.

Render 5s Sample requests 150 frames at 1920×1080. Render Full Take uses 3840×2160. The scoped camera target avoids changing the desktop or Game View size. The fixed cadence is 30 fps with 60 Hz physics. The lossless PNG path uses Recorder 5.1.8 with a stereo WAV. The linear EXR path uses the same WAV recorder. Outputs stay under Captures/TITAN-010 in a new directory each time. Allow 96 GB for the full PNG guard or 246 GB for EXR. TakeOutput stops if free space falls below 4 GB. Keep partial takes after cancellation.

## Review copy

FFmpeg was not on PATH during implementation. With a local FFmpeg installation, run this from a finished PNG take folder in PowerShell. The command keeps original frames and refuses to replace an existing review copy.

```powershell
ffmpeg -n -framerate 30 -start_number 0 -i 'ATA_%04d.png' -i ATA_mix.wav -map 0:v:0 -map 1:a:0 -c:v libx264 -preset slow -crf 16 -pix_fmt yuv420p -c:a aac -b:a 320k -movflags +faststart Dawnfall-review.mp4
```

Check the first and last numbered frame, the WAV duration against frame count divided by 30, the rumble, Arrival handoff and last impact. Verify orientation, both sound channels and the six-second dust hold. A preview is not an exported sequence or a sync approval.

## Separate future HDRP experiment

1. Make a separate authorized sibling copy with its own Library, dependency lock and captures. Keep the original URP project unchanged.
2. In that copy only, set DX12 and a compatible HDRP version. Port sky, grass, terrain, limestone, facade, fire and explosion passes. Review transparency and motion vectors.
3. Keep foliage shadows rasterized. Test selective RTGI and hybrid reflections, local probes and volumetric fog. Bake only permanent geometry. Exclude all breakable structures and moving actors.
4. Test Recorder accumulation only on selected path-traced shots after checking motion, memory and temporal stability. Compare exposure, performance and sync against the URP reference.
