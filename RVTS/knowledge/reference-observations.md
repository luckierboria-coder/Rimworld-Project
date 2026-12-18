# 参考研究 2026-12-14
来源：提供的原版 Assets(1).zip 与 MO resource.zip。七个成员原始 SHA-256 与 data/seeds.json 核对；解码原始 alpha 范围 0–255。对照原始私有联系表目视比较。这些是观察，不是统一投影模型，也不代表用户批准生成美术。

| 参考 | 原画布 | 目视观察 | 允许学习角色 |
|---|---:|---|---|
| Vanilla Column | 64×128 | 修长直立、正面可见、顶面极少、简单明亮几何面 | 高物体投影对比 |
| Vanilla DeepDrill | 128×128 | 压缩可见顶盖、深轮廓、明显直立圆柱/主体、紧凑底座 | 投影及直立轮廓 |
| Vanilla WoodFiredGenerator | 128×128 | 宽阔曲线色调区域、易辨识功能形状、细节稀疏 | 阴影和复杂度基准，非木材 |
| MO LogColumnA | 256×256 | 近黑圆轮廓、明亮椭圆顶、灰圆柱渐变、少量独立风格化高光 | 圆木底图，非所有物体固定相机 |
| MO DryingRack south | 512×384 | 前景立柱连续；横梁止于立柱内边界；宽阔灰阶阴影及独立高光 | 接合拓扑及材质语言 |
| MO ReinforcedLogGate south | 256×256 | 清晰连续圆木；简单明暗区域及功能轮廓，独立横向支撑 | 防御轮廓及色板，不复制门结构 |
| MO RuinedSiegeTower | 512×512 | 可见高度的高主体、倾斜/不对称废墟和车架细节 | 仅高结构参考；不将损毁或斜偏航复制至完整南向塔 |

不要把所有 MO 贴图概括为灰度；水井和风车样例有颜色。材质着色取决于实际 Def/shader。初始塔尝试比参考更倒角、更棕、更复杂，返回该风格属于回归。用户暂接受灰圆木材质但拒绝中断接合。下次试验须以实际图片作条件，而非仅此表。

---

# Reference study 2026-12-14
Source: supplied vanilla Assets(1).zip and MO resource.zip. Seven members' raw SHA-256 checked against data/seeds.json; decoded original alpha range 0–255. Visual comparison against original private contact sheets. These are observations, not a universal projection model and not user approval of generated art.

| Reference | Original canvas | Visually observed | Permitted learning role |
|---|---:|---|---|
| Vanilla Column | 64×128 | Elongated upright with front surfaces, very little top surface, simple light geometric faces | projection contrast for tall objects |
| Vanilla DeepDrill | 128×128 | Compressed visible top cap, dark outline and substantial upright cylinder/body, compact base | projection and upright silhouette |
| Vanilla WoodFiredGenerator | 128×128 | Broad curved tonal areas and recognizable functional shapes; sparse detailing | shading and complexity benchmark, not wooden material |
| MO LogColumnA | 256×256 | Near-black rounded contour, bright elliptical top, gray cylindrical tonal gradient, few isolated stylized highlights | round-log base art, not fixed camera for all objects |
| MO DryingRack south | 512×384 | Foreground posts remain continuous; horizontal crosspieces terminate at inner post boundaries; broad grayscale shading and isolated highlights | join topology and material language |
| MO ReinforcedLogGate south | 256×256 | Distinct continuous logs; simple light/dark areas and functional silhouette, separate horizontal support | defense silhouette and palette; don't copy gate structure |
| MO RuinedSiegeTower | 512×512 | Tall body with visible height, tilted/asymmetric ruin and carriage details | high structure reference only; do not copy damage or oblique yaw into intact south tower |

Do not generalize all MO textures as grayscale; well and windmill examples are colored. Material tint depends on actual Def/shader. The initial tower attempts were more beveled, brown, and intricate than these references; returning to that look is a regression. The user tentatively accepted gray log material but rejected the interrupted join. For next trials, condition on actual images, not this table alone.


## RimWorld 绘图风格第一轮学习 — 2026-12-18

本轮重新打开并目视检查私有精选库中的 6 张真实 PNG：Vanilla Column（64×128）、Vanilla DeepDrill（128×128）、MO LogColumn A（256×256）、MO DryingRack south（512×384），以及 Surveillance Shift TribalWatchtower、DominionTower。私有图像本体及哈希只保留在 Private-Project；公开记录仅保存概括性观察。另对照 RimWorld Wiki 的 Mod Textures 规范和 Ludeon 官方 Art Source 使用说明。

### 观察到的共同绘图语法

- 以剪影和远距离可读性优先：先读出物体是什么，再读结构分件；小尺寸下无法辨认的细节不应堆叠。
- 形体主要由少量明确的明暗面组织，而非照片级材质。高光、固有色、阴影应是有目的的色块/色阶，不是随机噪点。
- 轮廓处理依物体和原图而定。DeepDrill 的外形边界较暗；Column 的边缘更轻、更干净；MO 圆木柱则有深色圆润边界。不能把“统一加粗纯黑描边”当成所有 RimWorld 贴图的滤镜。
- 透视是物体识别的一部分，但不存在一个可套用到所有资产的固定相机角度。柱体顶面、底座、正面可见面积要按同类物体和游戏中的 drawSize/offset 判断。
- 材质通过轮廓、明暗分组和少量特征纹理区分。木材应表现圆木/板材构造及其接合；金属应表现硬边、板件、紧固/结构细节；不要给所有材质套同一种高光或噪声。
- Alpha、原始画布和锚点属于贴图本身的技术结构，不能为了“好看”随意裁切或居中。

### 已查看参考的分工

| 参考 | 直接观察 | 允许学习的内容 | 不应照搬 |
|---|---|---|---|
| Vanilla Column | 细长直立体，顶帽与底座可辨，正面高度占主导，顶部平面不夸张 | 原版高物体轮廓与纵向比例 | MO 木材、塔楼构造 |
| Vanilla DeepDrill | 紧凑圆顶/柱体组合，暗边界，有限明暗层次，底部支座清楚 | 原版物体的体块组织、边缘对比、简洁度 | 工业金属材质和钻机结构 |
| MO LogColumn A | 圆柱形轮廓，椭圆顶面，侧面宽阔灰阶渐变，少量独立高光/痕迹 | MO 圆木/圆柱的体积表达 | 直接将该渐变复制到板材或所有木结构 |
| MO DryingRack south | 圆木杆件、亮色端面、稀疏高光；立柱轮廓连续，横杆止于立柱内缘 | MO 木杆材质、杆件接合和结构连续性 | 未登记的其他朝向；不可把南向图旋转成其他方向 |
| Surveillance Shift TribalWatchtower | 复杂原木瞭望塔、绳索绑扎、梯子与尖桩；材质和结构细节明显多于原版小型物体 | 中世纪/部落高塔的结构与层级参考 | 将其认作原版基础风格或把所有绳索细节复制到别的塔 |
| Surveillance Shift DominionTower | 高纵向工业塔，平台格栅、金属板、扶梯、支撑框架分层明确 | 高塔的结构分层、正面可读性、前景遮挡 | 工业材质、警示条纹和该 Mod 的复杂度直接套用到 MO 木塔 |

### 暂定风格准则（待更多原版样本交叉验证）

1. **先定轮廓，再定大明暗面，最后才加细节。** 每个新增细节都必须提高形体、材质或功能可读性。
2. **控制细节密度。** 纹理线/刻痕/铆钉必须在原始游戏显示尺寸下仍然清晰；过细的细节会变成噪点。
3. **使用材质专属色阶。** 不要用整图染色代替木材、石材或金属的重绘。
4. **边缘线宽按真实同类参考测量。** Wiki 提到交互物体常见的黑色外轮廓约为每 64px/tile 2px，但这属于通用建议，不能覆盖实际源图差异；植物边缘也可能采用绿色或弱轮廓。
5. **把游戏技术约束与美术判断分开。** Wiki 给出的常见原版分辨率基准约 64 px/tile，新 DLC/Mod 常用 128 px/tile；实际输出仍必须以目标 Def 的 drawSize、原始贴图、画布、shader、Alpha 和渲染层为准。不能把 64/128 当成硬编码。
6. **区分风格来源。** Vanilla 是基础游戏参考；MO 是独立的中世纪 Mod 风格；Surveillance Shift 主要提供结构/投影样本；用户选定的 Medieval Tower 是独立的用户偏好风格目标，不可与 Vanilla 基准混为一谈。

### 下一步学习顺序

先扩充私有精选库中的原版建筑样本（木制、石制、金属各一组，至少包含简单家具/小型建筑与高耸建筑），再补 MO 的原木、木板、石砌和金属样本。每张参考都要实际打开，登记 Def、drawSize、drawOffset、graphicClass、shader、原始尺寸、Alpha 和可用方向。只有完成同类对照后，才制定具体资产的手工修改方案；本轮没有生成或修改任何贴图，也没有将任何新图登记为正向样本。

### 参考来源

- Ludeon 官方 Art Source 论坛帖：提供原版及 DLC 源美术，使用范围限定为制作 RimWorld Mod；资产版权仍归 Ludeon。
- RimWorld Wiki《Mod Textures》：贴图格式、像素密度、轮廓、mask、方向和建筑画布建议。该页标记为 Under Review，因此将其作为技术参考而非绝对规范。
- 私有精选库中的实际 PNG 与 Def 证据：Vanilla Column、Vanilla DeepDrill、MO LogColumn A、MO DryingRack south；另有 Surveillance Shift 两种瞭望塔图像及其源码/Def 审查记录。
