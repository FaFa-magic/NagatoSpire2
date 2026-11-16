# 长门专属战斗奖励界面

设置：长门设置 → 通用 → **启用长门专属战斗奖励界面**。默认开启，按本机档案保存（`settings.json` 中的 `CustomBattleRewards`）。更改后从下次打开的奖励页生效，关闭时直接使用原版。

参考 JanusSpire2：在官方 `NRewardsScreen` 完成 Ready 后挂载表现层，按实际奖励拥有者判断，而不是按房主或队伍中是否有长门判断。仅装饰长门的战斗终端奖励，不影响其他角色、非战斗奖励或临时奖励弹窗。原奖励节点、领取/跳过、继续按钮、原版快捷键与多人等待/同步保留；S 是演出装饰，不是新的评分或奖励规则。缺少关键资源或节点时保留原版。

## 美术

- 资源位于 `NagatoSpire2/images/ui/battle_rewards/`。默认装束和御狐的白装束使用夕照神社背景。其他换装使用《碧蓝航线》的原背景，奖励界面从左到右叠加由暗到透明的渐变，为奖励列表留出深色空间。朱漆金边继续按钮为 SVG，仍由官方按钮脚本驱动。
- 金色 S 徽记直接复用 JanusSpire2 的 `grade_s.png` 贴图。
- 默认及第 2–5 套静态立绘从 `D:/GitClone/AzurLane/data/painting/changmen*_tex` 按 OBJ/UV 重组，使用 Janus 的 `tools/Extract-BattleRewardsArt.cjs` 中的 `restore`。白装束直接使用本地 `changmen_h_tex/changmen_h.png`。
- 第六套“牵心结缘”使用 `spinepainting/changmen_6_res` 的原画骨骼与 4096×4096 图集，在 `normal` 动作 0.08 秒直接渲染以长门为中心的 2575×1880 静帧。原包图集为 ASTC 4×4，导出的 PNG 和 Godot 导入均为无损，导入无尺寸限制。奖励界面只读最终 PNG。若某一皮肤图缺失，使用默认静态图并避免显示不对应的皮肤名。
- 神社背景使用内置 imagegen 生成（未使用 CLI 或 API 后备），成品：`NagatoSpire2/images/ui/battle_rewards/sakura_victory_background.png`。提示词如下：

> Use case: stylized-concept. Asset type: a landscape 16:9 background texture for a Nagato/Sakura Empire victory reward screen in an anime card game. Scene: dignified Japanese shrine veranda overlooking a calm coastal bay at rose-gold dusk, a distant torii and soft cherry-blossom canopy, atmospheric painterly depth. Composition for a real overlay: left 52% very subdued dark plum/navy low contrast, no focal objects, for legible native reward controls; right side soft luminous cherry sky and warm wood/stone floor behind a separate static full-length portrait, with the center-right relatively quiet so her white and red silhouette reads clearly. Rich deep burgundy, dusty sakura pink, soft warm ivory glints; high-quality refined painted anime environment with selective detail, no busy particles, foreground mostly clear. No characters, no people, no text, no UI, no borders, no letters, no logos, no watermark. Edge-to-edge landscape background.

## 验证

- 生产 Release 构建通过，0 警告、0 错误；未自动部署。
- 隔离 Godot 4.5.1 运行官方奖励场景、实际游戏 DLL、RitsuLib 及生产控制器，**846 项断言通过**，导入和运行错误日志为空。七套皮肤 × 三语言（中、英、日）× 五种分辨率（1920×1080、1280×720、2560×1440、2560×1080、1280×1024）共 105 组。
- 验证实际 RitsuLib Ready 挂载、原生 Overlay/按钮位置补丁应用、档案设置本地文件持久化、老配置默认开启、关闭/非长门/非战斗/非终端/测试模式回退、缺关键节点回退、立绘匹配、皮肤名宽度、装饰不拦截输入、按钮重排、从其他 Overlay 返回不重播入场及领完奖励后不恢复已淡出的列表。
- 隔离测试跳过需要正式战斗和 Steam 云端的主体逻辑，未声称完成双端联机实测。截图奖励条目为示例，不是实际发放的奖励。
- 测试工程及日志：`D:/GitClone/.codex-build/nagato-battle-rewards-20261111/`；预览副本：`art_sources/ui/battle_rewards_20261111/`。生效需同步更新 DLL 和 PCK。

## 换装背景更新（2026-11-14）

背景文件以《碧蓝航线》换装配置里的 `bg` 字段为准，原始 PNG 与本地素材哈希一致。[换装配置表（游戏数据镜像）](https://raw.githubusercontent.com/AzurLaneTools/AzurLaneData/main/CN/ShareCfg/ship_skin_template.json)

| 皮肤 | 背景文件 |
| --- | --- |
| 神子的休憩 | `star_level_bg_111.png` |
| 御狐的辉振袖 | `star_level_bg_126.png` |
| 神子的闲暇一刻 | `star_level_bg_142.png` |
| 神子的华服 | `star_level_bg_155.png` |
| 牵心结缘 | `star_level_bg_152.png` |

Release 构建通过。隔离场景在 105 组皮肤、分辨率和语言组合下通过 1065 项断言，导入和运行错误日志为空。预览位于测试工程的 `skin-background-20261114-*.png`，截图使用示例奖励。隔离场景跳过依赖游戏主界面的快捷键注册。
