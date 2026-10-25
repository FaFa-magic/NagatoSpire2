# 第四幕神树战斗背景与二阶段定向雷光

后续已重绘为砖石台地并修改天空雷光，最新素材、站位与参数见 `sakura-terrace-lightning-20261023.md`。本文为初版背景记录。

## 已完成

- 第四幕 `InkStainedSteelSakura` 的两场精英（`KnightsElite`、`MechaKnightElite`）改用原有 `images/background/sakura_tree.png`，未重绘或覆盖原图。
- `NagatoBossEncounter` 明确关闭继承章节背景，使用独立的战损神树场景；两个 Boss 阶段共用同一背景，第二阶段叠加现有神威天气。
- 战损图保留原构图的神树、中央空结界、灯笼及水面；移除结界中的长门，加入断木、断裂栏杆、破灯、焦痕、多处火光及火光水面倒影。
- 第二阶段不画闪电形状。雨幕、暗幕与来自画外左上方的电光合并在同一张 shader 矩形中。首次电光约 2.8 秒，随后间隔 5.5–9 秒。最新修订中每次持续 1.6 秒，峰值撤去暗幕、恢复全场原有亮度，不再添加蓝白亮幕；详见 `nagato-kamui-black-aura-20261023.md`。
- 未修改 Boss 伤害、生命、复活或招式。未修改原版精英模型、其他章节或全局光照。

## 资源与场景

- 新图片：`NagatoSpire2/images/background/sakura_tree_battle_scarred.png`，1920×1080。
- 精英场景：`NagatoSpire2/scenes/backgrounds/ink_stained_steel_sakura/sakura_tree_background.tscn`。
- Boss 场景：`NagatoSpire2/scenes/backgrounds/ink_stained_steel_sakura/sakura_tree_battle_scarred_background.tscn`。
- 专属图层目录：`NagatoSpire2/scenes/backgrounds/ink_stained_steel_sakura/layers/`，只有 `sakura_fg_empty.tscn`。必须同时替换章节主场景和图层目录，否则会把 Glory 的原版背景层画到神树上。
- 两个场景均使用官方 `NCombatBackground`，不更改官方脚本。精英图像矩形 2560×1440，为其原有 0.87/0.90 镜头缩放和向下 50 的偏移预留出血；Boss 为 2048×1152，保留少量震屏余量。背景均忽略鼠标输入。

## 图片生成与母图

使用内置 `image_gen` 进行单图编辑。输入为原有 `sakura_tree.png`。母图 1672×941，保存于 `art_sources/backgrounds/act4_sakura_20261022/sakura_tree_battle_scarred_master.png`；游戏图片为机械双三次重采样至 1920×1080，未用代码补绘。母图目录设置 `.gdignore`，不进入资源包。

## 验证

- Release 全量编译：0 警告、0 错误。关闭本模组和 RitsuLib 两种自动部署，没有导出到游戏安装目录。
- 主项目资源导入退出码 0；既有商人类型加载、能量盘 `_particles` 和角色选择 UID 提示仍在，未扩大范围修改。这些错误未出现在本次独立背景工程中。
- 独立 Godot 图形渲染共 106 项检查通过，其中包括 70 帧连续雨幕/雷光截图；渲染日志无错误。
- 独立工程使用未修改的官方 `NCombatBackground.cs`、生产背景 `.tscn`、天气 C# 和 shader。仅资源缓存与 `BackgroundAssets` 数据容器使用测试适配器，不是完整游戏战斗。
- 验证了两种精英镜头的画面覆盖、正确图像和空前景绑定、无 Glory 图层、单矩形无闪电线段、天气淡入/淡出、缩放、鼠标穿透、顶部 HUD 像素一致及结束后亮度恢复。
- 此版初始灰色基准的方向性增益为左上 0.235、右下 0.085。最新修订改为峰值全场恢复原亮度，仅进入/退出保留左上方向性；本段历史指标与旧 GIF 不代表最新效果。
- 工程及日志：`D:/GitClone/.codex-build/nagato-act4-backgrounds-20261022/`。预览保存于 `art_sources/backgrounds/act4_sakura_20261022/`。
- 尚未进行完整游戏内第四幕实战验证。游戏生效需包含本次代码的 DLL 和新资源的 PCK。

安全编译命令：

```powershell
dotnet build NagatoSpire2.csproj -t:Rebuild -c Release -p:AutoSteamPath=D:/STEAM/steamapps -p:RitsuLibAutoCopy=false -p:IsInnerGodotExport=true -p:UseSharedCompilation=false -v:minimal
```

## 完整生图 prompt

```text
Use case: precise-object-edit
Asset type: finished 16:9 painted anime game combat background, high-definition 1920x1080 or larger at the same exact 16:9 ratio.
Input image 1: edit target and exact composition/style anchor (sacred sakura tree sanctuary).
Primary request: redraw this SAME sanctuary after a devastating battle. Nagato has LEFT the central oval magical barrier. The oval barrier/cavity in the trunk is completely EMPTY: only a dim broken blue rim and dark hollow interior, no person, silhouette, statue, face, body, ghost, or human reflection anywhere in the image.
Composition invariants: preserve the centered monumental sakura tree, root proportions, central oval hollow, the shrine lantern positions, peripheral torii and railings, shallow flooded foreground, wide horizontal camera viewpoint. Keep the scenery recognizable as precisely this place. Maintain open low foreground on left and right for separate in-game combat actors; background ONLY, no characters or UI.
Battle damage: scattered orange fires burning around multiple parts of the roots and shrine perimeter; broken lanterns, splintered railings, fallen branches, torn ropes/shide and charred wooden debris strewn through the flooded shrine. Several subtle rising smoke plumes, scorched bark and wounded branches. Sacred tree still standing with recognizable remaining pink blossom canopy, now battered. Water reflects restrained ember orange and cool blue. Damage must feel convincing and distributed, not a neat pristine shrine and not one giant wall of fire. Retain rich readable textured water rather than flat darkness.
Lighting/mood: aftermath of war, solemn threatening overcast dusk; muted storm-ready cool blues and gray-violet with small warm fires. Subtle cool light enters from OUTSIDE the upper LEFT of the canvas, lighting left-facing tree and rubble planes. Moderate readable exposure suitable for gameplay: details remain visible when a dynamic storm darkens it further. No bright sunlight shafts.
Style: faithful to reference premium Japanese anime environmental painting, precise refined tree bark and shrine architecture, beautiful painterly atmosphere, polished high resolution, controlled brushwork.
Constraints: full opaque background with no border; no text, captions or watermarks; NO visible lightning bolts, NO painted rain streaks or bright flash, because rain and directional lightning illumination are added dynamically by Godot in second phase. Do not change composition into a close-up, do not add people or new buildings.
```
