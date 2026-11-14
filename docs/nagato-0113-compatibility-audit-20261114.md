# 长门 0.113.0 兼容性审计

比对本地 0.111.0 官方源码、0.113.0 游戏程序集反编译源码（`16ac0fe3`）和 RitsuLib 0.6.12 源码。以当前工作树的运行时代码为准，检查初始化注册、章节与存档、角色与界面、战斗与卡牌、联机消息、资源和构建产物。弃用代码仅用于核对旧档中的模型 ID。此次只新增审计文档。

## 优先处理

| 优先级 | 发现 | 建议 |
| --- | --- | --- |
| 高 | **闪电战可以进入不兼容的第四幕。** 原生大厅仍把通常的三幕交给闪电战入口。第四幕开关默认启用，`EnsureAct` 只检查三幕、队伍长门和同步开关。进入新幕时官方强制生成 `BlitzActMap`，随后自动进入 `Ancient` 起点。长门构造的第四幕房间表没有 Ancient，`PullAncient()` 读取该字段会抛异常。此路径由源码确认。 | 在新局章节生成处排除 `GameMode.Blitz`，以现有房主同步数据为准并保持已有存档的路线。已有闪电战四幕档如实际存在，需要单独迁移。开启完整第四幕适配还需要定义先古、普通战斗、闪电战奖励和继续按钮流程。 |
| 高 | **自定义模式局内钻石显示回归。** 0.111 的 `GameMode.Custom` 被移除。0.113 的普通自定义局以及从 v20 迁入 v21 的旧自定义档都是 `Standard + IsCustomGame`。现有顶部栏只判断 `Standard`，会显示钻石。由源码确认。 | 显示条件加 `!run.IsCustomGame`。保持 `NagatoDiamonds.Update` 在可见性判断前运行，保留每日和自定义实际发钻、失败重试、按档案入账。 |
| 高 | **Dread 会进缺少 Dominion 的第四幕。** 模式初始化仍接受三幕列表。原生 `DreadRunModel` 进入后续幕时发进阶之灾，并从第二 Boss 或第一 Boss 读取 Dominion。神子遭遇继承默认的 `GetDominion() => null`，官方会记录错误，第四幕无法具备 Dread 的压制效果。按源码可达，尚未实跑。 | 新局先明确这个模式的纳入策略。保留官方 Dread 路线可在同一入口排除该模式。若要支持第四幕，用原生 `GetDominion()` 定义专属规则，并验证胜利连胜、重连恢复及 Boss 房解除效果。 |
| 中 | **四幕 Boss 的阶段击破会被当作斩杀。** 炮术炼成和旗舰号令在 `AfterDamageGiven` 读 `WasTargetKilled`，该钩子早于 `Kill`。长门神子一阶段没有禁止 Fatal 的能力，原实现会在该场景计入斩杀。此风险在旧版也存在。 | 炮术炼成可使用 0.113 的 `AfterDeath(..., CardModel? source, ...)` 判断实际来源与死亡结果。旗舰号令还要保留伤害者／宠物归属，可记录候选斩杀者并在死亡确认时兑现。官方保留尸体的阶段死亡仍可能传 `wasRemovalPrevented: false`，需要单独区分确认死亡和阶段转换。 |
| 中 | **四幕胜利记录会进入原版三幕解锁分支。** 官方 `ObtainCharUnlockEpoch` 对第 4 幕输出两条错误，既有隔离日志已复现，之后仍进入奖励界面。0.111 的同段也有该限制。 | 只对长门第四幕跳过无对应 Epoch 的解锁步骤，保留遭遇、敌人统计、结算和奖励。 |
| 中 | **第三幕两场 Boss 上的附加奖励会被清空。** 当前 `GenerateForRoomEnd` Prefix 使用空奖励集，执行修改钩子后又调用 `Clear`，连旗舰号令、花开另处、长门神敕等显式战斗奖励也无法在该奖励集出现。 | 明确第三幕无掉落是否也包括玩家主动取得的附加奖励。若只禁默认掉落，可改用官方默认奖励替换钩子，保持官方奖励时序。 |
| 中 | **多人抉择原界面缺少掉线收尾。** 固定名单包含开始时所有存活玩家，只有每人至少一票才能完成。普通屏幕退出有取消令牌，当前投票逻辑没有监听远端离开，也没有快照恢复流程。默认远端掉线事件只清原版输入状态。 | 给进行中的投票定义离开和重连规则，并由同一个裁决端发布最终投票。保留修订号、同步最终结果、平票一次 RNG 的语义。现有测试用了确定性选牌器，这一生产分支需双客户端验证。 |

对应入口见 [第四幕追加](../NagatoSpire2Code/Acts/InkStainedSteelSakuraRun.cs)、[第四幕遭遇](../NagatoSpire2Code/Encounters/NagatoBossEncounter.cs)、[钻石顶部栏](../NagatoSpire2Code/Nodes/Ui/NNagatoDiamondCounter.cs)、[第三幕奖励接管](../NagatoSpire2Code/Patches/InkStainedSteelSakuraPatches.cs)、[多人抉择](../NagatoSpire2Code/Commands/NagatoFleetVoteCmd.cs)。

## 已完成的 0.113 API 适配

| 系统 | 0.111 到 0.113 的变化 | 当前长门实现 |
| --- | --- | --- |
| 排序、集体投票 | 单一选牌器入口变为局内按玩家种下的 `CardSelectorStack`，本机选择与确定性选择分离。回合结束撤销改用 `TryUndoReadyToEndTurn`。 | 布局和集体投票已更新。真实投票的 UI、同步和连接生命周期要单独验证。 |
| 角色界面与地图 | 普通选角回调改为接收按钮，Boss 地图节点工厂增加遭遇和局状态参数。 | 已按新签名访问角色和地图上下文，替代旧的 Boss 地图私有字段读取。角色短名三语已补。 |
| Boss 阶段 | `AfterDeath` 增加来源卡参数。 | 两阶段 Boss 已采用新签名，隔离战斗验证了首次击破保留怪物，随后恢复第二阶段血量。 |
| 动画与继续按钮 | `AwaitFinished` 返回 `TweenOutcome`。末尾奖励继续从单一 async 入口变为同步分发加异步实现，闪电战有自己的继续分支。 | 平票动画已判断结束状态。奖励演出沿用原按钮和奖励确认，未替换原版继续流程。 |
| 寄宿钩子 | 0.113 接入原生 `RunModel`。RitsuLib 在该分支用它实现 `HookedSingletonModel`，旧的 `HookType` 不再限定分发。 | 现有寄宿钩子已注册为局内模型，无需再实现一套全局钩子。迁移新增钩子时仍应保留角色、牌堆和战斗条件。 |

## 可用的原版和 RitsuLib 接口

| 功能 | 可以复用的实现 | 迁移条件 |
| --- | --- | --- |
| 第四幕房间表 | 0.113 `ActModel.SetRooms(RoomSet)`。构造 Boss 和精英列表后一次设入 mutable act。 | 该方法的官方注释说明最初服务于测试。它仍比直接写 `_rooms` 集中。保持 Boss、精英顺序和访问计数。不要把 `GenerateRooms(runState)` 直接套给固定路线，它会额外生成房间、先古并消耗随机序列。 |
| 四幕地图读档标记 | 在 RitsuLib 注册的局内模型中用原生 `ModifyGeneratedMapLate` 标记固定节点。这个虚方法在 0.111 已有，0.113 的局内模型让接入更直接。 | 原 Prefix 在任何其他 late hook 前执行，换成虚钩子后按监听器顺序执行。验证地图改造道具和其他模块看到的 `CanBeModified` 顺序。读档时保留地图对象和拓扑。 |
| 第三幕默认掉落 | 0.113 `TryReplaceDefaultRoomRewards`，官方 `BlitzRunModel` 已使用。空列表能抑制默认奖励，跳过奖励生成对随机数和掉落池的消费，保留 `ExtraRewards` 和常规奖励钩子。 | 同一房间多个替换者时官方记录冲突并保留第一个。回归两场 Boss 的继续按钮、空奖励、附加奖励和多人同步。 |
| Boss 顶栏与提示 | RitsuLib 0.6.12 把 `ImageHelper.GetRoomIconPath` 和 Outline 接到遭遇的 `RunHistoryIconPath`。长门 Boss 已填入这两项。游戏顶部用相同路径并使用 `EncounterModel.Title`。 | 先验证撤下专用顶栏 Boss 和当前房间图标补丁后，三语提示、图标及第二 Boss 到第四幕均正常。长门存在两套重复的 Boss 标题键，可在确认显示一致后统一到遭遇本地化。地图墨画 shader 和节点位置仍由模组处理。 |
| 地图底三段 | RitsuLib `ActAssetProfile.MapTopBgPath/MapMidBgPath/MapBotBgPath` 已接官方路径。 | 当前三个区域是同一卷轴的 `AtlasTexture` 切片，0.113 官方读取为 `CompressedTexture2D`。换成三张实际导入的裁片再移除三个 getter 补丁，或保留现有加载。直接把 `.tres` 填进路径有类型风险。 |
| 已知抽牌堆的转化 | RitsuLib `GetCardTransformRegistry` 提供原牌、最终替换牌、原牌堆及索引。0.113 新增的 `TransformIntoAfterPlay` 也经过官方 `CardCmd.Transform`。 | 现有逻辑在原牌离堆前判断是否已知。Ritsu 回调发生于原牌移除之后，直接把现有方法移过去会丢失记录。要保留变牌前的“已知”标记，验证同堆批量改变、未知牌、失败变牌及洗牌期间不泄露信息，再移除 `GetReplacement` Postfix。 |
| 派生伤害 | 0.113 `CreatureCmd.Damage(..., ModifyDamageHookType.Cap)` 可以用已结算的伤害值继续走原生上限、格挡和生命扣减。 | 诱爆用 `TotalDamage × 50%/75%` 二次进入普通伤害流程。神谕和装甲优势会修正 `Unpowered` 伤害，神谕翻倍可重复计入。若效果按已结算伤害的百分比，用 `Cap` 明确语义。交叉火力的固定 2 点要单独确定是否受全局加成。 |
| 跨异步战斗检查 | 0.113 `CombatManager.CurrentCombatId`、`IsCurrentLiveCombat` 和 `ShouldSkipCombatEffect` 可帮助延时弹幕、远端选牌回包和长时间演出校验发起的战斗是否仍有效。 | 在开始异步工作前捕获身份。保留每段击中的玩家及目标有效性检查，勿改变弹幕同步命中顺序。官方 `DamageTargetData` 和 `SkipHurtAnim` 管命中特效与受击动画，`CreatureCmd.Damage` 仍有固定等待，现有弹幕等待补丁不能直接由这些字段替代。 |
| 专属场景挂载 | RitsuLib `RegisterReadyChild` 可把纯节点挂载从局部 `_Ready` 补丁移到声明式注册。钻石与战斗结果已采用。 | 装填面板依赖原版 OrbManager 内部字段初始化，迁移前核对挂载时点。长门或需要装填才改变布局的判定和非长门原样回退都要保留。 |

### 建议保留的边界

- **第四幕追加、房间与读档。** RitsuLib `RegisterActEnterForce` 只替换已经存在的章节槽位。把长门第四幕加入原版随机章节列表会改变所有角色的路线。继续使用保存过的章节列表及房主开关，保留 Queen 占位遭遇迁移、空房间列表补齐、第四幕联机缩放、休息姿势和藏宝房处理。原生网络序列化仍直接写入房间列表。直接改全局的 `CurrentActIndex` 会影响地图和结算，当前火堆补丁的局部作用域应保留。每日挑战沿用既有规则时，额外楼层和 Boss 会进入原版排行榜计分，需要明确是否接受第四幕纳入每日局。
- **封印、齐射与寄宿。** 继续使用原生 `CardPileCmd`、`AfterFlush`、`CardCmd.AutoPlay` 和 RitsuLib 自定义牌堆、能力组件。RitsuLib 的 `CardDrawnEvent` 没有可延续的 `PlayerChoiceContext`，现有监听是通知，不能等价接管封印在抽到钩子之后的异步打出。0.113 的 `TransformIntoAfterPlay` 在 `OnPlayWrapper` 内完成，`AfterCardPlayedLate` 不能直接替代包装完成后再装填的语义。图鉴球仍由 `TryCreateOrbSprite` 与 `RunWhenSpineReady` 保护。RitsuLib 的通用 Orb 场景工厂有提前读取 Spine 状态的分支，保留六球工厂和随机池隔离。
- **骤袭、回天、覆甲和白光。** 骤袭仍使用卡牌自己的抽到钩子与模型保存计数。官方 `Guilty` 可复用牌组实例计数和 `RemoveFromDeck` 的模式，不能替代斩杀延寿规则。御守需要成功移除之后结算，Ritsu 的 `BeforeCardRemoved` 不等价。两版 `PlatingPower` 的回合起末逻辑一致，覆甲触发后减层、临时覆甲扣减和敏捷加成仍需要模组逻辑。原版 `ExtraReplayThisTurn` 是逐牌字段，白光的玩家级规则还要覆盖之后生成或转化的牌，保留现有次数钩子。
- **伤害转移、结算与地图 UI。** 两版 `AfterDamageGiven` 的传入目标都是实际 `DamageResult.Receiver`。0.113 新增 Wuppy 的格挡前代伤，因此多一个目标或分段；无需全局替换为 `OriginalTarget`。依赖伤害接收者的能力应验证宠物代伤和过量伤害。原版结果界面负责确认奖励及下一房间，新版的 `Proceed` 会处理闪电战自动前进，当前长门界面只应继续装饰原版。新 `MapChanged` 适合做数据刷新，不能替代地图标记的局部坐标纠正。
- **手工抉择和排序。** 现已接新版 `CardSelectorStack.GetSelector(player)` 与 `LocalSelector`。前者按玩家在各端确定性运行，后者只本机选后走原版选择消息。继续使用 `PlayerChoiceSynchronizer` 记最终选择，顺序、改票和同票动画仍由专属界面完成。验证 Vakuu 只为部分玩家提供临时 selector，以及施牌人不是房主时的混合分支。不要用地图投票取代战斗投票。
- **档案钱袋。** RitsuLib Secondary Resources 存的是随局资源，并不提供跨局个人档案交易账本。继续使用已有档案钱包、局内 RunSavedData、房主奖励清单和入账去重。官方 `AfterCombatVictory` 在标记预结算和写档之前发生，适合保留钻石结算入口。存档恢复时钱包要读本地最新余额；局内缓存不能覆盖后来单人游戏获得的钻石。
- **皮肤和多人角色。** 正常选角仍使用 `NCharacterSelectScreen`，玩家皮肤身份和 `ShortTitle` 已验证，中文、英文、日文各 7 项。Dread、闪电战、自定义的选角由各自屏幕实现，可使用默认长门，普通选角的皮肤和庭院面板尚未接入这些入口。Dread 的原版解锁检查依据 `ModelDb.AllCharacters`，长门在该列表中意味着装模组后也要求长门达到进阶 10，解锁后则参与角色轮换。若将皮肤带入 Dread 轮换，`GetRotatingCharacterIdForStreak` 按同一列表的 ID 查找，非主皮肤 ID 不在列表会回退到第一个角色。应先统一进度用 ID，外观可以仍以皮肤身份保存。

## 安装、存档与资源

- 当前清单最低游戏版本为 0.113.0、RitsuLib 为 0.6.12。RitsuLib 支持多个版本分支，不代表长门这份程序集可同时运行于 0.111。若需要双版本发布，应分别编译、验证并使用对应的 RitsuLib 运行分支。只读源代码比较不改变发布目标。
- 普通构建默认启用 RitsuLib NuGet 的自动部署。该目标会移除部署目录中的 `compat`、`shared` 等并写入单一分支。常规迭代应将验证构建与游戏部署分离，避免覆盖已有的其他兼容运行包。
- 0.113 原生迁移负责自定义模式字段，模组旧档还要覆盖模组模型 ID 和附加数据。旧档中的已移除卡牌会经 `CardModel.FromSerializable → SaveUtil.CardOrDeprecated` 回退通用弃用牌，这和章节串接修复是独立的问题。已有多幕旧档和客户端加载依次验证关卡列表、旧 Boss ID、Boss 房已结算保存和新档案钻石余额，避免直接改现有存档。
- 本地对照 0.113 原版和长门现有测试 PCK，活动 C#、场景和着色器中 180 个可静态提取的直接资源路径均能在两个包的索引中找到。动态拼接的 `Strike/Defend` 卡图仍有 fallback 日志，与原版路径更新无关。包约 104 MiB，其中 45 个 `art_sources` 导入纹理约 29 MiB，可在发布配置里与运行资源分离并重新测包。

## 验证范围

- 重新编译当前工作树，Release 为 0 警告、0 错误。该 DLL 的 SHA-256 与已有隔离实机验证版一致，沿用该实机日志的结果。安装目录未重新部署。
- 隔离日志中长门 72 个运行时补丁目标全部应用，181 项 RitsuLib 自动注册成功。20 项断言覆盖普通选角、皮肤身份、钻石显示、庭院、四幕生成与双 Boss 配置、地图、Boss 两阶段、确定性排序与投票、封印、齐射和终局奖励。活动代码未发现 `Transpiler`。四幕入口断言用直接进入第四幕的方法，未走完整第三幕两场 Boss 的联机房间流。
- 新模式结论来自源码调用链。待补实机覆盖包括原版每日挑战、自定义、闪电战及 Dread 大厅与读档，0.111 实际存档升级，真实双客户端正常投票和断线重连，图鉴六球与各皮肤，以及第三幕 Boss 附加奖励的实际领取。单独进程调用 RitsuLib 原生初始化缺少 Godot 绑定，因此补丁应用以隔离游戏日志为准。
