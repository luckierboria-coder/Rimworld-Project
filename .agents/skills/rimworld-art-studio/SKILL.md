---
name: rimworld-art-studio
description: Generate, revise, inspect and learn RimWorld game textures using actual vanilla/MO/mod references, RimWorldArtMcp and native image generation; use for any RimWorld sprite or mod art request.
---

# RVTS（简体中文）

阅读 RVTS/AGENTS.md、RVTS/DEVELOPMENT.md、RVTS/knowledge/feedback.json 和上游 rimworld-texture-art Skill。将用户当前设计要求作为任务契约。未经验证工具支持，不得声称已向图像生成器提供参考图。MCP 运行时缺失时，在获准情况下运行文档中的 bootstrap，或报告具体阻塞；不得伪造调用。若生成器无法接受实际图片，停止参考条件生成流程并报告限制，不重复生成纯文字变体。使用实际目视审核参考，不仅用描述。默认原版；MO 是显式独立配置，其他 Mod 来源按用途审核。不得主动二次元化，不用程序化美术替代。遵循 RVTS/AGENTS.md 的质量与学习门槛。记录真实结果，适当获得用户批准才更新 Git 反馈；拒绝输出绝非正向参考。

Codex 路线：阅读 RVTS/CODEX.md，使用官方系统 imagegen Skill；先通过 C1 真实原生编辑验证。无实际图像工具时报告阻塞，不自动调用付费 CLI 或继续整塔绘图。

---

# RVTS
Read RVTS/AGENTS.md, RVTS/DEVELOPMENT.md, RVTS/knowledge/feedback.json and the upstream rimworld-texture-art skill. Use the user's current design requirements as the task contract. Never claim a reference was supplied to the image generator without verified tool support. If the MCP runtime is absent, run the documented bootstrap when permitted or state the exact blocker; do not fabricate calls. If the generator cannot accept actual images, stop the reference-conditioned workflow and report the limitation rather than repeatedly generating text-only variants. Use actual visually inspected references, not descriptions alone. Default vanilla; MO is an explicit separate profile, other mod sources must be reviewed per role. No unsolicited anime, no programmatic artwork substitute. Follow the quality and learning gates in RVTS/AGENTS.md. Record real outcomes and update feedback in Git only with appropriate user approval; rejected output is never a positive reference.

Codex route: read RVTS/CODEX.md and use the official system imagegen Skill; first pass C1 actual native edit verification. If actual image tools are missing, report the blocker, never automatically invoke paid CLI or continue full-tower generation.
