# MFSF telescope assets and licensing / 望远镜素材与许可

## 中文

## 更新（2026-12-19）：已获作者有条件许可，但公开仓库仍不分发 SS 素材
用户已确认获得 Surveillance Shift（SS）作者许可：**只要不将此 Mod 发布到互联网，即可使用其素材与绘制方式**。由于本 GitHub 仓库（`luckierboria-coder/Rimworld-Project`，public）及 Actions Artifact 都属于互联网发布渠道：
- 本公开分支与 CI 产物**继续只包含 32×32 透明占位**，不提交、不推送任何 SS 贴图，也不包含基于 SS 素材的本地绘制变体；
- 已按该许可在仓库之外生成本地私有构建（含 SS 四方向 `Spyglass_*.png` 原始 256×256 贴图与 SS `Mote_ObservationDevice` 式 `MoteAttached` 绘制方式），仅供用户本机安装，**不得上传或分发到任何公开渠道**；
- 若未来计划公开发布此 Mod，必须先移除全部 SS 素材与 SS 衍生绘制实现，恢复透明占位版本，或另行取得可公开发布的书面许可。


### 结论：素材授权阻塞，未分发任何第三方素材
望远镜的物品贴图、Gizmo 图标和四方向手持渲染原本计划直接复用 **Surveillance Shift**（下称 SS）的贴图与手持渲染实现。审计结果如下：

- 审计对象：`Surveillance Shift`，`About/About.xml` 中 `packageId` 为 `ferny.SurveillanceShift`，作者 `ferny`，支持 1.6/1.7；审计副本目录名包含提交标识 `072a7cac9c3613924f357d373d77584d60ccc122`。
- 授权检查：SS 的 `About/About.xml` 没有 `license` 字段或 `licenseUrl`，其目录及仓库副本中未发现 `LICENSE`、`LICENSE.txt`、`COPYING` 或授权声明文件。
- 按任务规范“如果授权不明确，报告阻塞问题，不得擅自替换素材或分发未经授权的资源”：SS 素材授权不明确，构成**未解除的许可阻塞**。因此本分支：
  - **没有**复制、打包或分发 SS 的任何贴图、XML、代码或手持渲染资源；
  - **没有**使用 AI 生成图片；
  - **没有**用无关美术资源冒充望远镜，也没有把望远镜伪装成武器；
  - 仅参考 SS 公开源码中的行为思路（`CompTelescope`/`JobDriver_UseTelescope`/`Mote_ObservationDevice` 的手持偏移、朝向与四方向叠加层思路），重新实现了独立的 `Mote_Telescope` 与 `TelescopeHandheldRenderer`；如后续需要逐字复用 SS 代码，仍需先获得明确许可。

### 当前随包内容（全部为透明占位）
为保持 Def、贴图路径和打包校验可加载，同时不引入任何未授权美术，本分支随包提供由脚本生成的**全透明 32×32 8-bit RGBA PNG 占位**（每张 83 字节，非 AI 生图，非 SS 素材）：

- `1.7/Textures/Things/Item/MFSF/Telescope.png` — 物品/建造图标占位。
- `1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_east.png`
- `1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_north.png`
- `1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_south.png`
- `1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_west.png`

`TelescopeHandheldRenderer.ArtAvailable()` 只接受宽高均 **≥ 64 像素**的四方向贴图，并缓存结果；32×32 透明占位会被明确忽略。因此在获得授权素材前：
- 游戏内不会生成不可见的 `MFSF_Mote_Telescope` 叠加层（无幽灵渲染、无每 Tick 无意义生成）；
- “手持渲染”设置仍可开关，但在占位状态下不会显示任何可见图像，这是许可阻塞下的显式降级；
- 物品在物品栏/地面上使用原版透明占位，Gizmo 图标使用原版 `TexCommand`（`GatherSpotActive` / `CannotShoot`），不使用 SS 图标。

### 获得授权后的接入方式
若 SS 作者或权利人提供明确、可再分发的书面许可，或有其他已授权素材：
1. 将四方向手持贴图（建议 256×256、8-bit RGBA、非交错、带透明通道，文件名与上列 `Spyglass_{east,north,south,west}.png` 一致）和物品贴图放入对应路径；手持贴图宽高需 ≥ 64。
2. 在 `THIRD-PARTY-NOTICES.md` 记录来源项目、仓库、原始路径、版权方、许可证与是否修改，并在 `ThirdParty/` 附许可证全文（如适用）。
3. 更新本文件与 `docs/telescope.md` 的素材状态，并重新运行 `Tools/package_alpha.py` 与 CI 打包。
4. 在真实 RimWorld 1.7 中验证四方向朝向、瞭望塔高架渲染、CE 武器绘制共存与 Waylith 环境；贴图授权前不得把 SS 资源提交到公开仓库或 ZIP。

### 配方与 Def 引用
配方仅引用 Medieval Overhaul 的 DefName（`Plasteel`、`DankPyon_IronIngot`、`DankPyon_Engineering`、`DankPyon_Workbench`），不复制 MO 素材。MO 的许可与分发遵循 MO 自身条款，本包不包含 MO 文件。

## English

## Update (2026-12-19): conditional author permission obtained; public repository still excludes SS assets
The user confirmed permission from the Surveillance Shift (SS) author: **the assets and drawing approach may be used as long as this mod is not published to the internet**. Because this public GitHub repository (`luckierboria-coder/Rimworld-Project`) and its Actions artifacts are internet publication channels:
- this public branch and CI artifact **continue to contain only 32×32 transparent placeholders**; no SS textures and no local SS-based drawing variant are committed or pushed here;
- a local private build was produced outside the repository under that permission (containing the original 256×256 SS `Spyglass_*.png` four-direction textures and an SS `Mote_ObservationDevice`-style `MoteAttached` renderer) for the user's own machine only; it **must not be uploaded or distributed to any public channel**;
- if this mod is ever to be published publicly, all SS assets and SS-derived drawing implementation must first be removed (restoring the transparent-placeholder version) or separate written permission for public distribution must be obtained.


### Conclusion: asset licensing is blocked; no third-party assets are distributed
The telescope item texture, Gizmo icon and four-direction handheld renderer were intended to reuse **Surveillance Shift** (SS) textures and handheld rendering directly. Audit result:

- Audited object: `Surveillance Shift`, `About/About.xml` `packageId` `ferny.SurveillanceShift`, author `ferny`, supports 1.6/1.7; the audit copy directory includes commit identifier `072a7cac9c3613924f357d373d77584d60ccc122`.
- License check: SS `About/About.xml` has no `license` field or `licenseUrl`, and no `LICENSE`, `LICENSE.txt`, `COPYING` or license statement file was found in its directory/repository copy.
- Per the task rule "if authorization is unclear, report the blocker and do not substitute assets or distribute unauthorized resources": SS asset authorization is unclear and remains an **unresolved licensing blocker**. Therefore this branch:
  - did **not** copy, package or distribute any SS texture, XML, code or handheld rendering resource;
  - did **not** use AI image generation;
  - did **not** substitute unrelated art or disguise the telescope as a weapon;
  - only referenced SS's publicly visible behavioural approach (`CompTelescope`/`JobDriver_UseTelescope`/`Mote_ObservationDevice` handheld offset, facing and four-direction overlay ideas) and reimplemented an independent `Mote_Telescope` and `TelescopeHandheldRenderer`. Reusing SS code verbatim would still require explicit permission.

### Bundled content (transparent placeholders only)
To keep Defs, texture paths and packaging validation loadable without introducing unlicensed art, this branch bundles script-generated **fully transparent 32×32 8-bit RGBA PNG placeholders** (83 bytes each; not AI-generated, not SS assets):

- `1.7/Textures/Things/Item/MFSF/Telescope.png` — item/blueprint icon placeholder.
- `1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_east.png`
- `1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_north.png`
- `1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_south.png`
- `1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_west.png`

`TelescopeHandheldRenderer.ArtAvailable()` accepts only four-direction textures with width and height **≥ 64** pixels and caches the result; the 32×32 transparent placeholders are deliberately ignored. Until authorized art is supplied:
- no invisible `MFSF_Mote_Telescope` overlay is spawned in game (no ghost rendering, no pointless per-tick spawning);
- the "handheld render" setting can still be toggled, but with placeholders no visible image is shown — an explicit degradation under the licensing blocker;
- the item uses the vanilla transparent placeholder in inventory/on the ground, and Gizmo icons use vanilla `TexCommand` (`GatherSpotActive` / `CannotShoot`), not SS icons.

### How to integrate after authorization
If the SS author/rights holder provides explicit redistributable written permission, or other authorized art is supplied:
1. Place the four-direction handheld textures (recommended 256×256, 8-bit RGBA, non-interlaced, with alpha, same `Spyglass_{east,north,south,west}.png` names) and the item texture in the paths above; handheld textures must be ≥ 64 pixels per side.
2. Record source project, repository, original path, copyright holder, license and modification status in `THIRD-PARTY-NOTICES.md`, and include the full license text under `ThirdParty/` where applicable.
3. Update this file and the asset status in `docs/telescope.md`, then rerun `Tools/package_alpha.py` and the CI package job.
4. Verify four-direction facing, lookout elevated rendering, CE weapon draw coexistence and Waylith in real RimWorld 1.7. Do not commit SS resources to the public repository or ZIP before authorization.

### Recipe and Def references
The recipe only references Medieval Overhaul DefNames (`Plasteel`, `DankPyon_IronIngot`, `DankPyon_Engineering`, `DankPyon_Workbench`) and copies no MO assets. MO licensing and distribution follow MO's own terms; this package contains no MO files.
