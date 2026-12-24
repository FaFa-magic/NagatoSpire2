# Nagato FMOD 音频

模组仅发布 `Nagato.bank` 与 `Nagato.guids.txt`，由 RitsuLib 延迟加载到游戏现有的 FMOD Studio 系统。Godot FMOD 插件和 Master bank 由游戏提供。

十二个语音事件路由到游戏的 `bus:/master/sfx`，GUID 为 `{31a6a70e-1f02-4134-9316-869034f110cd}`。Nagato bank 和事件使用独立的 GUID。

| 事件（`event:/sfx/nagato/`） | 音源 | 触发 |
| --- | --- | --- |
| attack | Nagato_attacksfx.mp3 | 攻击动画，每位玩家每回合仅第一次 |
| cast | Nagato_castsfx.mp3 | 施法动画 |
| death | Nagato_deathsfx.mp3 | 长门角色与第四幕长门战败 |
| character_select | Nagato_character_select.mp3 | 正常选角，替换旧语音；换肤不播放也不中断 |
| character_transition | Nagato_character_transition.mp3 | 开始游戏过渡，先停止选角语音 |
| combat_start | Nagato_opensfx.mp3 | RitsuLib CombatStartingEvent，一场战斗仅一次 |
| meta_veil | Nagato_meta_veil.mp3 | 镜海迷踪 |
| meta_retreat | Nagato_meta_retreat.mp3 | 绯樱离潮 |
| meta_twin_salvo | Nagato_meta_twin_salvo.mp3 | 双月齐射 |
| meta_breach | Nagato_meta_breach.mp3 | 破阵潮涌 |
| meta_breakwater | Nagato_meta_breakwater.mp3 | 月下潮 |
| meta_death | Nagato_meta_death.mp3 | 长门·META 战败 |

长门 META 每次行动开始时播放一次对应语音。五个事件共用 `nagato_meta_voice` 通道，新语音会替换尚未结束的上一句。

镜面海域的精英战和 Boss 战使用 `event:/music/nagato_mirror_sea`。音源 `Assets/Nagato_mirror_sea.wav` 来自 `bgm-theme-nagato-meta.b` 中的《御狐的军势》。FMOD 以流式播放整曲循环，事件增益为 -9.5 dB，路由到游戏的 `bus:/master/music`。战斗结束后由 `NRunMusicController` 恢复章节音乐。

选角播放使用 Janus 相同的 `UseVanillaRouting=false`、Screen scope、ReplaceExisting 通道及立即停止/释放。切换角色、出发、关闭选角或退出场景时清理；皮肤箭头只更新大厅角色与预览，不额外播放音频，也不截断当前语音。释放失败保留句柄等待重试。攻击限流只影响表现，不改战斗数据或联机校验。

## 重建

安装本机 FMOD Studio 2.03.14 后执行：

```powershell
./FMOD/build-bank.ps1
dotnet publish NagatoSpire2.csproj -c Release
```

脚本允许通过 `-FmodCli` 指定其他安装位置。`create-events.js` 仅供从空工程首次创建事件，已有工程不要重复执行。日常编辑 Assets/事件后重新构建即可。

FMOD/Build、Logs、缓存、temp 不纳入 Git；FMOD/Assets 和 Metadata 是重建所需源文件，应保留。Godot 发布仅包含运行资源，不包含原始 MP3、FMOD 工程、Master bank 或临时测试；Finalize-ModPack.ps1 同时移除会覆盖宿主的项目配置/全局 UID 注册表，并校验音频资源存在。

重建后检查 `Nagato.guids.txt`，应包含一个音频库、十二个语音事件和一个音乐事件。
