# 进度 / Progress — 2026-12-28

## 中文
- 0.1.0 为用户实际游戏验证基线；本分支 0.1.1 在原 packageId 中集成 Large Pawns 兼容，不再依赖独立补丁。
- 通过统一 REA 7.1.0 在隔离工作区静态确认 Large Pawns 0.26.1 的有效占地及近战可达性接口；未执行或上传第三方 DLL。之前基于 def.size 的独立补丁没有按动态占地判断。
- 按目标格向占地矩形投影，湿格对应正向与角向不可攻击；多格目标存在合法干燥接触即可。沿用既有游泳地形分类，并明确加入深海；单格规则、深海不可通行 XML、SDBridge 不变。
- 近战查询、开始、执行以及 Large Pawns 近战可达辅助方法均加限制；只拒绝，不把原本无效的攻击变为有效。未验证第三方前缀是否额外阻止有效干燥侧攻击。
- 状态：CI 编译成功、6 组几何规格模型测试通过，待用户游戏测试。未合并权威分支；不发布第三方二进制。
- 测试：2×2 右下湿格，右、下、右下角拒绝；其余干格侧允许；3×3/4×4、全湿、全干、多格目标、CE、停用 Large Pawns、深海不可通行与旧桥面行为回归。

## English
- 0.1.0 is the user-runtime-validated baseline. This branch integrates optional Large Pawns compatibility into the original packageId as 0.1.1, replacing the separate add-on.
- The shared REA 7.1.0 statically confirmed the effective footprint and melee reach interfaces of Large Pawns 0.26.1 in an isolated workspace; no third-party DLL was executed or uploaded. The previous def.size-based add-on did not use the dynamic footprint.
- Project each target cell onto the footprint; block the outward side and corner of wet facing cells; allow multi-cell targets if an eligible dry contact exists. Reuse existing swimming terrain classification and explicitly include deep ocean. Single-cell behavior, ocean impassability XML and SDBridge remain unchanged.
- Apply the restriction to melee queries, cast start, execution, and the Large Pawns melee reach helper; only deny, never convert an originally invalid attack into a valid one. Whether third-party prefixes separately prevent valid dry-side attacks remains unverified.
- Status: CI compilation succeeded; six geometry specification model tests passed; pending in-game user testing. Not merged to the canonical branch; no third-party binaries published.
- Test cases: 2×2 wet lower-right cell blocks right, below and lower-right diagonal; permit other dry facing sides; regress 3×3/4×4, all-wet/all-dry, multi-cell targets, CE, Large Pawns disabled, ocean impassability and existing bridge behavior.

## 构建证据 / Build evidence
- Source commit / 源码提交: `75cb19d5c340f2437b10549305d93e46ae03b0c3`.
- [CI run 52289358319](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/52289358319), artifact / 产物 18045949276, success / 成功, 0 errors / 错误, 1 warning / 警告 NU1603 (requested / 请求 1.7.5025, resolved / 实际 1.7.5028).
- [Draft PR / 草稿 PR #99](https://github.com/luckierboria-coder/Rimworld-Project/pull/99).
- Install ZIP / 安装包 SHA-256: `2b07f5fdab9acf953bdb8d8939b6cd5160ca13c3cfc8b6f5fa5be6a605ad8b38`. Original DeepOcean.xml and LoadFolders.xml byte-identical / 原有 XML 字节一致。
- Geometry tests are specification models, not execution of the compiled mod / 几何测试仅是规格模型，不是执行编译后的 Mod。

## 0.1.2 — 2026-12-28 SDBridge regression / 回归
- 用户实测 0.1.1 Large Pawns 功能有效，但放下的吊桥上不能近战。定位：逐格读取 TerrainGrid 绕过旧 SDBridgeNMWFix 对 NMW 的分类修复。
- 复用旧修复（commit a15b6d7d35d6bfd026bc67ce1690ea296b24d8ae）的精确假水前缀，所有 WMRP 水域限制先排除该地形；在旧修复未覆盖的 NMW 方法上补用既有三个 postfix。保留真实水、几何和深海 XML。
- 状态：8 组规格模型测试通过、CI 编译成功；待游戏回归。
- User confirmed 0.1.1 Large Pawns behavior works, but melee fails on lowered SDBridge drawbridges. Per-cell TerrainGrid reads bypass the old SDBridgeNMWFix classifier.
- Reuse the previous fix's exact fake-water prefix (commit a15b6d7d35d6bfd026bc67ce1690ea296b24d8ae) before WMRP terrain classification, and apply the three existing NMW postfixes only where the old fix does not already own the patch. Keep real water, geometry, and deep-ocean XML unchanged.
- Status: 8 specification model tests passed and CI compile succeeded; in-game regression pending.

- [CI run 52299105805](https://github.com/luckierboria-coder/Rimworld-Project/actions/runs/52299105805); artifact 18052111563; source / 源码 `8c372d432b8350195f751052534bea967de75712`.
- 0 errors / 错误; 1 warning / 警告 NU1603 (1.7.5025 requested / 请求, 1.7.5028 resolved / 实际).
- Install ZIP SHA-256 / 安装包 SHA-256: `fde39647ec22e60aeae5fe2b91746b1ad561320d7227a6253fdd56ed69740b63`. DeepOcean.xml and LoadFolders.xml byte-identical / 字节一致。
