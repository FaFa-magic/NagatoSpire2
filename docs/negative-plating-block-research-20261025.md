# 负数覆甲与负数格挡调研

日期：2026-10-25。本轮仅调研；没有向模组添加或启用负覆甲、负格挡机制。实际修改只有御守的中英日显示名，遗物类名、资源名和存档ID保持不变。

## 结论

可以实现，建议保留原版 `PlatingPower` 身份与 `Creature.Block` 作为唯一格挡值，采用只处理相关类型或负值分支的普通 Prefix / Postfix，并复用原版命令、伤害结算和回合钩子。没有必要先选择 Transpiler 或复制整个伤害异步方法。

但“允许负数”本身远远不够：原版的移除规则、人工制品、格挡边界、伤害结果、回合保留、显示及本项目临时覆甲都需要一并处理。这里的方案尚未实现，不能据此承诺与任意其他模组完全兼容。

## 1. 证据范围

- 阅读工作区官方源码、本项目覆甲实现及项目所用 RitsuLib 0.6.7 的临时能力实现。
- 用 Mono.Cecil 只读核对实际安装的 `sts2.dll` 中 `Creature.set_Block`、`DamageBlockInternal`、`GainBlockInternal`、`LoseBlockInternal`、`PowerModel.AllowNegative`、`ShouldRemoveDueToAmount` 的 IL，关键行为与源码一致。
- 实际 DLL：`D:/STEAM/steamapps/common/Slay the Spire 2/data_sts2_windows_x86_64/sts2.dll`；SHA256：`0861BFA1DF347538D932F22D580E75420F08082792EB914E53B4882764ACDBE9`。
- 在已有隔离 Godot 测试环境进行29项检查，包括环境检查。没有安装负数机制补丁；对一次性的 Creature 测试对象注入负格挡，观察原版方法实际结果。
- 诊断源码与日志位于 `D:/GitClone/.codex-build/nagato-card-reset-qa/NegativeBlockResearchQA.cs`、`negative-block-research.log`，不编入模组。
- 没有修改官方、RitsuLib 或真实游戏存档；未进行新机制的多人联网实测。

## 2. 建议先锁定的数学规则

设覆甲为 P，格挡为 B。以下是对本次需求的直接解释，不是已经运行的实现。

- P > 0：获得 P 格挡，然后 P 减1。
- P < 0：失去 |P| 格挡，允许 B 变为负数，然后 P 再减1，即 -2 变为 -3，而非变为 -1。
- P = 0：移除覆甲。正数从1自然衰减到0时结束，不会自行穿过0进入负数。
- 外部将正覆甲一次性减少到负数，例如2减5变为-3，应保留负数；不插入一个“先到0移除”的中间过程。
- 正负格挡是同一个余额，不同时保留正格挡和负格挡。-5格挡获得2格挡后为-3，获得7后为2。
- 建议只在一次大于0且可格挡的来袭伤害中消费负格挡：B=-5，最终来袭伤害8，则本次进入生命损失流程的值为13，B清零；第二段伤害不再加5。
- 负格挡的加算位置在力量、虚弱、易伤等伤害修改之后、生命损失减免与奥斯提分担之前；继续让无实体、缓冲、鸟居等执行自己的原版或既有钩子。

例：覆甲-3、格挡2，触发后格挡-1、覆甲-4；下一次8点可格挡伤害按9进入生命损失阶段，负格挡归零。

最后两项属于推荐口径：不可格挡伤害、0伤害以及获得格挡的相关触发语义，仍需在实际开发前确认。

## 3. 负数覆甲的原生支持与陷阱

### 3.1 框架已有需要的移除机制

[PowerModel.AllowNegative 与移除规则](</D:/GitClone/Slay the Spire 2/src/Core/Models/PowerModel.cs:238>)：`AllowNegative=true` 时，`ShouldRemoveDueToAmount()` 仅在 Amount==0 返回true。力量、敏捷就是原生先例。`SetAmount` 本身支持 [-999999999, 999999999] 的有符号范围。

`PlatingPower` 是 sealed，且没有重写 AllowNegative；不能直接派生它来改属性。可以对基类属性做类型受限的补丁，仅对 `PlatingPower` 返回true，其他能力保持原样。这样卡牌、怪物和现有 `GetPower<PlatingPower>()` 仍指向同一个能力，不需要创建一份脱离原版类型的新“负覆甲”。

注意：当前新施加负覆甲的路径可能暂时把负数写进去，而下一次 `ModifyAmount` 又会将其移除。隔离检查已确认这种入口不一致，不能把“能看到负层数”误认为完整支持。

### 3.2 人工制品会影响自身衰减

[GetTypeForAmount](</D:/GitClone/Slay the Spire 2/src/Core/Models/PowerModel.cs:460>) 对允许负数的 Counter，在传入负数时归类为 Debuff；判断的是本次变化值，不是变化后的总层数。

[ArtifactPower](</D:/GitClone/Slay the Spire 2/src/Core/Models/Powers/ArtifactPower.cs:16>) 会拦截这类变化，并不要求有敌方施加者。因此，开启 AllowNegative 后，原有“触发后通过 PowerCmd.ModifyAmount(...,-1,...) 扣层数”也会被当成减益：即使当前覆甲仍为正数，也可能吃掉人工制品并保住覆甲。

原版对象对照：

- 当前覆甲2、人工制品1，自身减少1：覆甲变1，人工制品仍为1。
- 原生允许负数的力量2、人工制品1，以同样的无施加者命令减少1：力量仍为2，人工制品变0。

建议区分“外部施加或削减覆甲”和“覆甲自身触发消耗”。前者保留官方减益规则；后者需要明确是否绕过人工制品等减益拦截。不能通过直接改字段而顺带丢掉层数变化钩子，否则会破坏临时覆甲结算。

AllowNegative 也会使负覆甲按原版规则显示为减益颜色，并被 `Rend`、`Misery` 等通过 `TypeForCurrentAmount` 识别的效果看作减益。覆甲悬浮说明需要按正负分支编写：层数仍显示负数，效果描述采用“失去绝对值点格挡”，不能继续显示“获得-3格挡”。显式清除能力、死亡清理是否仍能移除负覆甲，应与“仅0层自然移除”区分。

### 3.3 原版怪物有额外入口

[PlatingPower](</D:/GitClone/Slay the Spire 2/src/Core/Models/Powers/PlatingPower.cs:39>) 会在第一轮玩家回合开始前，额外给敌方覆甲拥有者一次初始格挡。它不经过本项目的回合结束触发方法，负值传给 GainBlock 只会得到0。

还要注意 `ShouldScaleInMultiplayer`：对敌人首次施加覆甲会采用 `(2×玩家数-1)×施加量`，修改已有层数则不走首次施加缩放。若保留该原生规则，首次施加负覆甲也会放大负值。初始格挡入口如何表现、负数是否继续缩放，需要明确，不应漏掉。

## 4. 格挡不是原生有符号资源

### 4.1 四道边界

[Creature.Block](</D:/GitClone/Slay the Spire 2/src/Core/Entities/Creatures/Creature.cs:39>) 的 setter 在小于0时抛异常；`GainBlockInternal` 拒绝负输入，`LoseBlockInternal` 把结果钳到0。

[Hook.ModifyBlock](</D:/GitClone/Slay the Spire 2/src/Core/Hooks/Hook.cs:1322>) 和 [CreatureCmd.GainBlock](</D:/GitClone/Slay the Spire 2/src/Core/Commands/CreatureCmd.cs:668>) 都会把负的获得量钳到0。因此负覆甲不能直接调用 `GainBlock(-3)` 期待变为-3格挡。

不建议全局移除这些钳制：那会让负敏捷导致的低数值防御、其他格挡牌也产生格挡债务，远超本次“负覆甲产生负格挡”的范围。应提供受控的有符号格挡扣减入口，普通获得格挡仍走官方流程。

只注入负字段同样不够：当前-5格挡获得2格挡会在 setter 抛异常；获得7格挡恰好跨过0则成功变为2；原版再失去1格挡反而会把-5直接清成0。

### 4.2 原版伤害公式只完成了一半

[DamageBlockInternal](</D:/GitClone/Slay the Spire 2/src/Core/Entities/Creatures/Creature.cs:431>) 的核心是“已格挡伤害=min(格挡,来袭伤害)”。如果格挡是-5，就会返回-5，同时将格挡归零；上层计算“来袭伤害减已格挡伤害”，自然得到额外5点伤害。

问题在于 [CreatureCmd.Damage](</D:/GitClone/Slay the Spire 2/src/Core/Commands/CreatureCmd.cs:283>) 会把这个-5继续填入 `DamageResult.BlockedDamage`；[TotalDamage](</D:/GitClone/Slay the Spire 2/src/Core/Entities/Creatures/DamageResult.cs:63>) 又等于 BlockedDamage+UnblockedDamage。

隔离验证结果：

| 原版对象被注入的状态 | 实际生命损失 | 原版结果的问题 |
| --- | ---: | --- |
| -5格挡，受到8伤害 | 13 | BlockedDamage=-5，TotalDamage却为8 |
| -5格挡，受到0伤害 | 5 | 0伤害变成真实伤害，TotalDamage仍为0 |
| -5格挡，有缓冲，受到8伤害 | 0 | TotalDamage=-5 |
| -5格挡，有无实体，受到8伤害 | 1 | TotalDamage=-4 |
| -5格挡，不可格挡伤害 | 未完成 | 原版尝试把不变的-5写回 setter，抛异常 |

这些不是纯显示问题。原版 `ReaperFormPower`、`UnderworldPower` 以及模组自身若按 `TotalDamage>0` 判断造成伤害，就会漏触发或读到错误数值。反射伤害、破盾与伤害统计也必须使用一致的结果。

### 4.3 推荐接入位置

原版流程是：伤害修改 → BeforeDamageReceived → 消耗格挡 → 生命损失修改（奥斯提前）→ 分担目标 → 生命损失修改（奥斯提后）→ 扣生命 → 伤害事件与死亡。

建议保留整个流程，只在 `DamageBlockInternal` 的负值分支接入一次性负格挡消费，同时在伤害结果赋值入口保证 BlockedDamage 不会成为负数。由原版继续处理生命损失、来源、次数、分担和死亡。

一个无需 Transpiler 的候选是：负格挡分支向现有局部计算返回有符号抵消量；`DamageResult.BlockedDamage` 写入负值时规范为0，从而保住原版已经计算好的额外生命损失，并修正 TotalDamage。该方案仍需测试重定向、过量伤害、无实体、缓冲、鸟居和伤害回调的完整组合，不能仅凭入口分析视为完成。

不建议用 `ModifyDamageAdditive` 添加债务：会让债务被易伤等后续倍率放大，并影响伤害预览；也不建议另发一次伤害命令，会把一次受伤拆成两次，改变缓冲、受伤次数、来源与死亡结算。

## 5. 回合开始与界面

[Creature.AfterTurnStart/ClearBlock](</D:/GitClone/Slay the Spire 2/src/Core/Entities/Creatures/Creature.cs:686>) 会咨询 `ShouldClearBlock`。壁垒、Blur、SturdyClamp 都可能阻止清除，实测壁垒会保留注入的-5格挡。

本次明确要求负格挡回合开始清空，因此必须让负值分支不受这些保留效果影响，正格挡仍走原版。只改 ClearBlock 还不完整：玩家第一回合存在跳过清格挡的特殊返回，应覆盖到实际回合开始入口。

[CombatManager 的开始顺序](</D:/GitClone/Slay the Spire 2/src/Core/Combat/CombatManager.cs:721>) 是先 BeforeSideTurnStart，再 Creature.AfterTurnStart 清格挡，再 AfterBlockCleared、AfterSideTurnStart。建议保留这一时序，避免改变装甲改装、下回合获得格挡、额外回合和多人单独行动的顺序。

[NHealthBar.RefreshBlockUi](</D:/GitClone/Slay the Spire 2/src/Core/Nodes/Combat/NHealthBar.cs:306>) 将 Block<=0 视为无格挡，负数不会显示。需要负值专用显示分支，保留负号，并避免原版重复播放“破盾、隐藏、再次显示”的动画。奥斯提等共享格挡显示也需一起检查。

改变真实格挡时必须发送原有 `BlockChanged(old,new)` 事件；[CombatStateTracker](</D:/GitClone/Slay the Spire 2/src/Core/Combat/CombatStateTracker.cs:91>)、卡牌预览和界面都依赖它。直接反射写私有字段只能作为诊断手段，不是合格的实现。

## 6. 现有内容的具体兼容点

| 内容 | 当前行为与未来风险 |
| --- | --- |
| 全身撞击 BodySlam | 直接读真实 Block 作为伤害计算值；负格挡会进入负基础值计算，而不是自动当成0或转为治疗。需确定希望保留的口径。 |
| 巩固 Entrench、DemonicShield | 以当前 Block 调用获得格挡；负输入被钳为0，默认不会把-5翻倍成-10。 |
| Expose | 将当前 Block 作为 LoseBlock 的参数；负参数被命令忽略，不会清除负格挡。 |
| Prolong | 将当前 Block 复制到 BlockNextTurnPower；负值会进入一个未设计为有符号的能力，不能默认安全。 |
| Orichalcum | 用 Block>0 判断已有格挡；负格挡会被视为没有正格挡，从而满足触发资格。它在 VeryEarly 记录资格、覆甲在 Early 触发、遗物随后给格挡；时序会影响债务抵消。 |
| 重点防护 AllOrNothingArmor | 当前只循环触发正覆甲；如果简单改成“非0就循环”，负覆甲只会越来越负，永远无法消失，形成死循环。 |
| 海军假日 | 当前额外触发次数被正覆甲层数限制；负覆甲若也额外触发，会更快损失格挡、更快增加负层数，需要定义。 |
| 装甲反击 ArmoredReprisalPower | 明确忽略<=0的覆甲层数；负覆甲触发默认不反击。不能直接传入负伤害。 |
| 装甲优势 ArmorSuperiorityPower | 对覆甲取max(P,0)，当前负覆甲只使加伤为0，不使总伤害进一步降低。 |
| 装甲改装 ArmoredRefitPower | 开始回合时忽略<=0格挡，不把格挡债务转换成临时负覆甲。 |
| 应急防护、齐射令、护佑神谕、山球等 | 依赖共享临时覆甲；该共享实现必须一起调整，不能只让普通覆甲接受负数。 |
| 获得格挡触发（Juggernaut、坚守等） | -5获得2变-3时，本次获得量仍为正2。建议按原版命令的获得量触发一次，不按最终余额是否为正判断。负覆甲扣格挡不应冒充“获得格挡”。 |

相关项目入口：[NagatoPlatingCmd](</D:/GitClone/NagatoSpire2/NagatoSpire2Code/Commands/NagatoPlatingCmd.cs:17>)、[重点防护](</D:/GitClone/NagatoSpire2/NagatoSpire2Code/Cards/Uncommon/AllOrNothingArmor.cs:20>)、[TemporaryPlatingPower](</D:/GitClone/NagatoSpire2/NagatoSpire2Code/Powers/TemporaryPlatingPower.cs:26>)。

## 7. 临时覆甲是必须重新审视的部分

本项目当前临时覆甲做的是“失去覆甲时，优先扣除正的临时层数；到期只扣正覆甲中剩余的正临时贡献”。其中多处 `Amount>0`、`plating.Amount>0` 与 min(...)，并不适用于符号混合。

例：永久覆甲-3，临时覆甲+2，总覆甲-1；触发后总覆甲-2，临时贡献消耗1剩1。到期应再扣掉剩余临时贡献，回到-3，但当前 AfterRemoved 看到总覆甲<=0会跳过，错误留下-2。

还存在归零抵消：永久-2加临时+2后总量为0，覆甲图标应移除，但临时贡献到期仍需要恢复永久-2。当前“普通覆甲一被移除就清空临时记录”的补丁会失去这部分账。自然归零与显式删除全部覆甲不能继续当成同一种清理。

RitsuLib 的临时能力底层允许负层数、支持反向撤销；但本项目已经重写到期与消耗行为，因此不能声称把 AllowNegative 打开就能自动兼容。需要明确正负临时贡献的消耗优先级、归零后的保留记录与到期恢复口径。

敏捷的现有临时覆甲适配还会把“牌面获得值+敏捷”钳到0。建议保留这一点，除非明确希望负敏捷也制造临时负覆甲。

## 8. 多人、存档与其他模组

[NetFullCombatState.CreatureState/PowerState](</D:/GitClone/Slay the Spire 2/src/Core/Entities/Multiplayer/NetFullCombatState.cs:25>) 已用有符号 int 保存 block 和 amount，通过 WriteInt/ReadInt 传输。实测 -5格挡、-3覆甲可以按官方数据包格式原样往返，无需另造一个只同步负数的网络消息。

[FromRun](</D:/GitClone/Slay the Spire 2/src/Core/Entities/Multiplayer/NetFullCombatState.cs:406>) 将真实格挡与能力层数写入战斗状态；[ChecksumTracker](</D:/GitClone/Slay the Spire 2/src/Core/Multiplayer/Game/ChecksumTracker.cs:158>) 用该状态生成校验。字段可传负数不等于机制天然同步：每个客户端仍必须以相同顺序执行覆甲触发、债务抵消、一次性消费、临时到期和回合清除，不能只在本地玩家或房主运行规则。

如果把债务只放在普通 Dictionary / ConditionalWeakTable 且不纳入官方可见状态，校验可能漏掉债务差异。不建议将其作为唯一真实状态。可选的隐藏 Power 方案能进入能力状态，但若官方 Block 始终为0，所有直接读取 Block 的卡牌仍看不到真实负余额，属于不同兼容取舍，而非等价替代。

[CombatRoom 的普通保存](</D:/GitClone/Slay the Spire 2/src/Core/Rooms/CombatRoom.cs:163>) 保存遭遇、遭遇自定义状态、额外奖励等，并不是完整的当前战斗 Creature/Power 快照；读取后重建战斗。不要把“校验状态包可表示负数”混同于“退出重进会恢复当前负格挡”。其他模组若提供中途战斗快照，需要单独验证其非负假设和恢复入口。

其他模组可能同样修改格挡 setter、伤害、界面或覆甲。应只接管负值分支与原版 PlatingPower，保留正格挡流程，不全局替换所有能力移除规则或整个伤害方法；同样实现负格挡的模组仍可能在语义上互斥。

## 9. 实现前需要确认的边界

1. 负格挡只作用于可格挡且最终来袭值>0的伤害，还是也影响中毒、生命流失、0伤害？推荐前者，最接近普通格挡。
2. 现有“失去15格挡”等普通效果是否也能把正格挡扣成负数？推荐先只开放负覆甲与显式负格挡入口，避免旧卡突然制造债务；已有负格挡遇到普通 LoseBlock 的行为也须统一。
3. 是否严格要求自身覆甲触发减1不被人工制品拦截？推荐与外部施加负覆甲分开。
4. 负覆甲是否参与海军假日与装甲反击；重点防护面对负覆甲如何停止；负覆甲是否令装甲优势减伤而不只是取消加伤？
5. 暂时与永久覆甲相互抵消到0时，到期是否恢复原来的负覆甲？推荐按临时贡献到期撤销，但需要保留贡献记录，而不是简单清空。
6. 敌方第一轮初始覆甲触发、首次施加的多人缩放、全格挡清除/翻倍/复制效果如何对待负数？

## 10. 建议的开发顺序与回归范围

先确定上述边界 → 完成受控的有符号格挡写入、事件与一次性伤害消费 → 适配负值显示和无条件回合清除 → 接入原版覆甲身份与自然扣层 → 重做临时贡献账 → 审核现有卡牌与官方组合 → 最后做多进程联网测试。

必须覆盖：正数流程完全不变、正负跨零、0伤害、不受格挡的生命损失、多段与群体伤害、无实体/缓冲/鸟居/奥斯提、获得格挡触发、破盾事件、人工制品、保留格挡、额外回合、临时覆甲归零恢复、怪物初始覆甲与多人缩放，以及玩家/敌人死亡和复活。

本轮研究性检查已通过；这不构成新机制的实现、打包或联机验收。
