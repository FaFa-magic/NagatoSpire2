# 后续敌人用 Spine 模型（2026-11-01）

仅准备用户指定的十个基础模型，没有注册敌人、改变战斗或替换长门现有模型，也未混入换装资源。

## 角色与目录

项目根下的资源目录：`NagatoSpire2/animations/enemies/<资源名>/`。

| 角色 | 资源名 | 动画数 |
| --- | --- | ---: |
| 长门 META | changmen_alter | 21 |
| 江风 META | jiangfeng_alter | 20 |
| 夕立 META | xili_alter | 20 |
| 苍龙 META | canglong_alter | 20 |
| 飞龙 META | feilong_alter | 24 |
| 大凤 META | dafeng_alter | 20 |
| 雷 | lei | 20 |
| 电 | dian | 20 |
| 江风 | jiangfeng | 20 |
| 陆奥 | luao | 21 |

合计 **206 段动画**。每个目录包括：

- `<资源名>.skel`：转换后的 Spine **4.2.43** 二进制骨骼。
- `<资源名>.atlas`、对应 PNG：原始导出图集与贴图，未缩放、未重绘。
- `<资源名>.spskel`、`<资源名>.spatlas`：与项目现有长门模型一致的 Spine-Godot 原生资源包装。
- `<资源名>_spine.tres`：可直接给 `SpineSprite.skeleton_data_res` 使用的资源，引用路径已配好。
- PNG 导入设置、Spine 资源 UID：原生引擎导入生成。

例如：`res://NagatoSpire2/animations/enemies/changmen_alter/changmen_alter_spine.tres`。

均包含 `normal`、`attack`、`skill`、`dead`、`move` 等原生动作；完整动作名单及哈希见同目录文档旁的 `enemy-spine-candidates-20261101.json`。使用时仍应等待 Spine 初始化完成，再播放动画。

## 保留的原始文件和转换中间件

1. 资源包原件只读，位于 `C:/Users/15832/Documents/MuMu共享文件夹/AssetBundles/char/<资源名>`。
2. AssetStudio2 完整导出：`D:/GitClone/AssetStudio2/extracted_enemy_spines_20261101/<资源名>/`，保留 TextAsset、Texture2D、MonoBehaviour、Material。
3. 转换器的规范化输入：`D:/GitClone/SpineSkeletonDataConverter-main/data/nagato_enemy_candidates_20261101/source/<资源名>/`，包括原始 `.skel/.atlas/.png` 和诊断 JSON。
4. 转换输出：同一批目录下的 `4.2.43/<资源名>/`，保留转换后骨骼、图集、贴图和诊断 JSON；根目录 `manifest.json` 记录来源、原始/转换版本、动画、骨骼数及 SHA-256。

这里导出的是游戏中的骨骼、图集、贴图，而非无法从资源包还原的原作者 `.spine` 编辑工程。

## 转换和验证

- 使用 `AssetStudio.CLI.exe --game Normal --group_assets ByType` 解包，使用项目指定的 `SpineSkeletonDataConverter-main/build-mingw/SpineSkeletonDataConverter.exe` 转换。
- 十个输入版本均为 **3.8.99**，目标均为 **4.2.43**。转换器实际转换骨骼/曲线格式，不是只修改版本字符串；未使用 `--remove-curve` 删除曲线。
- 输出二进制重新解析为 JSON，核对目标版本、全部动画名称、骨骼数、插槽数；图集、贴图保持原文件。
- 苍龙 META 的 `hand_R2` 网格源凸包长度声明为 6，实际为 7。转换器按实际网格写为 7，未改顶点或重绘贴图；原始资源仍完整保留。
- 隔离 Godot 4.5.1 工程使用当前游戏自带的 Spine GDExtension，加载十个项目 `.tres`，逐段播放 206 个动作并抽查 0%、25%、50%、90% 时刻的姿态边界；核对时长（诊断 JSON 两位小数精度范围内），检查正常待机可见、渲染总览。
- 最终 **1277 项原生运行库检查通过**，导入与运行错误日志均为空。项目中共 10 个目录、90 个资源/导入文件，约 12.85 MiB；原图与骨骼包装副本已校验哈希。
- 这验证资源与运行库的兼容性，不等同于已制作十种敌人的战斗场景、动画状态机或战斗逻辑。

验证工程和日志：`D:/GitClone/.codex-build/nagato-enemy-spines-20261101/`。
总览副本：`art_sources/enemies/spine_candidates_20261101/enemy-models-preview.png`。

可复用导入脚本：`tools/Import-AzurLaneEnemySpines.ps1`。已有目标目录会拒绝覆盖，重新导入前应检查并另选新目录，不能直接覆盖后续编辑过的模型。
