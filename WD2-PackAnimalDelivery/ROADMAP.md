# Roadmap / 路线图

## 中文

| 阶段 | 内容 | 状态 |
|---|---|---|
| M0：源码接入 | 复用 WD2 地面交付入口与 VEF 驮畜配送 LordJob；保留货物实例 | 已完成（CI 编译通过） |
| M1：CI 构建 | 使用仓库共用 RimWorld 1.7 / Harmony 3 NuGet 编译参考，生成安装包 Artifact | 已完成 |
| M2：游戏内验收 | 验证驮畜进图、携货、通过普通原版门、集结点卸货、离图及存读档 | 待实机测试 |
| M3：兼容性回归 | 在用户实际 1.7.4984/4985 环境验证，并检查 MO、CE、DBH、Giddy-up! | 未开始 |

### M1 验收标准

- GitHub Actions 在 Windows runner 上以 .NET 10 编译成功。
- 只输出补丁自己的 DLL，不复制游戏或其他 Mod 程序集。
- 上传可直接放入 Mods 的 ZIP Artifact。

### M2 验收标准

- WD2 货物只出现一次，实际由驮畜携带。
- 默认在原版 `CaravanPackingSpot` 卸货，随后驮畜离图。
- 驮畜能通过玩家所属的普通原版门；普通殖民动物不获得额外权限。
- 不影响 WD2 世界地图移动、拦截、空投和前哨站间运输。

## English

| Stage | Scope | Status |
|---|---|---|
| M0: Source integration | Reuse WD2 ground-delivery entry point and VEF pack-animal delivery LordJob; preserve cargo instances | Implemented; CI build passed |
| M1: CI build | Compile against the repository's shared RimWorld 1.7 / Harmony 3 NuGet references and produce an installable artifact | Completed |
| M2: In-game acceptance | Verify map entry, cargo carrying, ordinary vanilla door traversal, packing-spot unloading, map exit and save/load | Pending in-game test |
| M3: Compatibility regression | Validate on the user's actual 1.7.4984/4985 environment and check MO, CE, DBH and Giddy-up! | Not started |

### M1 acceptance criteria

- GitHub Actions compiles successfully on a Windows runner with .NET 10.
- Only the patch's own DLL is emitted; no game or other mod assemblies are copied.
- An installable ZIP artifact for the Mods directory is uploaded.

### M2 acceptance criteria

- WD2 cargo appears only once and is physically carried by the pack animal.
- The animal unloads at the vanilla `CaravanPackingSpot` by default, then exits the map.
- The carrier can pass player-owned ordinary vanilla doors; ordinary colony animals receive no new permission.
- WD2 world-map movement, interception, drop pods and outpost-to-outpost shipments remain unchanged.
