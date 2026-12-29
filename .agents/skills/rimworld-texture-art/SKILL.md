---
name: rimworld-texture-art
description: Learn RimWorld texture style from actual vanilla/mod image references and manually edit existing PNG/DDS sprite files at pixel level. No generative replacement images for production assets.
---

# RimWorld Texture Art — Reference Learning and Manual Editing

This skill covers actual RimWorld sprites: buildings, weapons, items, apparel, bodies, hair, heads, plants, UI and directional sprites. It does not cover shaders or 3D models.

## Non-negotiable rule

Learn the style from real, visually inspected RimWorld vanilla and approved mod texture files, then edit the actual source image directly. Use Python/Pillow, ImageMagick, Krita, GIMP, or equivalent tools. **Do not use image-generation models to create or modify production texture files unless the user explicitly asks for a concept image or separately authorizes a specific generative experiment.** A concept image is not a production texture and must never silently replace the source.

If the source file cannot be accessed or the environment lacks image-editing tools, report the precise blocker and request access. Do not fall back to text-only prompting or image generation.

## Reference study

- Search the reference library by category and style family. Default to vanilla; use MO as a separately tagged style profile when requested.
- Open and inspect the actual image, not just a filename, metadata, prompt, or contact sheet.
- Classify each reference as style, structure, material, template, mask, layer, or direction.
- Compare like with like: similar silhouette, footprint, drawSize, camera projection, and facing.
- Record palette, outline thickness, pixel scale, shadow/highlight grouping, material grain direction/frequency, edge treatment, and occlusion/layer behavior.
- Record provenance and licensing/usage boundaries. Do not publish game/mod source images or private references.

## Source-safe manual workflow

1. Identify the actual target Def and rendering behavior when available: graphicClass, drawSize, drawOffset, shader, masks, alpha, draw phases, and direction mapping. Keep map footprint separate from texture resolution.
2. Read the original image and record SHA-256, dimensions, mode, alpha bounds, and anchor. Preserve the only original; create a working copy.
3. Create a region map and edit plan. Mark protected regions and intended changes. For multi-direction sets, label every source by actual facing; do not infer directions from arbitrary ordering.
4. Create a limited palette from inspected references. Work with deliberate pixel clusters and material-specific light/value groups. Match native sprite texture frequency; avoid high-frequency noise, smooth gradients, and photorealistic grain.
5. Edit locally with pixel drawing, masks, cloning/repair, palette remapping, and layer compositing. Do not use blanket hue shifts, flat rectangular paint-over, random procedural grain, or automatic filters as substitutes for art direction.
6. For structural changes, reconstruct only the affected region using original construction logic and real same-style references. Preserve untouched geometry and alpha.
7. Inspect every direction independently. A rotated or mirrored image is not a valid alternate view unless source assets and Defs explicitly use that mapping.
8. Save a new file, preserving canvas, alpha, dimensions, and anchor unless the user explicitly requests a change.
9. Compare original and result side by side at native size and 128/64 previews. Verify pixel differences are confined to intended regions, alpha is valid, and no accidental shifts/crops occurred.

## Quality gate

- The result reads as a RimWorld game sprite at native size, not concept art.
- Silhouette, perspective, construction, outline and shading remain consistent with chosen references.
- Material texture density and palette fit the source resolution.
- Directional variants are geometrically coherent but individually correct.
- Protected pixels/regions remain unchanged.
- Technical checks and agent visual review are complete; user approval is required for visually_approved.

## Learning loop

Store user feedback as evidence and derive scoped rules. Rejected samples are negative examples, never positive references. Partial approval applies only to the explicitly approved property. Keep private images and source archives in authorized private storage; public Git stores only generalized rules and non-sensitive metadata.