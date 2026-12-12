# Safe removal / 安全卸载（experimental）
 
1. 备份原存档；启用 MFSF 并在游戏内打开 Mod Settings。
2. 点击“准备安全卸载”。预检遍历加载地图、世界 Pawn 与可访问 ThingHolder。若存在排队的 MFSF Job、打包/库存内设施或未知队列结构，先解决提示；预检不销毁物品。
3. 确认后暂停游戏、重新预检、关闭全局 MFSF、结束自有当前 Job、清理路线/潜行、取消自有蓝图与框架、原版拆除设施（按游戏规则返还材料，不额外复制；乌鸦塔存储营养不返还）、恢复延迟袭击信件。
4. 复查无已知自有设施或 Job 后，在游戏内另存为**新档**；退出游戏，再取消 MFSF。不要覆盖原始备份或在清理与保存之间重新启用 MFSF。
5. 测试新档能否在无 MFSF 环境正常加载；若失败，恢复原始备份及 MFSF。

This is a preparation tool, not proof that removing MFSF directly is safe. Unknown mod-specific world holders, job reservations, work-priority serialization, and removal of component classes on subsequent loading must still be tested. No save file is edited or overwritten by this tool.

本功能不保证直接取消勾选无损。自定义工作类型的存档序列化、第三方容器、预约释放、游戏内取消/拆除退款和缺失组件读档仍须实测；CI 不是存档卸载验收。全局总开关会影响其他存档，重新使用 MFSF 时应重新启用并保留旧存档备份。
