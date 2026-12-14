# PUAH 1.5 Queue Hotfix V5.2.1

V5.2.1 测试版独立归档，不替代 V5.1 归档。

## 架构
单个 RimWorld Mod 文件夹含两 DLL：
- `PUAHQueueHotfix.dll`：已验证 V5.1 队列修复/预约保护，逐字节保留。
- `PUAHPerformanceV52.dll`：独立 V5.2.1 性能层，仅修补 `PickUpAndHaul.WorkGiver_HaulToInventory.FindClosestThing`。

V5.2 的 JobOnThing transpiler 已移除。原 PUAH Sort、GetClosestAndRemove、RemoveAt、CanReach、验证器、StoreUtility、预约、容量计算及 Job/队列构建仍为权威。

## 已验证 DLL 哈希
- V5.1 安全 DLL SHA-256：f78825f2b06291341667b917339b2a91c183738aa5e66e93cf049a48cf57e6dc
- V5.2.1 性能 DLL SHA-256：3c6eba792e12c93da63aa7af2db45630a9ebd34e2dfb9e5ec9972b71539c56f7

## 安装
从 RimWorld/Mods 移除/移走旧 V5.1/V5.2，仅安装 V5.2.1 文件夹，加载在 Pick Up And Haul 后。因 package ID 相同，不同时启用 V5.1 和 V5.2.1。测试需禁用性能层时，仅移除 PUAHPerformanceV52.dll，剩余 DLL 恢复已验证 V5.1 安全行为。

---

# PUAH 1.5 Queue Hotfix V5.2.1

Independent archive of the V5.2.1 test release. This directory does **not** replace the V5.1 archive.

## Architecture

V5.2.1 is one RimWorld mod folder containing two DLLs:

- `PUAHQueueHotfix.dll` — the verified V5.1 queue repair / reservation guard, preserved byte-for-byte.
- `PUAHPerformanceV52.dll` — standalone V5.2.1 performance layer that patches only `PickUpAndHaul.WorkGiver_HaulToInventory.FindClosestThing`.

The V5.2 `JobOnThing` transpiler was removed. Original PUAH `Sort`, `GetClosestAndRemove`, `RemoveAt`, `CanReach`, validators, `StoreUtility`, reservations, capacity calculations and Job/queue construction remain authoritative.

## Verified DLL hashes

- V5.1 safety DLL SHA-256: `f78825f2b06291341667b917339b2a91c183738aa5e66e93cf049a48cf57e6dc`
- V5.2.1 performance DLL SHA-256: `3c6eba792e12c93da63aa7af2db45630a9ebd34e2dfb9e5ec9972b71539c56f7`

## Install

Remove/move older V5.1/V5.2 folders from `RimWorld/Mods`, install only the V5.2.1 folder, and load it after Pick Up And Haul. Do not enable V5.1 and V5.2.1 together because they use the same package ID.

If the performance layer needs to be disabled during testing, remove only `PUAHPerformanceV52.dll`; the remaining DLL returns the mod to the verified V5.1 safety behavior.
