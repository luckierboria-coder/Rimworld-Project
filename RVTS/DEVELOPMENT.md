# Development status — 2026-12-14
## Direction reset
The previous RVTS procedural drawing and whole-image prompt experiments are superseded. Use the upstream MIT-licensed code and Skill; upstream images have separate rights. Existing feedback and source metadata remain valuable. Training here initially means reference curation and feedback/knowledge updates, not GPT weight training.

| Phase | Goal | Status |
|---|---|---|
| A0 | Install repo-local upstream Skill and project wrapper, pin runtime | complete: repository skills and pinned runtime, CI smoke passed |
| A1 | Run npm installation and MCP smoke, verify actual reference attachment end-to-end | MCP install + search passed; actual image conditioning pending |
| A2 | Migrate vanilla 3418 / MO 4121 previously indexed files and accessible mod sources as private candidates; curate first reviewed groups and Def evidence | seven seed source hashes and PNG decode verified; private library registration and full migration pending |
| A3 | Controlled material, structure, and projection experiments | pending |
| A4 | MFSF tower regression, user visual approval, in-game rendering check | pending |
| A5 | Cross-category validation, reusable approved library, learning loop | pending |
| A6 | Optional separate trained model if reference conditioning remains inadequate | not authorized; evaluate cost, model, rights first |

Record commit/run evidence for each phase. Do not infer that a successful install or numerical inspection proves style. No universal camera angle. User requests multi-mod references; preserve provenance and do not conflate different style families. No further procedural art engine development without explicit change of direction.

## Verified evidence
- Installation commit 129d771938d35a0a9afbb5884dbec10a47d954d0; upstream Skill Git blob matches original.
- CI workflow commit 99da7e19eee26e689eba8b1776569084c3412446; run 49198580909 concluded success. Actual seven tool names and vanilla building search verified, no image-generation test.
- Seven source members verified against the supplied ZIP archives; all decoded RGBA and have transparent and opaque pixels. Vanilla archive uses ZIP Zstandard compression (method 93); Python 3.14+ or the older-runtime fallback is required. No raw asset has been uploaded to public Git.
