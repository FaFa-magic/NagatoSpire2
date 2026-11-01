# 卡牌弃用归档

明镜止水、BIG SEVEN、装填完毕的卡牌类、专属能力、抽牌溢出补丁及文本保留在本目录，不参与编译、内容注册或资源导出。

舰队决战、弹种选定、捷号作战保留运行时空类和卡名；清空前的实现与捷号作战能力也归档在此。

明镜止水原有的 `DeferredInitializationCompletedEvent` 抽牌溢出补丁注册已从 `MainFile.Initialize` 删除。恢复时不能只恢复卡牌类。

装填区已取消数量限制，归档代码中的 `Capacity`、`GetRemainingCapacity` 调用对应旧接口，不应直接恢复到当前实现。

BIG SEVEN 卡牌与初始遗物的 BIG SEVEN-樱弹幕为独立机制，本次保留后者。
