# DBH Fertilizer Wear – 1.7 (0.1.0)
独立 Harmony 补丁。适用于以 Medieval Overhaul 为核心的中世纪环境；MO 本身不需要被修改，也不必作为硬依赖。

## 行为
- 启用后禁用 DBH 的按时间衰减；每次可收获植物的 PlantCollected 事件，独立掷骰，默认 50% 概率完全耗尽当前格子的肥料。可调 0–100%；关闭开关恢复 DBH 时间衰减。
- 保留 DBH 肥料区域、施肥工作、物品、肥力计算、灌溉、自动再施肥与存档网格。不添加自定义耐久或每 tick 地图扫描。
- MO 自身翻耕、磨损概率、重耕设置仍独立。补丁采用与 MO 相同的概率耗尽模式，但预先记录 HarvestableNow 和地图位置，避免收获后作物重置/销毁改变判定。与 MO 的随机事件独立。
- **肥力增益仍是 DBH 原生乘法**（例如 120% 设置使 80% 基础地形变为 96%，不是 100%），并保留 DBH 最低肥力与灌溉逻辑。不修改普通/肥沃土壤的 Def，不实现另一个 +20 个百分点规则。

## 审计
- MO 1.7 源码: https://github.com/ViralReaction/MedievalOverhaul/blob/master/1.7/Source/MedievalOverhaul/Medieval%20Overhaul/Harmony%20Patches/Plant_PlantCollected.cs — Rand.Chance(soilWearChance), 默认 0.5。
- DBH 1.7 (BadHygiene.dll, public repository): https://github.com/Dubwise56/Dubs-Bad-Hygiene/tree/master/1.7/Assemblies — CLR 元数据和 IL 审计确认 MapComponent_Hygiene.AddFertilizer(IntVec3) 将 GridLayer 设置为 100；UseFertilizer(IntVec3,int) 为时间衰减；GridLayer.ValueAtFloat(IntVec3) 和 SetAt(IntVec3,float,bool,bool,MapMeshFlagDef) 为网格 API。归零时沿用 DBH 原始路径的 true,true,Terrain 标志。肥力只检查网格值是否大于零，非线性随时间衰减。
- 若 DBH 接口变化或反射失败，补丁停用并恢复 DBH 自身衰减；日志前缀 [DBH Fertilizer Wear]。不分发 DBH 或游戏 DLL。

## 构建与安装
.NET 10 SDK。参考 MO 1.7 工程使用 Krafs.Rimworld.Ref 1.7.5028 和 Lib.Harmony 3.0.0-rc.10；可用 -p:RimRefVersion=... 指定其他可用参考版本。构建产物 ZIP 由 Actions 打包，解压到 RimWorld/Mods 后在 Harmony、DBH、MO 之后启用。不要复制 NuGet 中的 Harmony DLL 到 Mod。

## 验收（游戏内，尚未执行）
1. 备份存档；设置 DBH 寿命为 1 天，开启本补丁，将磨损概率设 0%，等待超过 1 天，检查施肥保持。
2. 设 100%，收获成熟作物，确认仅该格肥料耗尽，未收获/未成熟的格子保持；验证再施肥。
3. 设 50%，收获多个已施肥格子，确认概率式耗尽；另测 MO 翻耕格与 DBH 肥料重叠。
4. 保存读档，确认肥料网格状态保留；关闭本补丁开关，确认恢复原生时间衰减。
5. 检查日志和 TPS；没有实机测试之前不将本项目标记为稳定版。

Status: source/IL audited; target game runtime and compatibility testing pending.
