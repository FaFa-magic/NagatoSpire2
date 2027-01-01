# 长门选角后宅（2026-11-01）

## 使用与边界

- 在长门及其皮肤的角色介绍面板内右侧显示后宅入口（用户标注的红框位置）；锁定角色、随机角色及其他角色不显示。
- 点击进入独立的本地展示界面，原选角页继续处理大厅网络，不切换 RunState、不创建玩家或正式休息房。
- 联机进入时复用官方 `OnUnreadyPressed`，发送 `SetReady(false)`。后宅打开期间，仅该大厅的 `SetReady(true)` 被拦截；退出后仍未准备，必须手动点击准备。
- 返回使用原版 `res://scenes/ui/back_button.tscn`，保留按钮动效、音效和返回快捷键。淡入 0.24 秒、淡出 0.16 秒。
- 后宅覆盖层使用官方热键阻挡器，临时禁用下层选角控件；正常返回时恢复，选角页关闭、断线退出或开始游戏时直接清理，不重新启用离开的页面。

## 长门与家具

进入时读取本地玩家当前选择的长门皮肤。长门在榻榻米上散步，偶尔停步站立。移动和步行动画均为原速的 85%。行走路线和停留时间只使用本地随机数。

左下角「家具」打开布置界面。初始拥有一个绯樱坐垫和一盏花灯。按住左键从家具栏或地面拖动家具，在绿色区域松开放置。松开时位置无效，家具会回到原处。也可先选中家具，再点击地面放置。右键可取消选择或收回已摆放的家具。「保存」会提交整套布局，「取消」恢复上一次保存的布局。

「商店」和「家具」共用三个分类。下表括号内为红尖尖售价，所有家具均可重复购买。选中商品后需要确认购买。库存来自初始数量和当前档案 `diamonds.json` 中的购买记录。布局单独保存为 `backyard.json`，取消布置不影响已购家具。

| 分类 | 家具 |
| --- | --- |
| 起居 | 绯樱坐垫、花灯、花见茶几、樱花盆景、樱纹箪笥、松鹤屏风（各 3） |
| 雅趣 | 招财猫（1）、花见棋盘（3）、鹤影书案（5）、红叶琵琶（4）、莳绘茶架（6）、弦月兜（8） |
| 庭趣 | 绣球花篮（2）、琉璃鱼钵（4）、苔石灯笼（3）、红枫盆景（5）、青花莲钵（2）、稻荷小社（7） |

「景致」中可以预览春樱、夏荫、秋枫或冬雪，并为中央地炉选择已解锁的样式。切换季节和已拥有的地炉不扣红尖尖，保存后生效。普通家具按件出售，地炉按档案永久解锁，每款只需购买一次。

| 地炉 | 红尖尖 |
| --- | --- |
| 炭火 | 默认拥有 |
| 明焰 | 2 |
| 煮茶 | 3 |
| 暖锅 | 4 |
| 盐烤香鱼 | 4 |
| 烤年糕 | 5 |
| 御狐香炉 | 7 |

从首页进入「商店 → 地炉」即可在房间中预览。只有确认购买时扣款，购买后点击「使用」保存到当前房间。直接关闭商店会还原预览，已解锁的地炉仍然保留。从「景致」点击带价格的地炉会打开对应的商店预览。此时关闭商店可以恢复未保存的选择，点击「使用」会带着新款返回「景致」，再点「保存」即可提交整套搭配。

旧布局中已经装备的明焰、煮茶或暖锅会继承到当前档案。首次保存时，`backyard.json` 的 `LegacyHearth` 记录继承款式，没有继承款时写入 `embers`。新购买记录采用 `diamonds.json` 中的固定交易编号 `backyard:hearth:{id}`。未知款式或未解锁的地炉在加载时回退到炭火。

行走和家具共用 24 × 10 的地面网格。地炉和墙边不可占用。开启「使用后宅替换原版火堆」时，原版火堆显示当前档案保存的四季、地炉和家具，保留本局玩家与休息选项。联机时每位玩家使用自己的设置。

## 文件

| 用途 | 路径 |
| --- | --- |
| 四季背景 | `NagatoSpire2/images/ui/backyard/nagato_backyard_{day,summer,autumn,winter}.png` |
| 地炉图集、炭火与缩略图 | `NagatoSpire2/images/ui/backyard/hearths.png`、`hearth_embers.png`、`hearth_embers_icon.png` |
| 后宅入口图标 | `NagatoSpire2/images/ui/backyard/nagato_backyard_icon.png` |
| 房间场景 | `NagatoSpire2/scenes/ui/nagato_backyard.tscn` |
| 入口场景 | `NagatoSpire2/scenes/ui/nagato_backyard_entrance.tscn` |
| 家具图集 | `NagatoSpire2/images/ui/backyard/furniture.png`、`furniture_study.png`、`furniture_garden.png` |
| 后宅菜单与分类图标、和纸底图 | `NagatoSpire2/images/ui/backyard/backyard_navigation.png`、`backyard_washi.png` |
| 商店、家具栏与拖动缩略图的柔影 | `NagatoSpire2/shaders/backyard_furniture_icon.gdshader` |
| 界面、房间与角色 | `NagatoSpire2Code/Nodes/Ui/NNagatoBackyard*.cs` |
| 地面与寻路 | `NagatoSpire2Code/Nodes/Ui/NagatoBackyardLayout.cs` |
| 购买与布局存档 | `NagatoSpire2Code/Nodes/Ui/NagatoBackyardStore.cs` |
| 大厅与生命周期 | `NagatoSpire2Code/Patches/NagatoBackyardPatches.cs` |
| 中英日韩文本 | `NagatoSpire2/localization/{zhs,eng,jpn,kor}/main_menu_ui.json` 中的 `NAGATO_BACKYARD.*` |

原 `ink_stained_steel_sakura_rest_site.png` 和正式休息点场景未修改。入口图标保留透明原图，Godot 导入尺寸上限 256，避免按大原图占用运行显存。背景保留原始生成尺寸并等比铺满。

## 家具与缩略图

起居、雅趣、庭趣各有一张 1536 × 1024 透明图集。家具参考本地碧蓝航线 `furnitrues` 的和风家具重绘，图标参考 `furnitureicon` 的小尺寸展示方式。商店显示单价，家具栏显示当前可摆放的件数。选中的家具带勾印，库存为零时图标变淡。

房间、商店和拖动预览共用同一套家具画稿。`BackyardFurniture.Catalog` 中的 `Region` 按物件轮廓取样，图标在四周各多取 12 像素供柔影使用。更换图集后需核对扩展区域，尤其注意书案左侧和琵琶顶端。拖入地面后，预览切回房间素材并按所在位置的透视缩放。家具的 `Id` 与存档对应，`Width` 和 `Depth` 决定占地格数，`Size` 控制显示宽度。

## 旧版验证记录（2026-11-01）

- Release 构建 0 警告、0 错误；禁用自动安装、未覆盖游戏目录。
- 隔离 Godot 4.5.1 + 实际 Spine 运行库 + 当前游戏 DLL：964 项检查通过，错误日志为空。
- 100 个随机种子的落点、四个无放回抽选、角色图层脚本剥离、脚底落点、官方返回按钮、热键阻挡与移除已验证。
- 主机／客户端使用真实 `StartRunLobby.SetReady` 与捕获式假传输验证：发送取消准备消息；别人全部准备时不能被底层 Ready 调用带入游戏；返回后控件恢复但不自动准备；显式准备重新可用；重复进入与离页清理不会断开大厅或创建游戏。
- 使用已安装雅努斯、塔什干、拉菲的实际休息场景、程序集和 Spine 资源进行只读兼容验证，三者均可独立克隆、播放和等比适配。
- 新的本地化键加入官方已加载表 `main_menu_ui`，不使用不会被默认加载的自定义表名。中文状态文字已原生渲染检查。
- 检查项目、日志及原生渲染截图：`D:/GitClone/.codex-build/nagato-backyard-20261101/`。预览副本位于 `art_sources/ui/backyard_20261101/`。

以上为独立原生引擎和模拟传输验证，尚非 Steam 双端实机联机验证；未穷举所有第三方 Mod。更新运行版本时须同时重新生成 **DLL 与 PCK**，不能只替换 DLL。

## 入口位置与多语言检查（同日追加）

- 先使用官方 `character_select_screen.tscn` 的实际 InfoPanel、MegaLabel / MegaRichTextLabel、对应语言字体和当前中英日文本检查，再调整入口。原英文介绍第二行宽 562 px，会与红框位置重叠；中文 384 px、日文 455 px。
- 入口改为 InfoPanel 子节点，而非屏幕右上角；140×140，面板右锚点偏移 `(-68,118,72,258)`。1920×1080 逻辑画面中的范围为 `(754,463)` 至 `(894,603)`，随官方面板入场动画一起移动。图标与标签同步小幅缩小。
- 仅长门的介绍 RichTextLabel 使用左对齐收缩布局与 460 px 宽度；24 px 字号不变。中文、日文仍为两行，英文自然换成三行，未改写翻译。名称、生命／金币／钻石行、遗物说明宽度均不变。
- 中英日逐项检查实际文字宽高与入口范围（额外包含 5 px 悬停安全边距），无重叠、无垂直截断，`Backyard` 标签可完整显示。切换其他角色／锁定／随机时恢复原始 SizeFlags 和最小尺寸；反复选择不重复创建入口。
- 最新 Release 构建 0 警告、0 错误；最新隔离原生引擎回归 **1003 项检查通过，错误日志为空**。包含原有主机／客户端取消准备与返回测试，但不等于 Steam 双端实机联机测试。
- 检查文件：`.codex-build/nagato-backyard-20261101/layout-final-native.log`、`layout-final-error.log`；三语预览 `entrance-{zhs,eng,jpn}-final.png`。预览副本存于项目 `art_sources/ui/backyard_20261101/`。

## 后宅入口悬停调整（2026-11-08）

- 按钮使用 `Arrow` 光标类型，沿用游戏 `NCursorManager` 已注册的自定义光标，不切换系统手形、不接管或隐藏全局光标。
- 清空 `TooltipText`，不再显示后宅悬停说明。按钮下方常驻的中英日名称继续保留。
- 仅 `Icon` 围绕自身中心平滑缩放至 **1.05 倍**；根节点、点击范围和名称文字不缩放、不移动，也不再整体调色。
- 图标使用独立的 `nagato_backyard_icon_outline.gdshader` 生成暖白细轮廓，悬停时显示、离开时取消，保留原图，不重绘贴图；材质 `resource_local_to_scene=true`，多个入口实例之间互不影响。
- Release 编译 0 警告、0 错误。隔离 Godot 原生回归 **1017 项检查通过，错误日志为空**：包括光标类型、空提示、准确缩放、描边开关、文字/点击范围不变、实例独立、快速进出、禁用/隐藏清理，以及原有中英日布局、后宅进入退出与主机/客户端取消准备测试。
- 记录：`.codex-build/nagato-backyard-20261101/hover-20261108-native.log`、`hover-20261108-error.log`；预览 `entrance-hover-20261108.png` 左侧正常、右侧悬停。副本在 `art_sources/ui/backyard_hover_20261108/`。
- 未修改正式游戏安装目录。发布时需同步更新 DLL 与含新 shader 的 PCK。

## 美术与提示词

使用内置 imagegen，未使用 CLI/API 后备路径。背景以项目原夜间休息房为编辑对象；图标以本地 AssetBundles 导出的 `bg_moran_2` 为建筑与配色参考。以下为最终生成提示词。

### 白天背景（lighting-weather / precise-object-edit）

> Asset type: finished 1920x1080 16:9 game background, daytime Japanese shrine residence lounge for Nagato from Azur Lane. Image 1 is the edit target: preserve this exact room's architecture, straight-on low eye-level camera, wooden beams and pillars, tatami pattern and perspective, low central rectangular sunken hearth, left blossom-painted fusuma and alcove with cherry blossom scroll and vase, right chest and vase, symmetrical wooden rear opening. Change night to a beautiful bright spring DAYTIME with natural soft sunlight, rich but harmonious colors, painterly anime game environment quality matching the original, crisp readable object boundaries, elegant restrained brushwork, no speckled noise. MOST IMPORTANT: the rear shoji sliding doors are now FULLY OPEN, panels retracted at the sides, revealing an open veranda and a luminous spring cherry garden with blue daylight outside. Do not leave a grid of closed shoji across the opening. The interior is clearly illuminated by daylight with soft natural cast shadows, not an orange night room. Preserve a generous clear tatami floor throughout the middle and foreground so four runtime characters can sit there; do not paint any people, silhouettes, pets, UI, buttons, lettering or additional foreground furniture. Keep the same cozy refined room and its original geometry, not a different room. Highest quality finished background painting, not photorealistic.

生成工具输出尺寸由工具决定；此处保留输出，不以强制拉伸伪造目标分辨率。

### 透明入口图标（stylized-concept）

> Asset type: ONE painted 2D game-menu icon, actual transparent background, for Nagato's Japanese shrine residence / dormitory entrance. The reference image is ONLY an Azur Lane environment palette and architecture reference; do NOT paint its whole landscape. Design a compact miniature Japanese wooden shrine residence, dark curved tiled roof, vermilion trim, cream sliding doors open at center, tiny cherry blossom sprig beside roof, restrained gold fox crest. Polished chibi anime game UI rendering, crisp dark outer contour, simple clearly readable silhouette at 64px, warm wood, sakura pink and subtle gold, soft hand-painted highlights. Front three-quarter view, complete object, generous transparent margin, no clipping. Only the small house and tiny attached blossom ornament, no people, no scenery, no lettering, no square card, no disc badge, no watermark or fog.
