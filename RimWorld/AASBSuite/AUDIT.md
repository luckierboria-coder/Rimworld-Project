# 简体中文

TL 和 AASB 同为单图分带。TL 步长为单层高度加存档隔离带，物理顺序由 trueLevels.bandLevels 指定。AASB 新 Z = (层号 − 最低层号) × (层高 + 2) + 局部 Z。主图网格按行搬移，位图低位优先。仅处理可识别坐标，未解决全部第三方线性索引、哈希冲突及跨图目标。

TL 先规划连接再分段寻路。AASB 向搜索内核加入连接边，特定捷径可能触发重算。性能补丁保留搜索逻辑，优化卡住扫描、区域填充、同层判定和单字掩码。热交换复用 TL 默认规则，每 120 Tick 执行。梯口向上 15%，向下 3%，洞口每格 3% 上限 15%，反向乘 0.2。楼板按重叠格数 × 0.0024 除以各自面积。电梯和真空排除。

# English

Both systems pack floors into one map. TL stride equals height plus saved gutter, ordered by trueLevels.bandLevels. New AASB Z = (level − lowest level) × (height + 2) + local Z. Move main-map grids row-wise with least significant bit first. Only recognized coordinates are mapped. Third-party linear indices, hash collisions and cross-map targets remain unresolved.

TL plans connectors before routing segments. AASB expands connector edges in the search kernel and may rerun for selected shortcuts. The patch preserves search logic and targets watchdog scans, region fills, same-floor checks and single-word masks. Heat follows TL defaults every 120 ticks. Stairs transfer 15% up and 3% down. Holes transfer 3% per cell capped at 15%, multiplied by 0.2 downward. Floors use overlap × 0.0024 divided by each room area. Lifts and vacuum are excluded.
