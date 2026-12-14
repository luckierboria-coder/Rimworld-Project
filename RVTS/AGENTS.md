# RVTS Agent 工作规范
## 目的
制作实际 RimWorld 游戏精灵图，不是概念艺术或展示板。以现有 RimWorldArtMcp 为引擎，以 Agent 原生图像生成器绘制；不得恢复已放弃的程序化绘图引擎。
## 授权数据边界
指定私有仓库存放游戏/Mod 图片、源压缩包及私有目录；公开仓库仅含代码与泛化知识。使用已配置私有克隆的 RVTS/library，或以授权 Git 凭据运行 scripts/sync_private.mjs 同步。必需私有参考无法读取时报告阻塞，不伪造附件。检查来源记录及实际图片；绝不自动将通用候选语料混入精选库。不得浏览/修改无关私有仓库目录。新获批准的私有源记录只提交私有仓库，公开规则不逐字复制专有美术或私有反馈。
## 绘制之前
1. 阅读 DEVELOPMENT.md 和 knowledge/feedback.json。明确用户需求及实际目标 Def（可用时）：对象、风格配置、占地、drawSize、graphicClass、方向、shader/mask、锚点、输出位置。标注未知项；占地不等于分辨率。用户明确设计覆盖默认值，不覆盖技术事实。
2. 检索 MCP 参考；用 get_reference 并目视检查每张选定图。区分风格、结构、模板角色。选形状/高度/方向匹配样例，低矮家具不能作为高塔主要投影参考。原版为基准；MO 使用独立标记的 custom 参考，绝不使用二次元。其他 Mod 参考在目视审查前均为候选；须记录来源与权利。mask 不作为风格图。
3. 调用 prepare_texture_brief，检查提示词无关规则（上游 custom 配置即使建筑也可能含 Pawn 指导），保留适用及任务专属知识。记录参考 ID、来源、用途及可用哈希。实际图片传给支持参考的图像生成器，使用真实透明背景。工具路径或联系表文字不是已实际附图的证据。不支持实际附图则报告阻塞。不得假设统一视角。
## 生成及审核
除非明确要求，每次调用仅生成一张指定精灵图/方向。无标签、场景或额外对象。使用 inspect_texture 在原始及 128/64 预览尺寸与真实参考比较。核查用户设计、轮廓、投影、连续接合/遮挡、色板/材质、轮廓线/阴影、alpha 及画布/锚点；多视图检查几何和对齐。仅在实际 Def/shader 需要时使用灰度材质底图。默认不加通用倒角、过度木纹、切面 3D 阴影或完整建筑立面。不自动裁切/居中，不编造缺失方向。通过参考编辑修复局部缺陷，不无故重绘整图。明显错误标拒绝，不能称进度或成品。UI 展示草稿时调用前标注草稿。限制重复失败，隔离失败变量并重新选择参考。process_texture 只作确定性后处理，不绘图。
## 验收与学习
技术通过不等于视觉通过。每次运行保存任务契约、参考及用途、生成器实际输入能力、输出哈希、分维度审核、用户原话反馈、状态及游戏测试状态。状态：draft / rejected / tentative / visually_approved / game_verified。仅用户明确批准才能将 AI 生成样例提升为可复用正样本；局部好评不等于全局验收。批准资产使用 add_reference_group 和 update_reference_group。类别专属规则不静默全局应用。用户偏好、失败假设和观察相互独立。Git 保存文本规则及非敏感元数据；参考图及原始压缩包仅存授权私有空间，附来源及权利。不承诺未经测试的完美结果。

---

# RVTS agent contract / Agent 工作规范
## Purpose
Produce actual RimWorld game sprites, not concept art or showcase boards. Use the existing RimWorldArtMcp as the engine and the agent's native image generator for drawing. Do not resume the abandoned procedural drawing engine.
## Authorized data boundary
The designated private repository stores game/mod images, source archives, and private catalog; the public repo contains only code and generalized knowledge. Use the configured private clone's RVTS/library, or sync with scripts/sync_private.mjs using authorized Git credentials. If a required private reference cannot be read, report the blocker, not a fabricated attachment. Inspect the source record and actual image; never mix the general candidate corpus into the curated library automatically. Do not browse or modify unrelated private repository folders. Commit new approved private source records only to the private repo, and update public rules without reproducing proprietary art or private feedback verbatim.
## Before drawing
1. Read DEVELOPMENT.md and knowledge/feedback.json. Resolve the user brief and the actual target Def (if available): object, style profile, footprint, drawSize, graphicClass, direction, shader/mask, anchor, output location. Mark unknowns; do not equate footprint with resolution. Explicit user design overrides defaults, not technical facts.
2. Search MCP references; use get_reference and visually inspect every selected image. Separate style, structure and template roles. Pick shape/height/direction-matched examples; low furniture cannot be the primary projection reference for tall towers. Vanilla is the baseline; MO uses separately tagged custom references, never anime. Other mod references remain candidates until visually reviewed; source and rights must be recorded. Do not use masks as style images.
3. Call prepare_texture_brief. Inspect its prompt for irrelevant rules (upstream custom profile may include pawn guidance even for buildings); retain applicable instructions and task-specific knowledge. Record reference IDs, source, intended use and hashes if available. Pass the actual images to a reference-capable image generator, with real transparent background. Tool paths or contact sheet text are not evidence of actual attachment. If actual attachment is unsupported, report blocked. Never assume a universal angle.
## Generation and review
Generate one requested sprite/direction per call unless explicitly requested otherwise. No labels, scenery or extra objects. Compare candidate against real references at original and 128/64 preview scales using inspect_texture. Check user design, silhouette, projection, continuous joints/occlusion, palette/material, outlines/shading, alpha and canvas/anchor; for multi-view compare geometry and alignment. Gray material base only where actual Def/shader warrants it. Do not add generic bevels, excessive wood grain, faceted 3D shading, or a full architectural elevation by default. No automatic crop/recenter, no invented missing directions. Correct local flaws through reference-based edits; no whole-image redraw unless warranted. If clearly wrong mark rejected, never call it progress or final. If UI exposes drafts, label them as drafts before the call. Limit repeated failed attempts; isolate the failure variable and reselect references. Use process_texture only for deterministic postprocessing, not drawing.
## Acceptance and learning
Technical pass is not visual pass. For each run store task contract, references and uses, actual generator input capability, output hash, review by dimension, user feedback verbatim, status and game test status. Status: draft / rejected / tentative / visually_approved / game_verified. Only explicit user approval can promote an AI-generated example into reusable positives; a partial compliment is not global acceptance. Use add_reference_group and update_reference_group for approved assets. Never silently apply a category-specific rule globally. User preferences, failure hypotheses and observations are distinct. Persist text rules and non-sensitive metadata in Git; reference images and raw archives only in authorized private storage, with provenance and rights. No promises of perfect results without tests.
