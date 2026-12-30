# TLSU 0.2.1 · 两端裁层 / Trim outer floors
备份存档。撤走最高、最低两层的人和物，拆掉通往两层的楼梯和梯井，结束跨层任务，切回地表另存退出。解压后用 Edge 或 Chrome 打开 Trim.html，选择 .rws，检查地图编号和楼层，确认后下载独立副本。勿放进 Mods，勿覆盖原档。
保持 True Levels 及扩展启用。关闭“为现有地图添加楼层”，按预览设置地下及地上数量。七层变五层时分别设 2，五层变三层分别设 1。多张地图一次只处理指定 ID。检查人口、物资、楼梯、屋顶、河流、日志，另存重载。异常时恢复设置与原档。实验版，未实机验证，不保证所有扩展数据或索引正确。
Back up first. Evacuate both extreme floors, remove their links, finish jobs and save at ground level. Open Trim.html locally in Edge or Chrome. Check the map and download a new copy. Keep True Levels enabled, disable growth on existing maps and adjust counts to match. Only trailing bands can be trimmed. Verify inventory, pawns, roofs, paths, rivers and logs on reload. Experimental, no live validation.
Tests: Python 3, Node 24 and xml-js. Run python test_trim.py.

0.2.1 支持 NAF 覆盖色、Weathering 建造时间网格和已验证格式的历史索引。记录指向待删层时停止。首次检查请留空确认码。单一压缩物体编号不代表已识别物品类型。只有接受丢弃副本中列出的物体时才输入页面给出的编号和格数，重新检查。多种编号、普通物体或越界引用仍会阻止导出。
0.2.1 supports NAF cover colors and Weathering timestamps. The first check blocks unknown compressed objects. Only confirm the displayed ID and count if losing those cells in the copy is acceptable. Multiple IDs, ordinary things and dangling positions remain blocked.
