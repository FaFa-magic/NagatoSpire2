# 长门双版本构建

0.111 和 0.115 使用同一份工坊上传包。两版共用主程序集、卡牌、怪物、事件和网络消息。模组版本只改 `mod_manifest.json`，构建时会校验两个程序集的名称和版本。

## 构建与安装

在 Rider 中打开根目录的 `NagatoSpire2.sln`，项目入口为 `NagatoSpire2.csproj`。使用 .NET 9 SDK、Godot 4.5.1 Mono 及 Windows 导出模板。在项目根目录执行下面的命令可以只生成发布包。

```powershell
dotnet build NagatoSpire2.sln -c Release -p:DeployBundle=false
```

默认构建会把整包安装至游戏的 `mods/NagatoSpire2`。安装时移除旧清单 `NagatoSpire2.json`、`NagatoSpire2.111.dll` 和 `NagatoSpire2.Impl.dll`，保留工坊上传配置。写入失败时恢复旧文件。游戏运行中会跳过安装。使用 `-p:BuildBundle=false` 可仅编译共用程序集。

| 游戏 | 引用目录参数 | RitsuLib 编译依赖 | 游戏加载的实现 |
| --- | --- | --- | --- |
| 0.111.x | `StableSts2DataDir` | 0.6.10 | `NagatoSpire2.dll` |
| 0.115.x | `Sts2DataDir` | 0.6.18 | 共用程序集及 `NagatoSpire2.Modern.dll` |

若未自动找到引用，分别用 `-p:StableSts2DataDir=...` 和 `-p:Sts2DataDir=...` 指定包含相应版本 `sts2.dll` 的目录。项目可以读取本机游戏、`temp/references/g0.111.0` 和 `temp/references/g0.115.0`。同级塔什干与雅努斯的对应引用缓存也可用于首次构建。编译依赖与游戏内前置分开管理。游戏内使用含对应兼容模块的 RitsuLib，已验证工坊版 0.6.28。

## 发布目录

将 `temp/bundle/Release/NagatoSpire2/content` 内的五个文件一起发布。上一级的 `workshop.json` 供上传工具使用。构建不会上传工坊。

- `mod_manifest.json` 指定唯一入口 `NagatoSpire2.dll` 和两个额外文件。0.111 直接使用共用程序集中的 `GameApi`。
- 0.115 由游戏通过 `extra_dlls` 加载 `NagatoSpire2.Modern.dll`。入口从游戏已登记的程序集取得 `ModernApi`，缺少扩展或版本不匹配时报告错误。新增版本差异优先放进 `NagatoSpire2Code/Compatibility` 和 `build/Modern`，需要分别编译的补丁通过对应的项目文件链接。
- `NagatoSpire2.pck` 存放共用资源。`NagatoSpire2.115.pck` 通过 `extra_pcks` 提供恐惧模式的两份支配脚本条目和四语文本。新增 0.115 独有资源时，同时更新 `tools/Finalize-ModPack.ps1` 的分包规则。

## 回归检查

构建时 `build/VerifyWorkshop` 读取两个 DLL 的元数据，检查手动加载程序集、加载资源包和运行时生成代码等直接引用。打包脚本还会拒绝内嵌 DLL、EXE 或 PCK。这些本地检查无法保证工坊的最终审核结果。

回归时用同一份发布包分别进入两个版本的主菜单，检查模型是否重复注册、恐惧模式支配是否仅在 0.115 出现。联机各席位使用相同游戏版本和发布包，重点核对选牌、装填、第四幕首领、镜面海域事件、生命商店和存档恢复。易伤的首次衰减时点沿用各自游戏版本的规则。
