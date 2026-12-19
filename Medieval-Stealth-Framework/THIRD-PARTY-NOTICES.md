# Third-party asset notice

MFSF includes the image `1.7/Textures/UI/Watchtower/Build.png`, sourced from:

- Project: Total Fog
- Repository: https://github.com/pardeike/TotalFog
- Original path: `1.7/Textures/UI/Watchtower/Build.png`
- Copyright: Total Fog contributors
- License: Apache License 2.0
- Original image is retained unchanged and is used as the MFSF lookout construction/UI icon and blueprint ghost.

The MFSF in-world lookout renderer is a separate implementation. Its four-direction geometry and material-aware rendering are informed by the public Total Fog watchtower implementation. It is not a copy of Total Fog's gameplay code. See the included Apache-2.0 license text for the third-party asset terms.

## Telescope / 望远镜

No third-party telescope art or code is distributed. **Surveillance Shift** (`ferny.SurveillanceShift`, author ferny, audit copy commit `072a7cac9c3613924f357d373d77584d60ccc122`) was audited as a reference, but its `About/About.xml` has no license field and no LICENSE file was found, so its textures and code are not redistributed. The bundled telescope item and four-direction handheld textures are script-generated 32×32 fully transparent PNG placeholders (not AI-generated, not derived from Surveillance Shift); the handheld renderer ignores textures smaller than 64×64 and stays hidden until authorized art is supplied. The MO recipe references MO DefNames only and copies no MO files. See `docs/telescope-assets.md` for details.

未分发任何第三方望远镜美术或代码。**Surveillance Shift**（`ferny.SurveillanceShift`，作者 ferny，审计副本提交 `072a7cac9c3613924f357d373d77584d60ccc122`）仅作为参考审计；其 `About/About.xml` 没有 license 字段，也未发现 LICENSE 文件，因此未再分发其贴图或代码。随包的望远镜物品与四方向手持贴图均为脚本生成的 32×32 全透明 PNG 占位（非 AI 生图，非源自 Surveillance Shift）；手持渲染器会忽略小于 64×64 的贴图，在获得授权素材前保持隐藏。MO 配方仅引用 MO DefName，不复制 MO 文件。详见 `docs/telescope-assets.md`。
