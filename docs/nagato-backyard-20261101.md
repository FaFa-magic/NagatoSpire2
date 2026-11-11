# 长门选角后宅（2026-11-01）

## 使用与边界

- 在长门及其皮肤的角色介绍面板内右侧显示后宅入口（用户标注的红框位置）；锁定角色、随机角色及其他角色不显示。
- 点击进入独立的本地展示界面，原选角页继续处理大厅网络，不切换 RunState、不创建玩家或正式休息房。
- 联机进入时复用官方 `OnUnreadyPressed`，发送 `SetReady(false)`。后宅打开期间，仅该大厅的 `SetReady(true)` 被拦截；退出后仍未准备，必须手动点击准备。
- 返回使用原版 `res://scenes/ui/back_button.tscn`，保留按钮动效、音效和返回快捷键。淡入 0.24 秒、淡出 0.16 秒。
- 后宅覆盖层使用官方热键阻挡器，临时禁用下层选角控件；正常返回时恢复，选角页关闭、断线退出或开始游戏时直接清理，不重新启用离开的页面。

## 访客

从 `ModelDb.AllCharacters` 中抽取四个不同身份的可玩角色。这是游戏与框架维护的已加载角色列表，兼容原版和已启用 Mod；不扫描、加载或执行未启用 Mod 的 DLL。

读取各自的 `RestSiteAnimPath`。休息场景只在离树状态实例化，再以不含 Scripts、Signals、UseInstantiation 的标志复制美术节点；不运行原角色的休息点脚本，也不使用战斗逻辑或进度数据。播放可用的坐姿／休息循环，并随机起始时间。缺失素材、非兼容美术或初始化超时会跳过并换下一位。

四个分离的榻榻米区域各随机一个落点，前后排大小有区别；显示宽度限制 335，水平最小间距 350。按照实际 Spine bounds 等比适配，动画稳定后每约 0.12 秒校正脚底锚点，固定大小，不生成额外视口或动态纹理。亡灵契约师的奥斯提属于她原有的配套美术，不是第五个抽选身份。

全部随机使用 `System.Random.Shared`，不消耗正式游戏或联机的随机序列。每次重新进入都会重新抽选。

## 文件

| 用途 | 路径 |
| --- | --- |
| 白天敞门背景 | `NagatoSpire2/images/ui/backyard/nagato_backyard_day.png` |
| 后宅入口图标 | `NagatoSpire2/images/ui/backyard/nagato_backyard_icon.png` |
| 房间场景 | `NagatoSpire2/scenes/ui/nagato_backyard.tscn` |
| 入口场景 | `NagatoSpire2/scenes/ui/nagato_backyard_entrance.tscn` |
| 界面与访客 | `NagatoSpire2Code/Nodes/Ui/NNagatoBackyard*.cs` |
| 布局随机 | `NagatoSpire2Code/Nodes/Ui/NagatoBackyardLayout.cs` |
| 大厅与生命周期 | `NagatoSpire2Code/Patches/NagatoBackyardPatches.cs` |
| 中英日文 | `NagatoSpire2/localization/{zhs,eng,jpn}/main_menu_ui.json` 中的 `NAGATO_BACKYARD.*` |

原 `ink_stained_steel_sakura_rest_site.png` 和正式休息点场景未修改。入口图标保留透明原图，Godot 导入尺寸上限 256，避免按大原图占用运行显存。背景保留原始生成尺寸并等比铺满。

## 验证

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
