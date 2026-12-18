---
name: rimworld-art-studio
description: Learn RimWorld vanilla and mod texture style from real image references, then manually edit actual sprite files at pixel level. Do not generate replacement images for production assets.
---

# RVTS Art Studio

**Mandatory: read RVTS/AGENTS.md and RVTS/DEVELOPMENT.md before any RimWorld texture work.**

## Core rule

Learn from actual RimWorld vanilla and approved mod textures, then directly edit the actual source image file. Use Python/Pillow, ImageMagick, Krita, GIMP, or equivalent image-editing tools for deliberate pixel-level modifications. Do not use image_gen, DALL·E, or other generative image models to create or modify production textures unless the user explicitly requests a concept draft or authorizes a specific experiment. Such output is not a production texture and must never silently replace the source.

Do not substitute procedural blanket fills, random textures, whole-image tinting, or a newly generated image for manual source-image editing. If the source file or image-editing capability is unavailable, report the exact blocker and request access. Never silently fall back to generation.

## Workflow

1. Read RVTS/AGENTS.md, RVTS/DEVELOPMENT.md, and RVTS/knowledge/feedback.json.
2. Retrieve and visually inspect the actual source image and same-category references. Separate style, structure, material, template, direction, mask, and layer roles.
3. Record source hash, dimensions, color mode, alpha, anchor, and direction. Preserve the original; work on a copy unless explicitly told to overwrite.
4. Study pixel scale, palette, outline width, value grouping, projection, material grain and occlusion. Write a region-by-region edit plan.
5. Use image-editing tools to modify only intended pixels/regions. Preserve silhouette, composition, perspective, canvas and alpha unless the user requests a structural change.
6. For material replacement, derive a limited palette and texture frequency from real in-game references. Use deliberate local pixel work; do not apply a blanket color filter or random noise.
7. Treat each direction separately. Never rotate/mirror one direction into another unless original game assets/Defs prove reuse is correct.
8. Save a new PNG, compare source/result side by side, inspect original/128/64 previews, verify alpha and dimensions, and record hashes.
9. Classify output as draft, rejected, tentative, visually_approved, or game_verified. Only explicit user approval makes it a positive reference; rejected work becomes a scoped negative example.

## Output contract

Deliver the edited image file and a concise change log. State what was preserved, which regions changed, and what remains unverified. Never claim manual editing unless the source was actually opened and a new image file was produced and inspected.