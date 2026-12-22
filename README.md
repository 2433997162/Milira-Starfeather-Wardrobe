# 米莉拉 · 星羽衣橱

RimWorld 1.7 的 Milira Race 服装扩展，包含 254 款服装、137 款袜装与腿饰、96 款独立头饰。

**[在线试衣间](https://2433997162.github.io/Milira-Starfeather-Wardrobe/)** · [下载最新版安装包](https://github.com/2433997162/Milira-Starfeather-Wardrobe/releases/latest) · [使用说明](使用说明.txt) · [衣袜编号](衣袜编号索引.csv) · [头饰索引](头饰索引.csv) · [服装加成](服装加成表.csv)

![星羽衣橱](About/Preview.png)

## 在线试穿

打开 [星羽衣橱试衣间](https://2433997162.github.io/Milira-Starfeather-Wardrobe/) 即可切换体型、方向和配饰，支持按编号搜索、原画对照与保存试穿图。可直接分享指定款式，例如 [18-02 午夜兔影](https://2433997162.github.io/Milira-Starfeather-Wardrobe/#18-02)。图片按需加载，预览效果与游戏内可能略有不同。

## 安装

1. 准备 [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)、[Humanoid Alien Races](https://steamcommunity.com/sharedfiles/filedetails/?id=839005762)、[Milira Race](https://steamcommunity.com/sharedfiles/filedetails/?id=3256974620) 和本体所需的前置模组。
2. 在 Releases 的 Assets 中下载带版本号的安装包。GitHub 自动生成的 Source code 压缩包需要自行编译。
3. 备份存档并退出游戏。移出旧版文件夹，将压缩包中的 MiliraFavorites 解压至 Mods，检查 Mods/MiliraFavorites/About/About.xml 存在。
4. 在米莉拉本体之后启用星羽衣橱。不要同时启用旧分包、独立体型覆盖包或 FigureBridge.dll。

## 使用

- 在米莉拉缝纫台选择「按款式下单」，按分组或「最近添加」制作。袜装和头饰可以独立搭配。
- 单选成年女性米莉拉，使用「体型」切换原体型、GPT 丰满或饱满 S。选择随角色保存。第三方未适配服装可能出现局部穿模。
- 可选安装 [Layered Apparel](https://steamcommunity.com/sharedfiles/filedetails/?id=3632480044)。单选玩家角色且幻化页签可用时，点击底部「幻化」直接打开。

## 从源码构建

使用 .NET 10 SDK，在仓库根目录运行 PowerShell。将两个环境变量设为分别包含游戏程序集与 Harmony 程序集的目录。

```powershell
$env:GameDir = 'D:\SteamLibrary\steamapps\common\RimWorld'
$env:HarmonyDir = 'D:\SteamLibrary\steamapps\workshop\content\294100\2009463077\1.7\Assemblies'
dotnet build Source/MiliraAtelier.csproj -c Release -o Assemblies
```

构建后检查 Assemblies/MiliraAtelier.dll。将仓库根目录下的 About、Assemblies、Defs、Languages、Patches、Textures 一并放入 Mods/MiliraFavorites。

## 版本记录

- **1.7.3** 新增角色幻化快捷按钮。
- **1.7.2** 体型选择独立于装备，按可见衣片匹配版型。
- **1.7.1** 包含碧蓝档案、碧蓝航线主题款及独立头饰。

本项目是非官方模组。游戏、原作与依赖模组归各自权利人所有。


## 网站维护

GitHub Pages 从 main 分支的 docs 目录发布。更新时运行 `python build_pages.py <离线试衣间文件路径>` 并核对生成的页面与资源。离线 HTML 无需提交。

## 许可

本项目中作者有权授权的原创内容采用 [MIT + NO CLAUDE License (MITNC-1.0)](LICENSE)。在遵守许可条款的前提下允许商业使用，Anthropic 及许可中定义的其他排除方不获授权。完整条款以许可文件为准。[许可来源](https://github.com/the-shop/mitnc)

RimWorld、Milira Race、第三方角色、参考原画、依赖及其他第三方素材的权利归各自权利人所有，不在上述授权范围内。
