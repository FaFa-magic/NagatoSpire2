# 长门樱花流沙动态头像

成品：`NagatoSpire2/mod_image.webp`。用户确认使用本次附件近景头像，而不是项目内原 500×500 的全身构图。原 `NagatoSpire2/mod_image.png` 和 Godot 的静态图标引用保留不变。

## 最终规格

- 真正的动画 WebP，420×420，5,000ms 无限循环，978,384 字节，严格小于 1,000,000 字节（也小于 1MiB）。
- 30 FPS 采样；编码器合并了开头相同画面，最终为 149 个播放帧，实际平均 29.8 FPS。首尾是同一画面，因此共有 148 个不同画面，没有用重复静态帧虚增帧率。
- 底图按用户要求使用内置 image_gen 微调：保持附件构图、角色、狐狸与服装；轻增对比、让背景阴影略偏冷紫，柔化大色面的过渡，同时细化脸部、头发、服饰与狐狸轮廓。
- 22 片樱花分前后层，具有缓落、轻摆、翻转变薄、透光变化；附带 8 颗克制的细小流沙闪点。面部区域减轻遮挡。循环交界处花瓣轻柔收隐，人物底图始终不移动、不淡出。
- 静态底图只编码一次 Q96 有损 VP8，再以无损增量帧更新运动区域，避免静止底图反复量化而闪色。容器包含 1 帧 VP8 和 148 帧 VP8L；这里不是声称每一帧都采用有损编码。
- 完整底图/透明花瓣 prompts、原附件、生成母图、420 静态底图、各轮试版及指标保存在 `art_sources/mod_image_sakura_20261024/`。该目录被排除于 Godot 导入，不会将试版打入游戏。

## 实测取舍

固定目前花瓣设计，不以减少花瓣密度换取名义帧率：

| 采样帧率 / 周期 | 底图质量 / 编码 method | 字节数 | 结果 |
| --- | --- | ---: | --- |
| 60 FPS / 6s | Q92 / 4 | 2,018,150 | 超限 |
| 40 FPS / 5s | Q96 / 4 | 1,220,706 | 超限 |
| 34 FPS / 5s | Q96 / 4 | 1,078,482 | 超限 |
| 34 FPS / 5s | Q96 / 6 | 1,078,482 | 本样本未缩小，仍超限 |
| 31 FPS / 5s | Q96 / 4 | 1,002,420 | 超限 2,420 字节 |
| 30 FPS / 5s | Q96 / 4 | 978,384 | 最终采用 |

30 FPS 是保留本次画面与 Q96 底图条件下，已测试方案中最高的合格采样帧率，不声称对所有可能的绘制/编码设计作全局最优证明。

## 重建与验证

依赖当前环境 Pillow 12.3.0 / libwebp 1.6.0、NumPy 2.3.5。保留原素材目录后，在项目根目录运行：

```powershell
python tools/build_mod_image_sakura.py
python tools/build_mod_image_sakura.py --validate-existing NagatoSpire2/mod_image.webp
```

默认参数对应最终版本：`--fps 30 --duration 5 --quality 96 --particles 22 --method 4`。

校验尺寸、真实 RIFF/WEBP 容器、精确总时长、无限循环、VP8/VP8L 帧类型、实际唯一画面数、全部解码画面与规范合成逐像素一致、首尾解码帧完全相同及源轨迹周期端点一致。底图相对生成的 420 静态图 PSNR 为 32.91dB，选定面部区域 35.13dB；PSNR 仅为该样本的客观编码误差指标，并不代表艺术质量评分。

原 PNG SHA256 保持 `F28529F6C78EF04B46A661EA52B1DACE63FF5B1B678036B290EF3E64A1DD4F7F`。没有修改角色逻辑、战斗场景、其他项目或游戏安装目录。

## 一手格式资料

- [Google WebP Container Specification](https://developers.google.com/speed/webp/docs/riff_container)：毫秒帧时长、无限循环、混合 VP8/VP8L 与帧合成；对 0ms（通常还包括 ≤10ms）的解释依赖播放器，本次实际帧延时均大于 10ms。
- [Pillow WebP sequences](https://pillow.readthedocs.io/en/stable/handbook/image-file-formats.html)：动画 WebP 的循环、帧时长与增量编码选项。

静态/动态参考来自只读查看的雅努斯封面与动画脚本、塔什干雪花动画构建脚本；未修改这些参考项目。
