# 导入候选参考
使用 Python 3.14+（旧版需 libzstd 处理用户提供原版压缩包）。安装 Pillow 后从仓库根执行：

`python RVTS/scripts/extract_seeds.py --vanilla /path/to/Assets.zip --mo '/path/to/MO resource.zip' --output RVTS/.runtime/candidates`

从提供的压缩包提取七张经哈希核验的候选 PNG，不添加到批准图库。检查每张及相关 Def；通过上游 add_reference_group 登记选定 PNG 组。私有库保存在公开 Git 树外或忽略的 RVTS/private-library。MO 使用 custom + 来源标签与独特标签；实际风格选择限审核候选。证据保留源图哈希。不得公开生成图或原压缩包。

七个源哈希已验证且原图于 2026-12-14 目视检查，见 ../knowledge/reference-observations.md。原记录称私有目录尚未在 GitHub 托管（最新状态另见 DEVELOPMENT.md）。添加组前核验当前源权利；锚点/模板或材质 shader 用途检查适用 Def。上游目录支持 custom 风格家族；MO 必须标记 MO，不使用无关二次元参考。

---

Use Python 3.14+ (older Python requires libzstd for the supplied vanilla archive). Install Pillow, then run from repository root:

`python RVTS/scripts/extract_seeds.py --vanilla /path/to/Assets.zip --mo '/path/to/MO resource.zip' --output RVTS/.runtime/candidates`

Extracts seven hash-verified candidate PNGs from the supplied archives. It does not add them to the approved gallery. Inspect each candidate and associated Def; register the selected PNG groups via upstream add_reference_group. Store the private library outside the public Git tree or in ignored RVTS/private-library. For MO use custom + source label and distinctive tags; restrict actual style selection to reviewed candidates. Preserve source image hashes in evidence. Do not publish the resulting images or original archives.

The seven source hashes were verified and the original images visually examined on 2026-12-14. See ../knowledge/reference-observations.md. The original record says the private catalog is not yet hosted on GitHub (see DEVELOPMENT.md for the latest status). Before adding groups, verify current source rights and inspect the applicable Def if using an anchor/template or material shader. The upstream catalog permits custom style families; MO must be tagged MO, never use unrelated anime references.
