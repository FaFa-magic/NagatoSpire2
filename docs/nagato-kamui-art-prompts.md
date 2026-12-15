# 长门 · 神威｜画风与镜头提示词

## 通用画风

以下提示词可直接搭配新的场景、动作和角色描述使用。保留金瞳可画常态长门，神威形态将虹膜换成深红，保留相同的瞳孔与反光层次。

```text
精细日系游戏叙事插画，清晰的赛璐璐明暗分组，叠加薄涂半色调。彩色细线随形转折，受光处收细，背光处加深。五官与眼睫最清晰，虹膜有深色外缘、透明色层、下缘碎光与少量锐利的白色反射。刘海在眉眼上方投下有形状的柔影，面颊用极细的短排线表现暖色。表情克制，通过视线、眉尖和嘴角传达情绪。
长发先分成几束有重量的大形，再用少量逆光飞丝打破轮廓。墨棕与紫黑的发色，顺发束弧度断续分布的窄带高光。绒毛边缘轻而细。金饰有明确的雕刻转面，暗部琥珀色，棱角上点少量香槟金反光。白绸暗部含冷紫环境色，褶面有淡淡珠光。
单侧逆光勾出发梢和衣缘，柔和的环境反射补亮脸部。人物清晰，背景透视可信，近景有选择地失焦，远景归并成安静的大色块。把最鲜明的明暗对比留给双眼。控制泛光与粒子，避免粗黑描边、塑料皮肤、满头等粗发丝、杂乱亮斑、遮挡眼睛的光带、画内文字和水印。
```

## 六张参考图的分工

| 附图 | 可复用的绘画处理 |
| --- | --- |
| 1 · 近景 | 眼睫收笔、玻璃质感虹膜、面颊排线，金饰亮点与柔和肤色的对比 |
| 2 · 廊下 | 大片阴影和局部直射光，白绸在背光里仍有浅色纹理 |
| 3 · 室内俯视 | 刘海与眉眼的投影，精细材质在安静暗部中的层次 |
| 4 · 窗边侧面 | 金凤的雕刻转面、耳部绒毛、发束与高光的走向 |
| 5 · 神社背影 | 长发大形、发尾疏密、神社建筑与远景的景深 |
| 6 · 神社正面 | 正脸比例、耳形、额发、成对金凤垂饰与角色辨识度 |

## 镜头与成品

- **战斗特写** `NagatoSpire2/images/vfx/boss/nagato_kamui_cutin.png`。正面近景，眉压低，唇线收紧，猩红瞳在暗部先亮。背景压到蓝黑，双肩边缘有红边的墨焰和少量雨线。横向闪光留给游戏特效绘制。
- **第四章觉醒** `NagatoSpire2/images/story/chapter04/cg_kamui_storm_awakening.jpg`。镜头稍远，保留一侧清晰泪痕、樱纹法阵、雨夜神社、右上方的冷色雷光与下方的黑浪。底部压暗，给对白让出空间。上方留白适应剧情镜头推近。

## 实际生成记录

使用内置 imagegen 完成三次重绘。每一次输出为 1672 × 941。项目成品均为 1920 × 1080。下文中的图号按每次输入顺序排列。

### 1. 战斗特写

依次输入原战斗特写、附图 6、附图 1、附图 4。为匹配现有双眼闪光坐标，最终从生成图的左上角 (135, 86) 取 1392 × 783，再用 Lanczos 等比缩放。近景的耳尖在画外。

```text
Use case: style-transfer. Redraw a single cinematic 16:9 landscape illustration, 2560×1440, high definition, very precise finished artwork.
Image 1 is the edit target, Nagato in her Kamui awakening. Preserve the centered head-on rain portrait layout, expression, eye positions, negative space, black background and fade of this wide image. Images 2 and 3 are the primary art-direction and Nagato face references. Image 4 is a reference for the fine hair, ear fur and tactile materials. Match their sophisticated Japanese hand-drawn game illustration technique exceptionally closely. No other people or hands.
Subject: Azur Lane Nagato in a dramatic moment of solemn, silent wrath. Straight at viewer, perfectly centered level face. A small, delicate, slightly rounded anime face with a small chin, tiny restrained closed mouth, determined gently knitted brows under blunt, softly uneven hime bangs, tapered black lashes. Beautifully detailed, luminous jewel-like deep CRIMSON RED irises instead of the amber of the style references, dark ruby pupils, a narrow fire-red rim inside each iris and minute glassy white catchlights. No beams over the eyes. Two tall upright black animal ears with soft ivory tufts at their bases, two sculpted antique gold phoenix hair ornaments with slender swinging pendant bars, crimson ribbons. Long glossy ink-brown black hair blown out in gracefully layered arcs to both sides. Modest high crossed collar red, dark indigo, pearl white and gold embroidered shrine robe as in image 1.
Composition is critical: keep camera distance from image 1, do not zoom in to match the vertical samples. Both eyes center on the exact horizontal midline (x=45% and 55%, y=50.5%). Face width about 17% of canvas. Ears at top, shoulders visible below. Behind, a blue-black abyss of slanted rain with just a few unfocused raindrops. Black ink-like flame wisps curl up at either side of her shoulders with faint ember-red edges. Soft deep black fade across top and bottom edges, as in image 1. Edges very dark.
Rendering: borrow the extremely fine colored linework and precision of reference 2, hand-painted half-tones and subtle translucent shadow transitions over clean cel shapes. Pearly porcelain skin in cool reflected light, soft occlusion from bangs over brow, delicately hatched cheeks. Carefully grouped locks in plum-black and cocoa with restrained ribbon-shaped violet reflections, individual fine flyaways catching a crisp silver-blue backlight. Chiseled gold with amber occlusion, single champagne glints. Soft silk bounce light. Face is sharpest, background very soft, quiet and dark. Calm, oppressive atmosphere. Reserve saturated red for the eyes. No typography, border, watermark, split panels, logos, electric laser streaks, excessive flares, photographic people, 3D plastic or thick cartoon outlines.
```

### 2. 第四章觉醒

依次输入原剧情 CG、上一步未裁切的战斗特写、附图 6、附图 1、附图 2。

```text
Use case: style-transfer. Create ONE new high-definition, 16:9 widescreen edge-to-edge 2560x1440 Japanese narrative game CG illustration. Image 1 is the chapter 4 storm awakening CG to repaint, use for layout and setting. Image 2 is our new, approved matching portrait of Nagato in Kamui form, use for her EXACT character design: preserve the same face, bangs, ornaments, costume and crimson eyes. Images 3 & 4 supply the specific very fine linework, face, light and material painting style. Image 5 supplies an example of the subtle photographic depth of a painted Japanese location and silk in light. The setting here must be night, during a violent storm.
Nagato's Kamui awakening in the rain. An iconic, restrained, forceful portrait. Straight eye contact, symmetrical head-on bust, centered on canvas, top tips of both tall black animal ears with white fur tufts fully within the frame. Her eyes sit just above the horizontal midline. Both rich red irises alive with individually painted crystalline facets, wet lashes, tiny catchlights in overcast shadow cast by her bangs. Gently furrowed brows, contained fury mixed with pain, lips pressed together and a SINGLE thin clear tear thread catching light under one eye down her cheek. Make that humanity visible. Her two antique gold phoenix hair ornaments with slender golden rods and crimson ribbons, pearl-white sleeves, embroidered high crossed vermilion, gold and midnight collar as in image 2. Wind throws long arcs of her dark hair, fine loose strands and scarlet ribbons outward across both sides of the widescreen.
Behind her a fine, faint, circular crimson Shinto seal of concentric circles, precise sakura flowers and geometric patterns as in image 1, centered just behind her ears. The out-of-focus vast sacred cherry tree canopy and distant shrine railings in rainy deep violet twilight, silver-blue light breaking through storm clouds well off to one side. Ink-black spirit wisps with ruby edges twisting up from the left and right margins like black fire, a few luminous sparks and soft bokeh, slanted rain illuminated by lightning, foreground black water lifting at the outer margins. Keep all effects clear of her face. Bottom fifth naturally darker, subdued folds in the robe, for a dialogue overlay to be added later. Cinematic, atmospheric depth. No opaque strips, no lettering or UI.
Art direction: surpassingly polished Japanese anime illustration like references 3 and 4, extremely delicate tapered colored pen lines, refined hand-painted translucent half-tones on precise cel shadow shapes. Clear porcelain face with cool soft fill, some very fine hatching. Broad flowing locks of cocoa-violet black separated by a few luminous individual hairs. Feathered fur, carved gold with warm amber occlusion, silk with cool opalescent reflections. Pale lightning catches the wet hair and gold on one side, very controlled crimson bounce light from the other. Deliberate grouping of values, subdued background, crisp face. Reserve white-hot highlights for glints. No neon flood, no horizontal laser through eyes, no excessive particles or magic glyph text, no extra characters, no hands, no montage, no 3D plastic, no watermark.
```

### 3. 剧情推镜留白

只输入第 2 步的成图。扩图后按画幅缩放到 1920 × 1081，去掉底部一行，JPEG 保存质量设为 0.98。剧情构建脚本优先复制本机的 `art_sources/story/cg_kamui_storm_awakening_master.jpg`。没有这份本机母版时，沿用仓库中的成品。

```text
Use case: precise-object-edit, framing and outpainting only. Image 1 is a finished game illustration and the sole edit target. Keep its exceptionally fine hand-drawn linework, vivid wet crimson eyes, single tear, antique gold phoenix pendants, jet black bangs, head-on emotion, the ink-black wisps, thin crimson sakura halo and the painterly violet shrine in the rain. Preserve the exact drawing, design, colors, atmosphere, face, expression and pose of this picture. Deliver as one 16:9 LANDSCAPE image, full bleed, no frame.
Important framing correction for the game camera: Pull the camera back by approximately 9%, extend the painted environment organically in all directions, in particular add a strip of night sky above both ear tips. Leave a clear gap of fully painted dark sky between both complete pointed ear tips and the upper edge of canvas of about 7 to 9 percent of the FULL picture height. Keep the eye line at the horizontal midline, the head centered and the rest of the portrait still big and compelling. Keep the fine silver rim light around ears with delicate white fur, the small light reflecting off the tear on her cheek. Keep lower twenty percent of the image modest and darker for later dialogue overlay. Maintain absolute sharpness of the detailed eyes, hair strands, and feathered gold ornaments. Keep the whole image as one high-end Japanese anime narrative illustration. No new scene elements, no text, no logo, no black borders, no graphic frame, no multi-panel.
```
