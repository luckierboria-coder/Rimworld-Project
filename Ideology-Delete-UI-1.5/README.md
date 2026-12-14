# Ideology Delete UI 1.5 v1.2

本版实现在存档内无条件删除意识形态。

点击任一意识形态行垃圾桶图标，确认后自动：
- 重新分配当前信奉该意识形态的所有 Pawn；
- 重新分配以其为主要意识形态的阵营；
- 移除全部次要阵营引用；
- 取消所属活动仪式；
- 清理婴儿意识形态接触引用；
- 若为最后剩余意识形态则生成回退意识形态；
- 调用原版 `Find.IdeoManager.Remove(ideo)`。

正常游戏内意识形态页面新增垃圾桶。开发者模式也有 `Ideoligion -> Force delete ideoligion...`。不修改游戏前意识形态配置页面。

---

# Ideology Delete UI 1.5 v1.2

This version implements unconditional in-save deletion.

Click the trash icon on any ideoligion row. After confirmation the mod automatically:
- reassigns every pawn currently believing in that ideoligion;
- reassigns any faction using it as primary;
- removes all minor-faction references;
- cancels active rituals belonging to it;
- cleans baby ideology-exposure references;
- generates a fallback ideology if this is the last remaining ideology;
- calls vanilla `Find.IdeoManager.Remove(ideo)`.

The normal in-game Ideology screen gets the trash button. Developer mode also gets:
`Ideoligion -> Force delete ideoligion...`

The pre-game ideology configuration pages are not modified.
