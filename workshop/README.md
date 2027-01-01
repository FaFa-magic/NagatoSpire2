# 长门 · Steam 创意工坊素材

![长门七套装束](images/nagato_workshop_hero.png)

[四语标题](steam_workshop_titles.md) · [默认介绍](steam_workshop_description.md) · [静态封面](mod_image.png) · [飘樱动态封面](mod_image_sakura.webp)

| 语言 | Markdown 稿 | Steam BBCode 稿 |
| --- | --- | --- |
| 简体中文 | [中文](steam_workshop_description_zh.md) | [中文](bbcode/steam_workshop_description_zh.txt) |
| English | [English](steam_workshop_description_en.md) | [English](bbcode/steam_workshop_description_en.txt) |
| 日本語 | [日本語](steam_workshop_description_ja.md) | [日本語](bbcode/steam_workshop_description_ja.txt) |
| 한국어 | [한국어](steam_workshop_description_ko.md) | [한국어](bbcode/steam_workshop_description_ko.txt) |

默认稿与中文稿相同。正文里的四个图片链接沿用雅努斯的写法，指向 `FaFa-magic/NagatoSpire2` 的 `main` 分支。发布前须确保对应 PNG 已上传且可公开访问。若使用其他图床，请同步替换四个地址。此页预览使用本地相对路径。

## 展示图

七张图均为 2000 × 1125。前五张与雅努斯的展示顺序对应。最后两张补充长门的剧情与后宅。第二张展示了第四幕首领，若要保留悬念可跳过。

| 选角与默认装束 | 第四幕战斗与装填区 |
| --- | --- |
| ![选角](images/1.jpg) | ![战斗](images/2.jpg) |
| 九宫格作战指南 | 卡牌图鉴 · 稀有牌 |
| ![装填教程](images/3.jpg) | ![图鉴](images/4.jpg) |
| 战斗胜利与奖励 | 墨樱归航录 · 第一章 |
| ![胜利](images/5.jpg) | ![剧情](images/6.jpg) |
| 后宅 · 冬景与炉火 | |
| ![后宅](images/7.jpg) | |

## 正文分区

![模组内容](images/nagato_workshop_content.png)
![装填机制](images/nagato_workshop_mechanics.png)
![额外功能](images/nagato_workshop_extras.png)

## 制作记录

- 图 1–5 和图 7 取自 0.115.0 隔离测试环境中的游戏界面。装填区、图鉴和结算使用测试状态。图 6 由模组剧情阅读器渲染。截图使用英文界面。
- 角色卡池共 91 张，其中含 2 张先古牌。文案按 89 张基础、常规和多人卡牌，另加 2 张先古牌、4 张事件牌和 32 张衍生、状态及选项等卡牌统计。
- 两张封面均为 420 × 420，沿用项目现有的长门近景图及其飘樱版本。动态封面保留原 WebP 数据，花瓣源图归档在 [animation_assets](animation_assets/sakura_petals.png)。
- [横幅绘制提示词](art_prompts.md) 记录新绘底图与排版时使用的项目素材。目录内的 `.gdignore` 用于隔离工坊资源，避免 Godot 自动导入。
