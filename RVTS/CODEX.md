# RVTS Codex 原生 ImageGen 接入

## 路线与能力边界
使用 Codex 支持的仓库环境、系统自带 [imagegen Skill](https://github.com/openai/skills/blob/main/skills/.system/imagegen/SKILL.md)、现有 RVTS 和 RimWorldArtMcp。不安装绘图模型，不要求本地 GPU，不申请 API Key，不自动启用付费 CLI。官方 Skill 要求本地编辑目标先用 `view_image` 显示，再用内置 `image_gen` 编辑；不能假定文件路径就是模型输入，也不能假定每种 Codex 环境都有该工具。本工程只接入工作流，不重复安装系统 Skill，不训练模型权重。

## C0 启动
在有内置图像工具及仓库文件权限的 Codex 会话中选择本仓库 main，阅读 RVTS/AGENTS.md、DEVELOPMENT.md 和官方 imagegen Skill。运行：
```sh
node RVTS/scripts/bootstrap.mjs
```
已有锁定的上游依赖即可使用技术验证脚本；C1 不需要私有图库。开始真实美术任务前按 README 同步授权私有图库并确认 MCP 可用；若缺少 Git、网络、私有权限、view_image 或 image_gen，记录阻塞，不把其他界面的生成结果冒充 Codex 测试，不自动转向付费 API。

## C1 真实参考图编辑诊断
```sh
node RVTS/scripts/codex_probe.mjs prepare
```
此命令在忽略的 runs 目录创建随机的技术测试图（八个随机形状与一个蓝色方块），返回 source.png、清单及提示词。它不是游戏美术，也不是生成器。用 Codex 的 view_image 实际显示该 source.png；仅将图像和命令返回的 requestedEdit/prompt 提供给原生图像编辑流程。只调用一次内置 image_gen，修改中心蓝方块为橙色，保留八个其他图形及画布；不向生成器提供脚本、随机排列文字描述或数值答案。记录原生工具调用/输出路径、图像可见性、实际编辑方式与任何限制。将生成结果复制至忽略的试验目录，保留原始图，不用程序代画或修补。执行：
```sh
node RVTS/scripts/codex_probe.mjs check RUN_DIR OUTPUT_PNG
```
输出 SHA-256、尺寸及三个像素保留指标；临时阈值为目标橙色 75%、非目标前景 75%、背景 95%，并限制方形比例。此阈值只适用于合成探针。像素通过、真实原生编辑调用证据和人工检查三者都需要，才能将 C1 标为通过。指标本身不是模型输入审计，更不是美术验收。禁止用单元测试的确定性编辑结果冒充真实绘图。未通过时检查原因，至多一次针对性重试，不恢复重复整塔生成。

## C2–C6
C1 通过后，C2 使用真实游戏参考图执行单一局部变化，保持原图投影及轮廓；C3 明确结构、风格、渲染层用途并进行多参考试验（有真实图像输入能力才执行）；C4 使用既有反例和 64/128 预览作对比；C5 才重新测试 MFSF 塔，保持 3×3 占地，不自动更改 Def；C6 将经用户批准的作品及经验写入既有双仓库。不得公开参考原图、私有失败样本或上传完整运行日志到公开 CI。上游同类塔图已保存为补充结构参考，非批准美术样本；用户首选塔原图仍需在授权会话中实际取得，不以描述替代。

## Codex 接手指令
在当前工程执行 C1 真实原生参考图编辑诊断（按本文件）。不要只写计划，不使用 CLI/API fallback，不生成瞭望塔，不代画输出。报告源图哈希、实际 view_image 和 image_gen 调用证据、输出哈希、像素结果及是否通过；若缺工具直接报告具体阻塞。仅将非敏感结果写回 DEVELOPMENT.md（中英双语），不要提交参考图或私有日志。

---

# RVTS native Codex ImageGen integration

## Route and capability boundary
Use a supported Codex repository environment, the system [imagegen Skill](https://github.com/openai/skills/blob/main/skills/.system/imagegen/SKILL.md), existing RVTS and RimWorldArtMcp. Do not install image models, require a local GPU, request an API key, or automatically enable paid CLI. The official Skill requires displaying a local edit target with view_image before editing with built-in image_gen; a file path is not necessarily model input and not every Codex environment necessarily exposes the tool. This project integrates the workflow, does not duplicate the system Skill, and does not train model weights.

## C0 startup
In a Codex session with built-in image tools and repository access, select this repository's main branch, read RVTS/AGENTS.md, DEVELOPMENT.md and the official imagegen Skill. Run:
```sh
node RVTS/scripts/bootstrap.mjs
```
The existing pinned upstream dependencies suffice for the diagnostic script; C1 does not need the private library. Before real art work, synchronize the authorized private library per README and confirm MCP availability; if Git, network, private authorization, view_image or image_gen is missing, record the blocker. Do not substitute generation from a different surface for a Codex test or automatically switch to paid API.

## C1 actual reference-image editing diagnostic
```sh
node RVTS/scripts/codex_probe.mjs prepare
```
This creates a randomized technical fixture (eight random shapes and one blue square) under ignored runs, returning source.png, the manifest and the prompt. It is not game art or a generator. Actually display source.png using Codex view_image; supply only the image and the returned requestedEdit/prompt to the native image editing flow. Make one built-in image_gen call to change the central blue square to orange, keeping the eight other shapes and canvas unchanged. Do not supply the script, textual description of the random arrangement or numerical answers to the generator. Record native tool call/output path, image visibility, actual edit mode and limitations. Copy the generated result into the ignored trial directory, preserve the original, and do not draw or repair the result programmatically. Run:
```sh
node RVTS/scripts/codex_probe.mjs check RUN_DIR OUTPUT_PNG
```
Reports SHA-256, dimensions and three pixel-retention metrics; provisional thresholds are 75% target orange, 75% non-target foreground and 95% background, plus square aspect ratio. These apply only to the synthetic probe. Pixel pass, actual native edit-call evidence and human visual inspection are all required to mark C1 passed. Metrics alone are not an audit of model input or an art acceptance test. Never use the deterministic unit-test edit as a real generated result. On failure inspect the cause, allow at most one targeted retry, and do not resume repetitive whole-tower generation.

## C2–C6
After C1 passes, C2 performs a single local change on an actual game reference preserving projection and silhouette; C3 explicitly separates structure, style and layer roles and tests multiple references (only with actual image inputs); C4 compares existing negatives and 64/128 previews; C5 then retests the MFSF tower, retaining 3×3 footprint without automatic Def changes; C6 records user-approved outputs and lessons in the existing dual-repository architecture. Do not publish source references, private negatives or complete private logs to public CI. Upstream same-form tower images are stored as supplemental structural references, not approved style examples; the user's preferred original tower must still be obtained as a real image in an authorized session, not replaced by a description.

## Codex handoff instruction
Execute the C1 actual native reference-image edit diagnostic in the current project (per this file). Do not merely plan, use CLI/API fallback, generate a watchtower, or programmatically substitute an output. Report source hash, actual view_image and image_gen call evidence, output hash, pixel results and pass/fail; if a tool is missing report the specific blocker. Write back only non-sensitive findings in bilingual DEVELOPMENT.md, never commit reference images or private logs.
