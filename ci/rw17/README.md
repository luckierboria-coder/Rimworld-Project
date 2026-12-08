# Agent build environment — RimWorld 1.7

Use .NET 10 and import RimWorld17.props in SDK-style projects. This pins public compile-only references (RimRef 1.7.5028 and Harmony 3.0.0-rc.2). Override either version explicitly when targeting a different game build. Do not ship reference DLLs or Harmony with the mod.

For exact local references, supply -p:RimWorldReferenceDir=ABSOLUTE_PATH to a directory containing Assembly-CSharp.dll, Waylith.dll, UnityStubs.dll and 0Harmony.dll. Original game binaries must not be added to this public repository.

Workflow: .github/workflows/build-rw17-dotnet.yml. The API probe runs on relevant commits. For agent-driven builds, commit the desired repository-relative .csproj path to ci/rw17/build-request.txt (one path per request). A push to that file triggers the build without a manual dispatch. To rebuild after source changes, commit an updated request (a comment containing a revision identifier may be changed to retrigger). A manual project input can override the request. A project-specific workflow is also supported. Inspect push runs by commit SHA; obtain job logs on failure; retrieve uploaded artifacts on success. Only package the mod's own DLL and intended assets. Keep 1.5/1.6 builds separate.

A successful build is not runtime verification. The public reference version is not asserted to match the user's uploaded binaries exactly. Use exact references when investigating version-specific engine internals.
