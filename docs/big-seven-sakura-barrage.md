# BIG SEVEN-樱弹幕

使用公开客户端配置还原发射参数，并从用户提供的本地AssetBundles提取原始纹理、网格、材质和粒子设置。原目录不修改。

- 技能：[11420](https://github.com/AzurLaneTools/AzurLaneLuaScripts/blob/main/CN/gamecfg/skill/skill_11420.lua)。满级武器编号67050。
- [武器配置](https://github.com/AzurLaneTools/AzurLaneData/blob/main/CN/sharecfgdata/weapon_property.json)：67050的弹幕编号为80143、80146、80152、80154，对应子弹19937、19937、19938、19938。
- [弹幕配置](https://github.com/AzurLaneTools/AzurLaneData/blob/main/CN/sharecfgdata/barrage_template.json)：小弹镜像角度±70°至±20°，步进5°，每发间隔0.02秒，每侧两轮；大弹延迟1.5秒，两轮间隔0.2秒，每侧每轮四发，偏移步进±3。
- [子弹配置](https://github.com/AzurLaneTools/AzurLaneData/blob/main/CN/sharecfgdata/bullet_template.json)：19937使用chuantoudan模型、速度5.5，先减速后带横向加速；19938使用kuashetuowei模型、速度12并加速。两种子弹原始pierce_count均为0。
- [原发射器](https://github.com/AzurLaneTools/AzurLaneLuaScripts/blob/main/CN/mod/battle/data/weapon/battlebulletemitter.lua)将primal_repeat和senior_repeat视为额外重复，因此一轮实际为44枚小弹与16枚大弹。
- [战斗配置](https://github.com/AzurLaneTools/AzurLaneLuaScripts/blob/main/CN/mod/battle/data/battleconfig.lua)、[速度公式](https://github.com/AzurLaneTools/AzurLaneLuaScripts/blob/main/CN/mod/battle/data/battleformulas.lua)、[子弹更新](https://github.com/AzurLaneTools/AzurLaneLuaScripts/blob/main/CN/mod/battle/data/bullet/battlebulletunit.lua)提供原始帧率、相机大小、速度和加速规则；[视图投影](https://github.com/AzurLaneTools/AzurLaneLuaScripts/blob/main/CN/mod/battle/data/battlevariable.lua)提供地面/高度投影关系。

运动按原版30帧更新，速度换算为每帧velocity×0.2，加速度按原始每帧数值累加；小弹在1秒附近从减速切换为前向、侧向加速，保留flip镜像规则。标准画面1920×1080、原相机半高20，每世界单位27像素；地面Z投影0.5、高度Y投影0.8660254，不再使用首版纵向0.13压缩和14000倍调速。法向/快速模式均保持该飞行速度，即时模式仍按官方设置跳过表现。

发射原点统一移至X=-540像素，再叠加原版大弹的offset_x=10、delta_offset_x=-3、delta_offset_z=±3。所有弹体及出生时的光晕轮廓均位于屏幕左侧外，不在角色处或屏幕内生成。只平移发射位置，不重新缩放弹种之间的偏移。技能11420使用TargetNil，因此不增加自动瞄准或追踪；两种弹体均是直射弹，不增加仅供跨射弹使用的randomOffsetX/Z随机落点。

大弹5点、小弹2点，按原版Unpowered伤害结算，命中首个可被命中的敌人后消失。不复制原游戏的装甲倍率、暴击或点燃。

初始遗物统计齐射自动打出的卡牌，每个原生打出流程只计一次，额外重复打出不增加计数。跨回合保留余数，每场战斗重新计数。先古遗物暂时保持原效果。

碰撞箱由遗物拥有者采样为1920×1080标准坐标并量化至0.01像素。拥有者以固定步长轨迹和线段扫掠检测生成候选命中计划，将目标身份、命中时间及坐标连同碰撞箱通过原版PlayerChoiceSynchronizer同步，回放消费同一份选择记录。各端直接消费同一份命中计划，浮点计算、窗口大小和Godot帧率均不决定伤害目标。前方敌人已经死亡时，子弹可继续命中后方敌人；本轮使用发射时的碰撞箱快照，不实时追踪后续位移或新增敌人。

命中计划是无交互的同步数据，直接保留当前结算流程并等待远端数据，不调用SignalPlayerChoiceBegun/Ended。原版AfterFlush传入的是CombatPlayPhaseOnly的HookPlayerChoiceContext，回合结束时玩家队列已暂停，此时申请选择会生成无法运行的新动作，导致创建特效前死锁。弹幕本身仍由齐射逐层await，计数在进入弹幕前归零，结束飞行和伤害结算后才继续下一张牌。

## 本地原始美术

- 输入：`C:/Users/15832/Documents/MuMu共享文件夹/AssetBundles`。
- 解包目录：`D:/GitClone/AssetStudio2/NagatoBarrage/resolved`，保留两个预制体及其实际依赖的JSON、PNG和来源映射。
- 模组运行纹理：`NagatoSpire2/images/vfx/sakura_barrage/`，均为直接提取、未重画或缩放的PNG。

| 运行文件 | 原始资源 | 用途 |
| --- | --- | --- |
| chuantoudan.png | path_00268 | 小弹8×1.2世界单位网格；网格原UV与材质负U平铺抵消后按正向绘制 |
| kuashetuowei.png | bullet_UK | 120×40精灵，100 pixels/unit，原缩放7.5850897×9.752268 |
| glow.png | glow_00175 | 原光晕纹理，发射频率4次/秒及原渐变、大小曲线 |
| rocket_tail.png | rocketTail | 大弹0.4秒拖尾、1.2宽度及原宽度/颜色渐变 |
| smoke.png | yanhuo_00002 | 大弹烟迹，25次/秒、0.5秒寿命、2世界单位大小 |

已删除手绘圆弹、矩形拖尾和自定义樱色命中火花。Godot中按原始纹理、加法材质、投影、几何大小、粒子频率和曲线重建表现，不运行Unity渲染器；尚未与原游戏实机录像逐帧比对，不将跨引擎渲染结果表述为逐像素完全一致。

为避免逐弹叠加原版0.2秒停顿，普通Prefix仅在AsyncLocal弹幕伤害作用域中跳过CustomScaledWait(0.1, 0.2)。不跳过显式ignoreCombatEnd等待，不改全局速度或玩家设置，不改伤害钩子。动画按同步命中时间推进，在结算额外钩子时停在当前时间点。

验证：弹幕62项、弹幕命令流程13项断言通过。生产弹幕相关文件已单独引用当前游戏DLL编译通过，0警告0错误。隔离Godot项目使用生产特效代码及原始纹理渲染六个时间点，出生帧和0.35秒画面仍为空，后续从左侧进入。尚未完成游戏内和双端联机实测。

2026-11-01：游戏已恢复至v0.111.0（release_info.json提交41cef1ea），全项目Debug与Release均编译通过，0警告0错误。弹幕伤害使用该版本的CreatureCmd.Damage(context, target, amount, props, dealer)重载。

运行时补丁检查使用当前实际游戏DLL、RitsuLib 0.6.7和Godot 4.5.1：67个目标均成功解析并实际安装；地图、装填、覆甲、钻石等使用的反射绑定也通过检查。明镜止水原先只识别RitsuLib改写后的手牌上限调用，现同时识别原版CardPile.MaxCardsInHand与RitsuLib的Calculate调用，已分别验证原版IL、RitsuLib改写后的IL，以及两种安装组合；未增加Transpiler。弹幕、命令流程、装填及骤袭回归共236项断言通过。

游戏部署的RitsuLib compat/0.111.0运行库与NuGet引用的运行库SHA256一致。独立编辑器的商人脚本类型加载错误已通过诊断构建定位为缺少宿主依赖声明；补齐依赖后该错误消失。能量容器在只读挂载原版PCK并注册宿主与模组脚本的隔离Godot环境中，通过_particles导出字段写入、SetEmitting及Restart检查，无运行错误。未改变正式构建的宿主DLL打包策略或粒子逻辑。尚未完成宿主游戏内战斗和双端联机实测。
