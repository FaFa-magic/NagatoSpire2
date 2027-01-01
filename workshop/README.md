# 长门 · Steam 创意工坊素材

![长门七套装束](images/nagato_workshop_hero.png)

[四语标题](steam_workshop_titles.md) · [默认介绍](steam_workshop_description.md) · [静态封面](mod_image.png) · [飘樱动态封面](mod_image_sakura.webp)

| 语言 | Markdown 稿 | Steam BBCode 稿 |
| --- | --- | --- |
| 简体中文 | [中文](steam_workshop_description_zh.md) | [中文](bbcode/steam_workshop_description_zh.txt) |
| English | [English](steam_workshop_description_en.md) | [English](bbcode/steam_workshop_description_en.txt) |
| 日本語 | [日本語](steam_workshop_description_ja.md) | [日本語](bbcode/steam_workshop_description_ja.txt) |
| 한국어 | [한국어](steam_workshop_description_ko.md) | [한국어](bbcode/steam_workshop_description_ko.txt) |

默认稿与简体中文稿相同。中文稿保留开发交流和问题反馈两个群，以及 B 站联系方式。英语、日语和韩语稿通过创意工坊评论区收集反馈。

四语正文共用 9 张图片，包含 4 张英文横幅、3 段无字 APNG 和 2 张无字场景组合图。正文链接指向 `FaFa-magic/NagatoSpire2` 的 `main` 分支，发布前请确认图片已上传且可公开访问。下面的预览使用本地文件。

## 正文演出与场景

### 居合

![居合拔刀、弧光斩击与落樱](images/nagato_iai.apng)

### 潮灯连环 · 深海回声 · 裁影

![三幅事件原画](images/nagato_events.jpg)

### 镜面海域

![红月下的长门与长门·META](images/nagato_pursuit.apng)

### 墨染的钢铁之花

![第四幕卷轴地图与神社战场](images/nagato_act4.jpg)

### 从装填到封装

![装入三张牌，合为一枚炮弹送入抽牌堆](images/nagato_load.apng)

## 展示图

12 张画廊图均为 16∶9。图 9–12 无界面文字，其余使用英文界面。图 2 和图 11 展示了首领，若要保留悬念可以跳过。若预览环境只显示动图首帧，可选图 12、11 和 2 展示居合、镜面海域与装填区。

| 选角与默认装束 | 第四幕战斗与装填区 |
| --- | --- |
| ![选角](images/1.jpg) | ![战斗](images/2.jpg) |
| 九宫格作战指南 | 卡牌图鉴 · 稀有牌 |
| ![装填教程](images/3.jpg) | ![图鉴](images/4.jpg) |
| 战斗胜利与奖励 | 墨樱归航录 · 第一章 |
| ![胜利](images/5.jpg) | ![剧情](images/6.jpg) |
| 后宅 · 冬景与炉火 | 明石的修理铺 |
| ![后宅](images/7.jpg) | ![明石的修理铺](images/8.jpg) |
| 第四幕 · 神木之约 | 神社守卫战 |
| ![水墨卷轴地图](images/9.jpg) | ![神社守卫](images/10.jpg) |
| 镜面海域 · 红月 | 居合 · 拔刀 |
| ![长门与长门·META](images/11.jpg) | ![居合](images/12.jpg) |

## 正文分区

![模组内容](images/nagato_workshop_content.png)
![装填机制](images/nagato_workshop_mechanics.png)
![额外功能](images/nagato_workshop_extras.png)

## 制作记录

- 图 1–6 为 2000 × 1125，图 7、11 为 1280 × 720，图 8–10、12 为 1920 × 1080。图 1–5、7、8 取自测试环境，图 6 来自剧情阅读器。图 9–12 取自地图、战斗场景与特效预览。
- 动图由本地演出片段截取并重新编排，循环播放。居合在独立预览场景中隐藏了书法层并放慢拔刀瞬间。游戏内的文字、节奏和特效保持原样。
- 事件组图使用三幅游戏内原画。第四幕组图将完整卷轴地图与守卫战画面并列展示，便于对照。
- 角色卡池共 91 张，其中含 2 张先古牌。文案按 89 张基础、常规和多人卡牌，另加 2 张先古牌、4 张事件牌和 32 张衍生、状态及选项等卡牌统计。
- 两张封面均为 420 × 420，沿用项目现有的长门近景图及其飘樱版本。动态封面保留原 WebP 数据，花瓣源图归档在 [animation_assets](animation_assets/sakura_petals.png)。
- [横幅绘制提示词](art_prompts.md) 记录新绘底图与排版时使用的项目素材。目录内的 `.gdignore` 用于隔离工坊资源，避免 Godot 自动导入。
