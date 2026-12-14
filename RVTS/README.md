# RimWorld Vanilla Texture Studio (RVTS)

RimWorld 1.7 及其他兼容版本的共享 Agent 美术工程。基于 [RimWorldArtMcp](https://github.com/chezhou9413/RimWorldArtMcp) 提交 `c02efbcde3a6cefd88504a25918750a5065ddbe8`。原上游 Skill 位于仓库级 `../.agents/skills/rimworld-texture-art`；使用 RVTS 封装 `$rimworld-art-studio` 引入专属训练及验收规则。

## 运行时配置（Node.js 22+、Git）
仓库根运行：
~~~sh
node RVTS/scripts/bootstrap.mjs
~~~
将固定上游检出到忽略目录 RVTS/.runtime/upstream，运行 npm ci，打印含实际绝对服务端及本地库路径的 TOML MCP 配置。合并到客户端配置（不得覆盖无关设置）并重新加载 MCP。仓库本地 Skill 发现需兼容 Agent，否则直接读取 Skill。命令不会安装到活动 ChatGPT 会话，不需要付费图像 API。客户端必须支持向图像工具提供实际参考图。GitHub 是持久知识/项目主机，不是图像生成后端。

~~~sh
node RVTS/scripts/smoke.mjs
~~~
检查七个上游工具名并实际请求原版建筑检索，不生成图片或验证美术。

## 授权私有参考存储
所有者指定独立私有 Private-Project 仓库存储资产，含 RVTS/library 上游兼容目录、源清单和压缩包迁移工具。授权 Git Agent 可只同步美术库到忽略的本地运行时，不同步无关私有项目文件：
~~~sh
node RVTS/scripts/sync_private.mjs OWNER/Private-Project
node RVTS/scripts/bootstrap.mjs
~~~
将 OWNER 替换为授权仓库所有者。脚本使用既有 Git 认证，不嵌入令牌。Bootstrap 优先同步目录。或设 RIMWORLD_ART_LIBRARY_DIR 指向单独授权的私有 checkout 的 RVTS/library。必需私有资产时设 RVTS_REQUIRE_PRIVATE=1，缺目录时失败而非静默使用空库。不得将私有二进制资产写入公开提交、工作流、产物或日志。私有 RVTS/README.md 记录语料迁移和来源状态。

## 数据与学习
公开仓库不含原版游戏和第三方美术。既有用户压缩包 Assets(1).zip、Defs.zip、MO resource.zip 与历史 Mod 压缩包为源输入；本地或授权私有存储，不镜像上游参考图。通过上游 MCP add_reference_group / update_reference_group 登记审核组。见 data/SOURCES.md 与 knowledge/feedback.json。历史语料此前已索引。私有目录现有四张真实源图及 Def 证据；完整语料已本地暂存验证，远端迁移待办。MO 使用 custom 家族及显式来源标记，目视检查候选。通过 Agent MCP 配置 RIMWORLD_ART_LIBRARY_DIR 分享授权私有目录及图片；单独设置 RIMWORLD_ART_OUTPUT_DIR。

首个回归案例：MFSF 3x3 瞭望塔，见 evaluations/watchtower.json。新候选推广前须视觉审核；技术冒烟不等于美术成功。

## Codex 原生绘图路线
优先执行 [CODEX.md](CODEX.md) 中 C1 实际参考图编辑诊断；不部署本地模型，不自动启用付费 API。C1 未通过前暂停整塔生成。

---

# RimWorld Vanilla Texture Studio (RVTS)
Shared agent art project for RimWorld 1.7 and other compatible versions. Based on [RimWorldArtMcp](https://github.com/chezhou9413/RimWorldArtMcp) at commit `c02efbcde3a6cefd88504a25918750a5065ddbe8`. The original upstream Skill is installed at repository scope in `../.agents/skills/rimworld-texture-art`; use the RVTS wrapper `$rimworld-art-studio` to include project-specific training and acceptance rules.

## Runtime setup (Node.js 22+, Git)
From repository root:
```sh
node RVTS/scripts/bootstrap.mjs
```
This checks out the pinned upstream into ignored `RVTS/.runtime/upstream`, runs npm ci, and prints a TOML MCP configuration using the actual absolute server and local library paths. Add that section to the client's configuration (merge, never overwrite unrelated settings), then reload MCP. Repo-local skill discovery requires a compatible agent; otherwise read the skill directly. The command does not install into an active ChatGPT session and does not require paid image APIs. The client must support supplying actual reference images to its image tool. GitHub is the persistent knowledge/project host, not an image-generation backend.

```sh
node RVTS/scripts/smoke.mjs
```
Checks the seven upstream tool names and actually requests a vanilla building search; does not generate images or validate art.

## Authorized private reference storage
The owner has designated the separate private Private-Project repository for assets. It contains an upstream-compatible catalog under RVTS/library, source manifest and archival migration tools. Agents with authorized Git access can synchronize only the art library into the ignored local runtime, not the unrelated private project files:
```sh
node RVTS/scripts/sync_private.mjs OWNER/Private-Project
node RVTS/scripts/bootstrap.mjs
```
Replace OWNER with the authorized repository owner. The script uses existing Git authentication and never embeds tokens. Bootstrap prefers the synchronized catalog when available. Alternatively set RIMWORLD_ART_LIBRARY_DIR to a separately authorized private checkout's RVTS/library. Set RVTS_REQUIRE_PRIVATE=1 when private assets are required, so a missing catalog fails rather than silently using an empty library. Do not add private binary assets to public commits, workflows, artifacts, or logs. The private repository's RVTS/README.md documents corpus migration and source status.

## Data and learning
Original game and third-party art are NOT included in this public repo. Existing user archives Assets(1).zip, Defs.zip, MO resource.zip and historical mod archives are source inputs. Keep them local or in authorized private storage; do not mirror the upstream reference images either. Use the upstream MCP add_reference_group / update_reference_group for reviewed groups. See data/SOURCES.md and knowledge/feedback.json. The historical corpus was indexed in prior experiments. The private catalog now holds four real source examples with Def evidence; the full corpus was staged and verified locally, and remote migration is outstanding. Use the MO custom family with explicit source tags and visually check candidates. Share the authorized private catalog + images with agents by setting RIMWORLD_ART_LIBRARY_DIR in their MCP configuration. Set RIMWORLD_ART_OUTPUT_DIR separately.

First regression case: MFSF 3x3 watchtower, see evaluations/watchtower.json. A new candidate must be visually reviewed before promotion. Never label technical smoke tests as art success.

## Native Codex drawing route
Prioritize the actual reference-image edit diagnostic C1 in [CODEX.md](CODEX.md); no local model deployment or automatic paid API. Suspend whole-tower generation until C1 passes.
