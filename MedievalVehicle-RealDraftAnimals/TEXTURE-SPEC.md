# M3.T — 基于 RX97 原图的贴图重制

状态：美术交由专业绘图 Skill。用户于 2026-12-14 明确拒绝首张东向预览，因不符合 RX97 原版风格。不得使用该预览；旧 clean 图不得作为正式重制的来源或验收成果。2026-12-14 用户后续批准仅在玩法测试包中临时复用 v0.1.7 的14张旧去牲畜贴图和遮罩，原像素不改、不公开上传；正式美术规格不变。玩法主线独立继续。
## 必需来源与依赖
- 以 RX97 Medieval Vehicle: Cammel 原压缩包 3040815967.zip 为美术基础，SHA256 5d87bc13e08f546547976d3ea11a71730ca4690a1da8dfff6d528d7437e47c79，作者 RangelX97，packageId RX97.Medieval.Cart.Cammel。运行时补丁依赖 RX97、SmashPhil.VehicleFramework（代码另依赖 Harmony），RX97 后加载。无独立重建车辆 Def 或替换原 Mod。未确立权限前不公开第三方衍生美术。
- 源路径 Textures/Things/RX97_HorseCart/RX97_HorseCart*.png、Textures/Things/RX97_YackCart/RX97_YackCart*.png。原货物层位于 RX97_HorseCartLayer 与 RX97_YackCartLayer。不得以旧 clean 图或联系表放大为源。
## 美术规格
- 保留原车体、货物、车轮、轮廓、视角、比例、线重、阴影及画布位置；除刻意编辑挽具/动物区域及明确批准背景清理外，源像素不变。仅移除烘焙动物图，基于 RX97 原图重建可信木辕、横梁/轭、绳/皮革连接点及遮挡结构边。不得重创车体或照片级渲染。
- 每车三正交方向（北/东/南）；适用时 VF 镜像西向。以实际 PawnRenderer 锚点验证两个独立役畜连接位置。无动物时是完整可用未套挽具车；有动物时横梁/辕不悬空、不穿身体，测试挽具/轭对齐及前后景层次。检查原方向覆盖层，保留原货物区，重制时考虑已过时的烘焙动物挽具像素。
- 马车主/基础/东向 1350x960 RGBA，北/南 960x1350 RGBA；牦牛车均 960x960 RGBA。精确匹配基础及各方向画布尺寸。交付匹配基础+北/东/南及北/东/南 RGB 颜色 mask PNG，至少 14 资产；保留原 mask/分层规范。主/基础沿用原方向（马车基础同东；牦牛不同）。无 JPEG、白/灰背景、缩放或全局改色。
- 源检查：牦牛基础/北/南角 alpha=3、东=13。局部清除背景雾，保护抗锯齿边。源 mask 为独立 RGBA（深色背景上红色重着色区；牦牛南 mask alpha 128–255）；勿视为普通透明精灵图。新挽具 mask 与车体对齐。
- 保留 XML 路径 MedievalVehicleDraftAnimals/HorseCart/HorseCartClean 与 MedievalVehicleDraftAnimals/YakCart/YakCartClean，除非 fixture 和蓝图路径同步更新。源图私有/本地；公开 GitHub 只存代码、清单及美术要求；不复制旧 clean 资产。
## 验收
1. 原图与新图全分辨率并排对比 alpha 棋盘及车辆颜色变体，审计改动区、未变车体和 mask。
2. 实机原始缩放检查三正交方向及镜像西向，验证无役畜/一/两役畜、运动、层序、不与货物车轮重叠、动物至轭对齐一致。按新锚点修偏移，不盲用旧值。
3. 检查车辆及建造蓝图、原人力车、MO 材料/mask。无虚假动物、重复阴影或矩形背景。
4. Tools/validate_rx97.py --assets LOCAL_STAGE 验证格式尺寸；格式不等于美术批准。
当前阻塞：新美术未制作或批准，XML fixture 独立有效，资产就绪重置待办。旧 14 文件美术通过仅为历史，不被发布接受。

---

# M3.T — RX97 source-derived texture remake
Status: art work deferred to a specialist drawing skill. User explicitly rejected the first generated east-view preview on 2026-12-14 for failing to match RX97 original style. Do not use that preview; old clean art must not be the source or acceptance deliverable for the formal remake. On 2026-12-14 the user subsequently approved temporary reuse of the 14 v0.1.7 animal-free sprites and masks in gameplay test packages only, unchanged pixels and no public upload; formal artwork requirements remain unchanged. Main gameplay development continues independently.
## Mandatory source and dependencies
- Use original RX97 Medieval Vehicle: Cammel archive 3040815967.zip, SHA256 5d87bc13e08f546547976d3ea11a71730ca4690a1da8dfff6d528d7437e47c79, author RangelX97, packageId RX97.Medieval.Cart.Cammel, as the artwork base. Runtime patch requires RX97 and SmashPhil.VehicleFramework (plus Harmony for our code), loads after RX97. No stand-alone recreated vehicle defs or replacement of original mod. Do not publish third-party derived artwork until permissions established.
- Source paths: Textures/Things/RX97_HorseCart/RX97_HorseCart*.png and Textures/Things/RX97_YackCart/RX97_YackCart*.png. Original cargo layer files under RX97_HorseCartLayer and RX97_YackCartLayer. No legacy clean graphics or contact-sheet upscaling as source.
## Art specification
- Preserve original vehicle body, cargo, wheels, silhouette, perspective, proportions, line weight, shading and canvas placement; keep unchanged source pixels outside intentionally edited harness/animal region except explicitly approved background cleanup. Remove only baked animal graphics and reconstruct believable wooden shafts, crossbar/yoke, rope/leather attachment points and any occluded structural edges based on RX97 original art. Do not reinvent wagon design or make photorealistic render.
- Three authored cardinal views per cart (north/east/south); VF mirrored west where applicable. Validate two separate animal attachment positions against actual PawnRenderer anchors. Cart without animals must look like a complete usable unhitched cart. Cart with animals must not show floating bars or shafts through animal bodies; harness/yoke alignment and foreground/background layer ordering must be tested. Inspect original directional overlays: preserve original cargo areas, but any obsolete baked animal harness pixels must be considered in the remake.
- Horse main/base/east 1350x960 RGBA; north/south 960x1350 RGBA. Yack all 960x960 RGBA. Match base and direction-specific canvas dimensions exactly. Deliver matching base + north/east/south and north/east/south RGB color-mask PNGs, at least 14 assets total; original mask and layering conventions preserved. Main/base image follows original orientation (Horse base same as east; Yack base differs). No JPEG, white/gray background, resizing, or global color alteration.
- Source inspection: yak base/north/south corner alpha=3, east alpha=13. Remove unwanted background haze locally; protect antialiased edges. Source masks are separate RGBA images (red recolor regions over dark background; yak south mask alpha ranges 128–255); do not treat as ordinary transparent sprites. New harness mask must align with corresponding body.
- Preserve existing XML path contract MedievalVehicleDraftAnimals/HorseCart/HorseCartClean and MedievalVehicleDraftAnimals/YakCart/YakCartClean unless updated together with fixture and blueprint paths. Source art private/local; GitHub public repo holds code, manifests and art requirements only. No old clean asset copying.
## Acceptance
1. Compare full-resolution originals and new sprites side-by-side with alpha checkerboard and vehicle color variants. Audit changed regions, unchanged cart body and masks.
2. Inspect all three cardinal views plus mirrored west in-game at native zoom. Verify clean cart with no team, one animal, two animals; motion, correct layer ordering, no overlap with cargo/wheels and consistent animal-to-yoke alignment. Correct offsets based on new anchors, not blindly retain old values.
3. Check vehicle and build blueprints, original human cart, MO materials and masks. No artificial animals, duplicate shadows or visible rectangular background.
4. Validate format/dimensions with Tools/validate_rx97.py --assets LOCAL_STAGE; format validation alone is not art approval.
Current blocker: new artwork not authored or approved; XML fixture remains valid independently, asset readiness reset to pending. Old 14-file legacy art pass is historical only, not accepted for release.
