# 简体中文
2026-12-29 从 RimWorld-Bioferrite4Pounder 主分支 7d0b4f7 迁入。原构建 52439142735 通过，未实机验证。3 个分支、27 条提交已试还原。旧 PR #1 是验证用草稿，独有的 README 提交已保留。历史报告仅适用于原版本。新构建结果见本仓库 Actions 与迁移 PR。请在本目录运行 README 的构建命令。
恢复原仓库历史到新目录：`git clone -b main Docs/history.bundle restored`。

# English
2026-12-29 imported RimWorld-Bioferrite4Pounder main at 7d0b4f7. Original build 52439142735 passed, gameplay unverified. Test-restored 3 branches and 27 commits. Old draft PR #1 was for verification and its unique README commit is preserved. Historical reports apply to their original versions. See Actions and the migration PR for new builds. Run README build commands from here.
Restore the old Git history into a new directory with `git clone -b main Docs/history.bundle restored`.

## 简体中文 · 2026-12-29
1.0.1 显式注册四个制作台，在 CE 通用弹药转换后恢复本弹的可见性和专属弹丸。中文与英文词条分离。查看 [BF4P] 日志，实机复查通用弹药、生成菜单、铁砧及装填。未实机验证。
## English · 2026-12-29
1.0.1 registers four benches and restores this shell's visibility and projectile after CE generic conversion. Chinese and English strings now load separately. Check [BF4P] logs, generic ammo, spawn menu, anvil and loading in-game. Runtime testing pending.

- 26db945 · Actions 52510773312 编译通过，0 警告、0 错误。安装包 12 个 XML 与工作区一致，11 项汉化匹配。
- 26db945 · Actions 52510773312 passed with no warnings or errors. All 12 packaged XML files match the workspace and 11 translations match their fields.

## 2026-12-29 · 1.0.2
简体中文：制作需活铁提取及 CE、MO 两项火药研究。移除旧的科技等级判断，不改工作台、成本或战斗数值。待游戏内验证。

English: Crafting requires Bioferrite extraction and both CE and MO gunpowder research. Removed the old tech-tier check. Benches, costs and combat values are unchanged. Gameplay verification pending.

- 4f6417c · Actions 52525407786 编译通过，12 个 XML 解析成功，配方仅变更一项前置。
- 4f6417c · Actions 52525407786 passed, all 12 XML files parsed, only one recipe prerequisite changed.

## 1.0.3 · 2026-12-31
采用 CE PrometheumFlame 和 FilthPrometheum。可用落点或迎弹面放置燃料，其余暴露格在 2.5 格内按 15% 散布。取消区域伤害和定时灭火。旧控制器仅供读档清理。待游戏测试。

Uses CE PrometheumFlame and FilthPrometheum. Fuel lands at a valid impact or near face and scatters at 15% per exposed cell within 2.5 tiles. No zone damage or timed extinguishing. Legacy controllers retire on load. In-game validation pending.

## 1.0.4 · 2026-12-31
活铁燃烧粉末、活铁粉末附着、活铁烈焰使用独立定义，复用 CE 点火与附着组件及地面贴图。旧存档中的既有燃料不转换。待实机验证。

Separate bioferrite powder, coating and flame definitions reuse CE fire components and the ground texture. Existing fuel in saves is left intact. In-game testing pending.

- e39c8ae · Actions 52876047205 编译通过，16 个 XML 解析成功，配方未变。
- e39c8ae · Actions 52876047205 passed, all 16 XML files parsed, recipe unchanged.

## 1.0.5 · 2026-12-31
可用迎弹格仍保证散布，其余有效格概率升至 40%。粉末耐久 120，易燃性 800%，每点热伤害附着 0.08，每游戏日衰减 9。保留 CE 火势上限和原配方，待实机验证。

The valid impact face remains guaranteed. Other eligible cells have a 40% scatter chance. Powder has 120 HP and 800% flammability. Coating gains 0.08 per point of heat damage and loses 9 per game day. CE fire cap and recipe unchanged. Gameplay testing pending.

- 1746d9e · Actions 52878420051 编译通过，16 个 XML 核对通过。
- 1746d9e · Actions 52878420051 passed, 16 XML files checked.
