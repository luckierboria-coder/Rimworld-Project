# RimWorld Vanilla Texture Studio (RVTS)
Shared agent art project for RimWorld 1.7 and other compatible versions. Based on [RimWorldArtMcp](https://github.com/chezhou9413/RimWorldArtMcp) at commit `c02efbcde3a6cefd88504a25918750a5065ddbe8`. The original upstream Skill is installed at repository scope in `../.agents/skills/rimworld-texture-art`; use the RVTS wrapper `$rimworld-art-studio` to include project-specific training and acceptance rules.

## Runtime setup (Node.js 22+, Git)
From repository root:
```sh
node RVTS/scripts/bootstrap.mjs
```
This checks out the pinned upstream into ignored `RVTS/.runtime/upstream`, runs npm ci, and prints a TOML MCP configuration using the actual absolute server and local library paths. Add that section to the client's configuration (merge, never overwrite unrelated settings), then reload MCP. Repo-local skill discovery requires a compatible agent; otherwise read the skill directly. The command does not install into an active ChatGPT session and does not require paid image APIs. The client must support supplying actual reference images to its image tool. GitHub is the persistent knowledge/project host, not an image-generation backend.

```sh
node RVTS/scripts/smoke.mjs
```
Checks the seven upstream tool names and actually requests a vanilla building search; does not generate images or validate art.

## Authorized private reference storage
The owner has designated the separate private Private-Project repository for assets. It contains an upstream-compatible catalog under RVTS/library, source manifest and archival migration tools. Agents with authorized Git access can synchronize only the art library into the ignored local runtime, not the unrelated private project files:
```sh
node RVTS/scripts/sync_private.mjs OWNER/Private-Project
node RVTS/scripts/bootstrap.mjs
```
Replace OWNER with the authorized repository owner. The script uses existing Git authentication and never embeds tokens. Bootstrap prefers the synchronized catalog when available. Alternatively set RIMWORLD_ART_LIBRARY_DIR to a separately authorized private checkout's RVTS/library. Set RVTS_REQUIRE_PRIVATE=1 when private assets are required, so a missing catalog fails rather than silently using an empty library. Do not add private binary assets to public commits, workflows, artifacts, or logs. The private repository's RVTS/README.md documents corpus migration and source status.

## Data and learning
Original game and third-party art are NOT included in this public repo. Existing user archives Assets(1).zip, Defs.zip, MO resource.zip and historical mod archives are source inputs. Keep them local or in authorized private storage; do not mirror the upstream reference images either. Use the upstream MCP add_reference_group / update_reference_group for reviewed groups. See data/SOURCES.md and knowledge/feedback.json. The historical corpus was indexed in prior experiments. The private catalog now holds three real source examples with Def evidence; full archive migration is outstanding. Use the MO custom family with explicit source tags and visually check candidates. Share the authorized private catalog + images with agents by setting RIMWORLD_ART_LIBRARY_DIR in their MCP configuration. Set RIMWORLD_ART_OUTPUT_DIR separately.

First regression case: MFSF 3x3 watchtower, see evaluations/watchtower.json. A new candidate must be visually reviewed before promotion. Never label technical smoke tests as art success.