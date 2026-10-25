# 选角钻石显示与每日挑战调研

## 后续决定

每日挑战及自定义模式不显示钻石数量，包括其准备界面和局内顶部栏；正常保存的长门游戏仍结算、保存并同步 BOSS 钻石奖励。没有为它们另建钱包或重复奖励逻辑。顶部计数隐藏之前仍会调用钱包更新，隐藏不影响重试和同步。

普通、每日、自定义模式的单人／多人切换恢复检查已补全，最新共 243 项原生检查通过。具体恢复流程与异常边界见 [长门钻石钱包](nagato-diamonds-20261025.md)。下文保留首次调研记录。

## 本次修改

普通单人及多人选角共用 `NCharacterSelectScreen.SelectCharacter`。沿用已有选角 Postfix，在 `InfoPanel/VBoxContainer/HpGoldSpacer/HpGold` 中紧接 `Gold` 添加钻石计数，不新增 Harmony 补丁或 Transpiler。

- 长门及其皮肤显示当前本地档案的余额；其他角色、随机角色和锁定角色不显示。
- 直接读取个人档案钱包，不依赖尚未开始的 `RunState` 或 `Player`，也不读取房主钱包。
- 图标尺寸、缩放、字号、字体、阴影及轮廓沿用该界面金币配置。钻石数值使用粉色，悬浮说明与局内共用。
- 重复选角不会重复创建计数；选角时立即刷新，显示期间每秒校准，切换档案立即刷新。无法读取的钱包显示 `—`，不伪装为零。
- 此面板只展示本机当前选中的角色资料，不是远端玩家资产列表，无须新增同步报文。局内钱包同步保持原实现。

涉及文件：

- `NagatoSpire2Code/Nodes/Ui/NNagatoCharacterSelectDiamondCounter.cs`：选角计数与刷新。
- `NagatoSpire2Code/Nodes/Ui/NNagatoDiamondDisplay.cs`：选角和局内共用显示样式、悬浮说明。
- `NagatoSpire2Code/Nodes/Ui/NNagatoDiamondCounter.cs`：保留局内余额与同步更新，复用共用显示层。
- `NagatoSpire2Code/Currency/NagatoDiamonds.cs`：新增档案余额读取入口。
- `NagatoSpire2Code/Patches/NagatoSkinSelectPatches.cs`：已有选角 Postfix 调用显示更新。

## 每日挑战结论

可以适配。本次没有修改每日挑战的角色生成、界面、奖励、排行或存档逻辑。以下基于当前官方代码、RitsuLib 0.6.7 及已安装游戏程序集核对，并非完整每日挑战实机验收。

### 角色与界面

`NDailyRunScreen.SetupLobbyParams` 按日期和人数的确定性随机序列从 `ModelDb.AllCharacters` 选择角色；已安装程序集的 IL 也确认调用此入口。RitsuLib 的 `AllCharactersPatch` 追加模组角色，长门的 `NagatoSkinEnumerationPatch` 排除附属皮肤身份、保留默认长门，因此每日模式具备选到长门的条件。

同一日期的角色结果取决于完整角色列表及顺序。多人必须使用一致的模组与版本；不能因为钱包功能适配而假定增加模组后的每日内容仍与原版一致。

每日准备界面使用独立的 `NDailyRunCharacterContainer.Fill`，不是普通选角面板。它只布置头像、角色名、玩家名、进阶及准备标记，没有金币行。因此本次普通选角计数不会出现在每日界面。以后若添加，需要在此容器中单独布置，同时覆盖调用相同容器的 `NDailyRunLoadScreen.InitializeDisplay`。

### 钱包、存档与联机

`NDailyRunScreen.StartNewSingleplayerRun` 和 `StartNewMultiplayerRun` 都使用 `shouldSave: true`，并传入每日时间。RitsuLib 的 RunSavedData 大厅构造补丁覆盖带每日时间的构造重载，`RunStartedEvent` / `RunLoadedEvent` 也会携带每日标记。

现有 `NagatoDiamonds` 没有排除 `GameMode.Daily`：只要是保存的正常游戏、玩家为长门，便可复用档案钱包、BOSS 胜利结算、局内顶部显示、保存与同步。已在隔离环境验证每日模式创建、BOSS 奖励、重复回调去重、重新载入及与标准模式共用余额。这不等于已经完成真实每日多人大厅到结算的完整联机测试。

### 正式扩展前的边界

- 现行交易编号按“独立游戏局＋BOSS 战斗＋玩家”去重，而非“日期＋BOSS”。同一天重新开一局每日挑战，依照现有规则可以再次获得奖励；若要限制每日领取次数，需要另加规则，不能以现有读档去重代替。
- 官方 `RunManager` 在有 `DailyTime` 时调用 `DailyRunUtility.UploadScore`；排行编号主要由日期、人数及发布分支决定。钱包不会改变官方分数公式，但不能据此保证模组扩展后的挑战与原版排行榜公平隔离。
- 原有第四幕接入也没有单独排除每日模式；未来若要完整适配每日，需一并确认是否保留第四幕，以及排行榜口径。本次未改动该行为。

## 验证

- 模组 Release 编译通过：零警告、零错误。
- 5,243 项账本与复制检查通过。
- 108 项隔离原生检查通过，其中本次新增 42 项选角 UI / 档案切换检查和 6 项每日兼容性检查。
- 使用实际游戏程序集与 Godot 节点；多人 UI 检查使用模拟传输，不是两个真实游戏客户端。测试存档仅位于工作区 `.codex-build/nagato-diamonds-20261025/`。
- 未覆盖游戏安装目录，未重新导出 PCK。选角新增的两个节点仅由代码创建，没有新增图片或场景依赖。
