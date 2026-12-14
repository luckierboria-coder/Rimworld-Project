# 跨仓库项目管理入口

所有 Agent 在检索、接手、创建或迁移项目之前必须先读取 [统一项目管理规范](https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md)。该文档是统一管理规范的唯一维护源；本仓库以下专属规则继续有效。若工作分支文档较旧，另行读取默认分支最新根导航，不盲目合并整个分支。

## 仓库导航

阅读 [GAME-PROJECTS.md](GAME-PROJECTS.md) 了解游戏分类及当前位置。现有 RimWorld 路径和分支专属指令继续有效。继续项目之前定位实际活动分支及项目文档。日常开发不得合并、重命名、移动或删除无关项目目录或分支。公开分发必须获得许可；不得提交受限反编译代码、原版游戏二进制或私人数据。

## RimWorld 共用美术工作流

任何子项目创建或编辑 RimWorld 贴图/精灵图之前，阅读 RVTS/AGENTS.md 并使用仓库 Skill `.agents/skills/rimworld-art-studio/SKILL.md`。上游工具 Skill：`.agents/skills/rimworld-texture-art/SKILL.md`。不要将 RVTS 指令用于无关的纯代码工作。不得发布游戏/Mod 参考图片或用户私有输入。其他项目专属指令仍适用。


## 强制统一反编译入口（REA）

凡涉及反编译、逆向工程、二进制/程序集/字节码/打包程序静态分析，必须先使用 [REA 共用环境](https://github.com/luckierboria-coder/Private-Project/blob/main/REA/AGENTS.md)，并阅读 [REA 能力验证矩阵](https://github.com/luckierboria-coder/Private-Project/blob/main/REA/VALIDATION-MATRIX.md)。不为本项目另建平行环境，不未经用户批准绕过 REA。遇到不支持格式或缺失 Provider，记录能力缺口并优先评估接入 REA。仅分析获授权目标；受限反编译成果留在授权私有范围，不进入公开仓库。完整规则见统一管理准则第 9 节。



---

# Cross-repository management entry

Before discovering, taking over, creating or migrating projects, all agents must read the [canonical project management standard](https://github.com/luckierboria-coder/General-Projects/blob/main/PROJECT-MANAGEMENT.md). It is the sole maintenance source for common rules; repository-specific rules below remain valid. If the working branch has older docs, separately read current default-branch root navigation rather than blindly merging the entire branch.

## Repository navigation

Read [GAME-PROJECTS.md](GAME-PROJECTS.md) for game classification and current locations. Existing RimWorld paths and branch-specific instructions remain in force. Before continuing a project, locate the actual active branch and project documents. Do not merge, rename, move or remove unrelated project directories/branches as part of routine development. Public distribution requires permission; do not commit restricted decompiled code, original game binaries, or private data.

## Shared RimWorld art workflow

For RimWorld texture/sprite creation or editing in any subproject, read RVTS/AGENTS.md and use the repository skill `.agents/skills/rimworld-art-studio/SKILL.md`. Upstream tool skill: `.agents/skills/rimworld-texture-art/SKILL.md`. Do not apply RVTS instructions to unrelated code-only work. Do not publish game/mod reference images or private user inputs. Other project-specific instructions remain applicable.

## Mandatory unified decompilation entry (REA)

Any decompilation, reverse-engineering, binary/assembly/bytecode/packaged-artifact static analysis must first use the [shared REA environment](https://github.com/luckierboria-coder/Private-Project/blob/main/REA/AGENTS.md) and read the [REA capability validation matrix](https://github.com/luckierboria-coder/Private-Project/blob/main/REA/VALIDATION-MATRIX.md). Do not build a parallel environment for this project or bypass REA without user approval. Record unsupported formats or missing providers and assess integrating them into REA first. Analyze authorized targets only; keep restricted decompilation outputs in authorized private scope, never public repositories. See section 9 of the canonical management standard for full rules.
