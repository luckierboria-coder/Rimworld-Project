# Agent 构建环境 — RimWorld 1.7

使用 .NET 10，在 SDK-style 工程导入 RimWorld17.props。固定公开仅编译参考（RimRef 1.7.5028 与 Harmony 3.0.0-rc.2）。其他游戏构建须显式覆盖相应版本。Mod 不附带参考 DLL 或 Harmony。

精确本地参考使用 -p:RimWorldReferenceDir=ABSOLUTE_PATH，指向含 Assembly-CSharp.dll、Waylith.dll、UnityStubs.dll、0Harmony.dll 的目录。原版游戏二进制不得加入公开仓库。

工作流：.github/workflows/build-rw17-dotnet.yml。API 探针在相关提交运行。Agent 构建时将所需仓库相对 .csproj 路径提交至 ci/rw17/build-request.txt（每次一条路径），推送触发构建无需手工 dispatch。源码变化后重新构建，提交更新请求（可修改含修订标识的注释触发）。手动项目输入可覆盖请求，也支持项目专用工作流。按 commit SHA 检查 push run；失败取得 job logs，成功获取上传产物。仅打包 Mod 自身 DLL 与预期资产；1.5/1.6 构建分离。

成功构建不是运行时验证。公开参考版本未声称与用户上传二进制完全匹配。分析特定版本引擎内部时使用精确参考。

---

# Agent build environment — RimWorld 1.7

Use .NET 10 and import RimWorld17.props in SDK-style projects. This pins public compile-only references (RimRef 1.7.5028 and Harmony 3.0.0-rc.2). Override either version explicitly when targeting a different game build. Do not ship reference DLLs or Harmony with the mod.

For exact local references, supply -p:RimWorldReferenceDir=ABSOLUTE_PATH to a directory containing Assembly-CSharp.dll, Waylith.dll, UnityStubs.dll and 0Harmony.dll. Original game binaries must not be added to this public repository.

Workflow: .github/workflows/build-rw17-dotnet.yml. The API probe runs on relevant commits. For agent-driven builds, commit the desired repository-relative .csproj path to ci/rw17/build-request.txt (one path per request). A push to that file triggers the build without a manual dispatch. To rebuild after source changes, commit an updated request (a comment containing a revision identifier may be changed to retrigger). A manual project input can override the request. A project-specific workflow is also supported. Inspect push runs by commit SHA; obtain job logs on failure; retrieve uploaded artifacts on success. Only package the mod's own DLL and intended assets. Keep 1.5/1.6 builds separate.

A successful build is not runtime verification. The public reference version is not asserted to match the user's uploaded binaries exactly. Use exact references when investigating version-specific engine internals.
