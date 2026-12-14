# SMF Offscreen Capture Guard — 最小版 1.6

目标：RimWorld 1.6.4871，精确 Simply More FPS 0.3.13 二进制，SimplyMoreFPS.Rendering.HybridSession ModuleVersionId 为 b5a8419b-43bc-496c-aafd-434185e80478。

## 唯一保留的主功能
保护 SMF 离屏帧捕获入口。Harmony prefix 作用 SimplyMoreFPS.Rendering.HybridSession.Session.BeginCapturedFrame：当 UnityEngine.RenderTexture.active != null 时立即返回 false 并设 __result=false；为空则原 SMF 不变。
语义复用用户提供 Allen.SmfGrowthWindowGuard(1).dll 的 BeforeCapturedFrame。防止有非空渲染目标时进入 SMF detached capture；不独立修补 SMF 渲染模式。

## 全部移除
- ChoiceLetter_GrowthMoment.OpenLetter 及延迟成长信件/窗口；
- Root_Play.Update 重试/重派发；
- AfterSelectionInput / BeforeSelectionPublish；
- HybridSession.SetRenderingAllowed / BeforeRenderingPolicy；
- Dialog_GrowthMomentChoices、窗口栈检测、渲染切换；
- 待处理成长/游戏/帧状态及成长专属警告/日志。

## 安装
产物 About/About.xml 和 1.6/Assemblies/Allen.SmfCaptureGuard.dll。启用前移除旧 Allen.SmfGrowthWindowGuard.dll 及其包，不同时加载。本 Mod 不修复成长窗口，仅保留独立离屏捕获保护；SMF 模块指纹变化时不激活，避免盲修不同版本。

## 验证
1. 使用目标 Simply More FPS 启动 RimWorld 1.6。
2. 启动日志恰有一条 [SMF Capture Guard] Offscreen RenderTexture ownership guard installed.。
3. 不应有 [SMF growth guard] 日志（除非旧 DLL 仍安装）。
4. 重现此前离屏渲染问题，检查 framebuffer/capture 故障。

实现源码 Source/SmfCaptureGuard.cs。GitHub Actions 构建，不需本地编译器。

---

# SMF Offscreen Capture Guard — Minimal 1.6

Target game: RimWorld 1.6.4871. Target: **the exact Simply More FPS 0.3.13 binary** whose `SimplyMoreFPS.Rendering.HybridSession` ModuleVersionId is `b5a8419b-43bc-496c-aafd-434185e80478`.

## Purpose (唯一保留的主功能)

Protect the SMF offscreen frame capture entry point. Harmony prefix on `SimplyMoreFPS.Rendering.HybridSession.Session.BeginCapturedFrame`: when `UnityEngine.RenderTexture.active != null`, return `false` immediately and set `__result=false`. When the active target is null, let SMF execute unchanged.

This is copied semantically from **BeforeCapturedFrame** in the supplied `Allen.SmfGrowthWindowGuard(1).dll`. The guard avoids entering an SMF detached capture while a non-null render target is active. It does not independently patch SMF rendering mode.

## Removed (全部不再存在)

- `ChoiceLetter_GrowthMoment.OpenLetter` and any deferred growth letter/window opening
- `Root_Play.Update` retry/redispatch
- `AfterSelectionInput` / `BeforeSelectionPublish`
- `HybridSession.SetRenderingAllowed` / `BeforeRenderingPolicy`
- `Dialog_GrowthMomentChoices`, window-stack detection, rendering toggles
- Pending growth/game/frame state and growth-specific warnings/logging

## Installation / 安装

Build output has `About/About.xml` and `1.6/Assemblies/Allen.SmfCaptureGuard.dll`.
**Remove the old `Allen.SmfGrowthWindowGuard.dll`** and its old package before enabling this one. Never load both.

This new mod **does not fix growth-window issues**. It deliberately preserves only the standalone offscreen capture protection. It becomes inactive if the SMF module fingerprint changes, so no blind patching of a different build.

## Verification / 验证

1. Start RimWorld 1.6 with target Simply More FPS build.
2. Check startup logs for exactly one `[SMF Capture Guard] Offscreen RenderTexture ownership guard installed.`.
3. No `[SMF growth guard]` log lines should appear (unless the old DLL is still installed).
4. Exercise the previously problematic offscreen rendering case and check for framebuffer/capture failures.

**Implementation source:** `Source/SmfCaptureGuard.cs`. Built with GitHub Actions; no local compiler required.
