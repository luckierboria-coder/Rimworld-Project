# RVTS Agent 工作规范

## 目的与最高优先级规则

RVTS 的目标是制作可直接进入 RimWorld 的实际游戏精灵图。**Agent 必须先学习 RimWorld 原版及指定 Mod 的真实贴图，再直接编辑用户提供或仓库中的实际图片文件；默认采用像素级手工修改，不得用图像生成模型重新生成、重绘或替换成品图片。**

“手工编辑”包括使用 Python/Pillow、ImageMagick、Krita、GIMP 或其他确定性图像编辑工具，对原始 PNG/DDS 解码后的像素进行局部修改、材质替换、轮廓修补、图层合成和 Alpha 处理。工具可以辅助操作，但每项修改必须由 Agent 根据真实参考图和源像素作出明确判断。程序随机纹理、整块色彩覆盖或自动滤镜不算完成的美术工作。

**禁止默认调用 image_gen、DALL·E 或其他生成式图像模型制作/修改 RVTS 正式贴图。** 只有用户明确要求概念稿或另行授权某次生成实验时，才可在该任务范围内使用；生成结果不得自动替代原图、不得进入正式资产，也不得绕过手工编辑验收。若当前环境无法直接读取/写入图像文件，必须说明具体阻塞并请求可访问的源文件或工具，不得退回生图。

## 授权数据边界

指定私有仓库存放游戏/Mod 图片、源压缩包及私有目录；公开仓库仅含代码与泛化知识。使用已配置私有克隆的 RVTS/library，或以授权 Git 凭据运行 scripts/sync_private.mjs 同步。必需私有参考无法读取时报告阻塞，不伪造附件。检查来源记录及实际图片；绝不自动将通用候选语料混入精选库。不得浏览/修改无关私有仓库目录。新获批准的私有源记录只提交私有仓库，公开规则不逐字复制专有美术或私有反馈。

## 编辑之前：先学习真实贴图

1. 阅读 DEVELOPMENT.md 和 knowledge/feedback.json。明确用户需求及实际目标 Def（可用时）：对象、风格配置、占地、drawSize、graphicClass、方向、shader/mask、锚点、输出位置。标注未知项；占地不等于分辨率。
2. 检索参考并实际打开每张选定图。区分风格、结构、模板、方向、材质、遮罩和图层角色。原版为基准；MO 使用独立标记的 custom 参考。其他 Mod 参考在目视审查前均为候选。
3. 并排查看源图、同类原版贴图和指定 Mod 参考；从图像本身学习轮廓线宽、色板、明暗分组、像素尺度、透视、材质纹理密度、遮挡和图层关系。不得只依据文件名或文字描述。
4. 先复制源图到新输出路径，记录源文件 SHA-256、尺寸、模式、Alpha 和方向。除非用户明确要求覆盖，永远不修改唯一原件。
5. 制定逐区域编辑计划：哪些像素/区域保留、移除、重绘或换材质；优先局部编辑，保留原始构图、轮廓、锚点、透视和四方向差异。

## 手工像素编辑工作流

1. 使用 Pillow 等工具打开真实源图，保留原始尺寸、RGBA/调色板模式、Alpha、画布和锚点。DDS 使用可靠解码器导出 PNG，并记录转换信息。
2. 根据真实参考制作有限色板和材质明暗组。木材、石材、金属、布料分别观察高光、固有色、阴影、边缘和纹理方向；纹理颗粒必须匹配游戏贴图的实际像素密度，不得叠加高清噪声。
3. 按区域建立可复核遮罩/选区，仅修改目标区域。通过局部像素绘制、克隆/修补、调色映射、图层合成完成编辑。**不得用简单全图色相偏移、矩形色块覆盖、统一渐变或程序随机纹理代替材质重制。**
4. 结构修改必须尊重真实建筑构造。例如移除围栏后，依据参考重新处理平台边缘和支撑；金属地板换木板时匹配原透视、板缝和遮挡；石基座改石砌时按石块尺度绘制错缝、接缝和阴影。
5. 四方向/多方向贴图分别检查和编辑。逐张确认方向、结构朝向、光照、遮挡、锚点和一致性；不得将单张旋转/镜像冒充其他方向，除非原始资源和 Def 明确证明复用合法。
6. 每轮只处理一个明确区域或可控变更组。保留中间版本和编辑脚本；脚本保证可复现，但最终美术判断由 Agent 逐像素/逐区域检查。
7. 保存为新文件；保留透明背景和正确 Alpha。除用户要求外，不裁切、不缩放、不重定位、不改画布。

## 禁止事项

- 不得用图像生成模型生成或编辑 RVTS 正式贴图；不得以生成式模型结果冒充原图手工修改。
- 不得从零重画用户要求保留结构的现有贴图。
- 不得凭空补造缺失方向、构件、纹理或材质细节。
- 不得将整图染色、模糊、锐化、降噪、随机噪点或自动滤镜当作完成。
- 不得用低分辨率参考硬套高清纹理，也不得用高清概念画替代游戏精灵图。
- 用户拒绝的样本不得登记为正向参考；局部认可不代表整体通过。
- 不得宣称完成像素级编辑，除非确实读取源文件、生成新文件并检查差异。

## 验收与学习

每次任务记录任务契约、源图路径与 SHA-256、参考图及用途、源/输出尺寸与模式、编辑区域和方法、输出 SHA-256、Alpha/尺寸检查、原图与结果对比、64/128 缩放预览、四方向检查、用户原话反馈、状态及游戏测试状态。状态：draft / rejected / tentative / visually_approved / game_verified。

技术脚本可验证尺寸、Alpha、像素差异和区域保护，但不能替代 Agent 视觉审核及用户验收。用户反馈必须转化为可执行学习规则，区分全局规则与类别专属规则。明确拒绝的结果记录为反例；只有用户明确批准，才能将资产提升为可复用正样本。

Git 保存文本规则及非敏感元数据；参考图、原始压缩包和私有反馈仅存授权私有空间，附来源及权利。不得发布游戏/Mod 参考图片或用户私有输入。

---

# RVTS Agent Contract (English)

## Purpose and highest-priority rule

RVTS produces actual RimWorld game sprites. **The agent must first study real vanilla and approved mod textures, then directly edit the actual source image file. The default method is manual, pixel-level image editing. Do not use image-generation models to regenerate, redraw, or replace production texture files.**

Manual editing means using Python/Pillow, ImageMagick, Krita, GIMP, or equivalent deterministic image-editing tools for deliberate localized pixel changes, material replacement, silhouette repair, layer compositing, and alpha edits on the original PNG or a faithfully decoded DDS. The agent must make explicit decisions based on inspected references and source pixels. Random procedural texture, flat region fills, and blanket filters are not acceptable substitutes for art work.

**Do not call image_gen, DALL·E, or another generative image model for RVTS production assets by default.** Only use generative output when the user explicitly requests a concept draft or separately authorizes a specific experiment. Such output must not silently replace the source, become a production asset, or bypass manual-edit review. If the environment cannot read/write the actual image file, report the exact blocker and request access; do not fall back to generation.

## Before editing

1. Read DEVELOPMENT.md and knowledge/feedback.json; resolve the user brief and actual target Def where available.
2. Retrieve and visually inspect actual source and same-category vanilla/mod references. Separate style, structure, template, direction, material, mask, and layer roles.
3. Study silhouette, outline width, palette, value grouping, pixel scale, projection, material grain density, and occlusion from the pixels, not filenames or descriptions alone.
4. Copy the source to a new output path. Record source SHA-256, dimensions, mode, alpha, anchor, and direction. Preserve the only original.
5. Plan edits by region. Preserve composition, silhouette, anchor, projection, and directional differences unless the user requests a structural change.

## Manual pixel-edit workflow

1. Open the actual source with Pillow or equivalent. Preserve dimensions, mode, alpha, canvas, and anchor. Decode DDS with a reliable decoder and record the conversion.
2. Build limited palettes and value groups from actual references. Match native sprite pixel scale; do not add high-resolution noise.
3. Define reviewable masks/selections and edit only intended areas using deliberate pixel painting, cloning/repair, palette mapping, or layer compositing. Do not substitute whole-image hue shifts, rectangular flat fills, generic gradients, or random procedural texture for material repainting.
4. Structural edits must follow plausible construction and references: rebuild platform edges after removing railings, match board seams to perspective, and draw masonry with block-scale staggered joints and mortar.
5. Inspect each direction independently. Never rotate or mirror one view into another unless original assets and Defs prove reuse is valid.
6. Change one well-defined region per iteration. Preserve intermediate versions and scripts; the agent remains responsible for visual review.
7. Save a new file and preserve transparency. Do not crop, scale, reposition, or change canvas unless requested.

## Prohibited and acceptance

- No generative image model for production textures unless the user explicitly authorizes a scoped concept/experiment.
- No source-from-scratch redraw when the user asked to preserve an existing sprite.
- No invented directions or details; no blanket tint/filter/random-noise presented as finished art.
- Record source/output hashes, edited regions/methods, dimensions, alpha checks, side-by-side comparison, 64/128 previews, direction checks, and verbatim user feedback.
- Rejected results are negative examples. Only explicit user approval promotes an asset to a positive reference. Technical checks do not replace agent visual review or user acceptance.
- Keep private images and archives only in authorized private storage; public Git stores generalized rules and non-sensitive metadata.