# MFSF — Medieval Fog of War & Stealth Framework

**0.1.0-alpha.1 — experimental installation candidate, not a stable release.**

Authoritative specifications and approved development history: repository-root [开发路径.md](../开发路径.md). Package identity remains `allen.medievalstealthframework`, assembly `MedievalStealth.dll`. The old prototype README's progress statements are superseded by the approved roadmap, not by a claim of runtime verification.

Implemented source: incremental symmetric faction perception, accumulated detection, tactical fog and optional Pawn presentation filters; configurable stealth, environmental concealment, hearing and attack exposure; opt-in combat target filtering, NPC group sneak, lost-contact search and existing NPC attack lease; discovery-gated raid letters; pure-coordinate patrol with work/drafted modes; staffed lookout and nutrition-powered watchcrow tower, alarms, optional automatic shifts; bilingual settings, preparation for safe removal, optional performance capture.

Most experimental features are disabled by default. Core perception and work patrol are enabled by default. Enable features incrementally following [ALPHA-TEST.md](ALPHA-TEST.md). The 3x3 lookout now has a Total Fog-inspired, stuff-aware procedural renderer with explicit North/East/South/West geometry; Total Fog's original Build.png is used unchanged as the construction/UI icon and blueprint ghost. The in-world mesh is not a stretched copy of that top-down icon. The 1x1 watchcrow tower still uses a rejected temporary placeholder pending its own art pass. Four-way rendering, material variants, visual alignment and the 3x3 footprint still require in-game verification. Dismantle any old 1x1 lookout before upgrading a test save. MO is optional; the actual MO load order and RimWorld 1.7.9790 have not been tested. No complete information concealment, save-safe removal or performance target is claimed.

## Build and package

GitHub Actions: **MFSF Alpha 1 package** runs standalone regression tests, compiles against public RimRef 1.7.5028 and Harmony reference 3.0.0-rc.2, validates XML and creates a ZIP plus SHA-256 checksum. Install only the inner ZIP's mod folder, not the repository or reference DLLs. The artifact is for private testing; no stable release tag is created. Exact local references may be supplied to `dotnet build Source/MedievalStealth.csproj -c Release -p:RimWorldReferenceDir=ABSOLUTE_PATH`.

Read [ALPHA-TEST.md](ALPHA-TEST.md), [SAFE-REMOVAL.md](SAFE-REMOVAL.md), [performance protocol](docs/M7-performance-test.md) and [information boundary audit](docs/M7-information-boundary.md). Build manifests identify the source commit and compile references, not a verified game runtime.
