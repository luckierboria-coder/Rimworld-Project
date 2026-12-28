# 进度 / Progress — 2026-12-28

## 中文
- 0.1.0 为用户实际游戏验证基线；本分支 0.1.1 在原 packageId 中集成 Large Pawns 兼容，不再依赖独立补丁。
- 通过统一 REA 7.1.0 在隔离工作区静态确认 Large Pawns 0.26.1 的有效占地及近战可达性接口；未执行或上传第三方 DLL。之前基于 def.size 的独立补丁没有按动态占地判断。
- 按目标格向占地矩形投影，湿格对应正向与角向不可攻击；多格目标存在合法干燥接触即可。沿用既有游泳地形分类，并明确加入深海；单格规则、深海不可通行 XML、SDBridge 不变。
- 近战查询、开始、执行以及 Large Pawns 近战可达辅助方法均加限制；只拒绝，不把原本无效的攻击变为有效。未验证第三方前缀是否额外阻止有效干燥侧攻击。
- 状态：实现完成，待 CI 编译与用户游戏测试。未合并权威分支；不发布第三方二进制。
- 测试：2×2 右下湿格，右、下、右下角拒绝；其余干格侧允许；3×3/4×4、全湿、全干、多格目标、CE、停用 Large Pawns、深海不可通行与旧桥面行为回归。

## English
- 0.1.0 is the user-runtime-validated baseline. This branch integrates optional Large Pawns compatibility into the original packageId as 0.1.1, replacing the separate add-on.
- The shared REA 7.1.0 statically confirmed the effective footprint and melee reach interfaces of Large Pawns 0.26.1 in an isolated workspace; no third-party DLL was executed or uploaded. The previous def.size-based add-on did not use the dynamic footprint.
- Project each target cell onto the footprint; block the outward side and corner of wet facing cells; allow multi-cell targets if an eligible dry contact exists. Reuse existing swimming terrain classification and explicitly include deep ocean. Single-cell behavior, ocean impassability XML and SDBridge remain unchanged.
- Apply the restriction to melee queries, cast start, execution, and the Large Pawns melee reach helper; only deny, never convert an originally invalid attack into a valid one. Whether third-party prefixes separately prevent valid dry-side attacks remains unverified.
- Status: implemented, pending CI compilation and in-game user testing. Not merged to the canonical branch; no third-party binaries published.
- Test cases: 2×2 wet lower-right cell blocks right, below and lower-right diagonal; permit other dry facing sides; regress 3×3/4×4, all-wet/all-dry, multi-cell targets, CE, Large Pawns disabled, ocean impassability and existing bridge behavior.
