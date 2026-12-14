# PUAH 1.5 Queue Hotfix V5.1

本项目开发的 RimWorld 1.5 Pick Up And Haul 队列热修源码归档。

## 归档版本
- Mod：PUAH 1.5 Queue Hotfix V5.1
- Package ID：local.PUAH15.QueueHotfix
- 源码恢复自最终可构建包：PUAH_1.5_QueueHotfix_Buildable_v5_1.zip
- 运行 DLL 归档：1.5/Assemblies/PUAHQueueHotfix.dll
- 归档 DLL SHA-256：f78825f2b06291341667b917339b2a91c183738aa5e66e93cf049a48cf57e6dc

## 目的
修复 RimWorld 1.5 Pick Up And Haul 生成的畸形 HaulToInventory 目标/数量队列。移除无效配对项、截去未匹配尾部、保留合法工作，增加最终预约阶段崩溃保护。V5.1 成功修复故意不打印，以避免热路径日志/堆栈卡顿。

## 源码
完整逻辑在 Source/Hotfix.cs。

## 构建
保留原本地构建脚本，对 RimWorld 1.5 managed 程序集编译，需 BuildRefs/0Harmony.dll。旧可构建包 Harmony 参考 DLL 未重复归档；重建前从安装的 Harmony Mod 复制 0Harmony.dll 至 BuildRefs/。已编译 V5.1 DLL 在 1.5/Assemblies/。

---

# PUAH 1.5 Queue Hotfix V5.1

Source archive for the RimWorld 1.5 Pick Up And Haul queue hotfix developed in this project.

## Archived version

- Mod: PUAH 1.5 Queue Hotfix V5.1
- Package ID: `local.PUAH15.QueueHotfix`
- Source recovered from the final buildable package: `PUAH_1.5_QueueHotfix_Buildable_v5_1.zip`
- Runtime DLL archived at `1.5/Assemblies/PUAHQueueHotfix.dll`
- Archived DLL SHA-256: `f78825f2b06291341667b917339b2a91c183738aa5e66e93cf049a48cf57e6dc`

## Purpose

Repairs malformed `HaulToInventory` target/count queues produced by Pick Up And Haul on RimWorld 1.5. It removes invalid paired entries, trims unmatched queue tails, preserves valid work, and adds a final reservation-stage crash guard. Successful repairs are intentionally silent in V5.1 to avoid hot-path log/stack-trace stutter.

## Source

The complete hotfix logic is in `Source/Hotfix.cs`.

## Building

The original local build scripts are preserved. They compile against RimWorld 1.5 managed assemblies and expect `BuildRefs/0Harmony.dll`. The Harmony reference DLL from the old buildable package is intentionally not duplicated in this source archive; copy `0Harmony.dll` from your installed Harmony mod into `BuildRefs/` before rebuilding.

The already-built V5.1 DLL is included under `1.5/Assemblies/`.
