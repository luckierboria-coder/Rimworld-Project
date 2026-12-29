# TLSU 0.1.0 · 地表导出 / Surface export

实验版。解压后用新版 Edge 或 Chrome 打开 TLSU.html，无需放进 Mods。备份原档和模组清单。先在游戏里撤回人员、动物、物资，拆除非地表建筑及楼梯、电梯，补好地形和屋顶，清除跨层任务、区域和标记，切回地表另存。退出后选择该副本，检查并下载新档。工具不会改原文件或 ModsConfig。

下载结果另放到 Saves。关闭 True Levels 及其扩展，保持其余模组顺序。核对日志、地图尺寸、人数、库存、地形、屋顶和河流，另存再读。失败则恢复模组和原档。不要在唯一存档上试用。

仅供已清空的标准 1.7 XML 地图。地表外网格、区域、矿藏和楼层组件将丢弃。不会自动搬运或退款。压缩物体非零、未知压缩网格或仍有楼层引用时可能拒绝转换。无法识别全部短哈希、索引、第三方组件和世界引用。仅模拟数据验证。

Open TLSU.html in recent Edge or Chrome. Back up saves and mod list. Evacuate all other floors, dismantle lifts and stairs, repair terrain and roofs, clear jobs and zones. Save on the surface and quit. Inspect a copy and download a new save. Disable True Levels and dependent mods, retain other mod order, verify logs, people, inventory, terrain and rivers, then save and reload. Restore original mods and original save if anything fails.

Experimental, standard 1.7 XML only. Discards off-surface grids, zones, resources and level components. No hauling or refunds. Unknown references and short hashes may remain. No game validation. Core tests use Python 3, Node 24 and xml-js via python test.py --node. Optional UI tests require Playwright and Chromium via python test.py.
