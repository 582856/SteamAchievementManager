# Steam 成就管理器 · 简体中文版

基于 [gibbed/SteamAchievementManager](https://github.com/gibbed/SteamAchievementManager) 的中文分支，由 jianchen 维护中文化改动，非原作者官方发行版。原项目版权和许可证保持不变。

## Vue 桌面界面

界面使用 Vue 3 与 Vuetify，自行实现 Materialize Vue 风格的纵向布局，未包含商业模板源码。部分组件沿用 [Vue Argon Dashboard 2](https://github.com/creativetimofficial/vue-argon-dashboard/tree/010fbbd18d4aa05b4a2892808bb8479ff472c4fe)（Creative Tim）的改编代码。许可见 ui/ 下的 VUETIFY-LICENSE.txt 与 ARGON-LICENSE.txt。

- 内置 [SAM 公共游戏目录](https://gib.me/sam/games.xml) 的压缩快照，启动不等待联网。目录缓存超过 24 小时后在后台更新，下次刷新或启动生效。缓存位于 %LOCALAPPDATA%\SteamAchievementManager\Catalog，priority.txt 只保存上次扫描的 App ID，优先核对并分批展示，每款游戏仍需通过当前 Steam 账号的归属检查。
- 游戏库支持封面网格和列表、收藏、最近打开、类型筛选，以及名称和 App ID 搜索。收藏和最近记录保存在本机。
- 成就页显示已解锁比例和时间，批量操作只作用于筛选结果中的可编辑项。切换页面或筛选条件会保留本次修改。
- 统计数据默认只读，勾选“启用编辑”后可修改。底栏显示待保存数量，可撤销全部或确认保存。
- Vue 3 界面通过 WebView2 在本机加载，Steam 调用由 C# 处理。无需启动网页服务；WebView2 不可用时回退到原版界面。

## 中文化内容

- 游戏选择器、成就管理窗口、菜单、按钮、工具提示、错误提示和重置确认使用简体中文。
- 游戏名称和封面优先读取 Steam 本地应用资料中的简体中文，其次为繁体中文，最后使用原文。
- 成就名称、成就描述和统计项名称依次读取简体中文、繁体中文、英文；没有译文时保留原始文本或内部 ID。
- 游戏列表支持中文名称和原文名称搜索，成就支持名称和描述搜索。
- 使用微软雅黑界面字体和中文日期、数字格式。

游戏与成就的中文内容来自 Steam 缓存中开发者提供的本地化数据。未提供中文、缓存未包含中文或仅有内部标识的条目仍会显示原文；本工具不自动机器翻译，也不会修改游戏文件或 Steam 的语言设置。游戏封面中的文字取决于开发者是否提供中文图片。

## 使用

1. 安装 .NET Framework 4.8 和 Microsoft Edge WebView2 运行时，启动 Steam 并登录账号。
2. 将程序完整解压到 Steam 安装目录以外的文件夹，保留 `ui/`、`runtimes/`、所有 DLL 和配置文件。
3. 运行 `SAM.Picker.exe`，单击游戏卡片在当前窗口管理成就，默认只显示未解锁项。返回时保留搜索、筛选和滚动位置。SAM.Game.exe 在后台维护独立的 Steam 游戏会话。
4. 勾选或取消勾选成就后，点击“保存更改”。“全部锁定”“反选”“全部解锁”作用于当前筛选列表，保存后生效；“重置”会在确认后立即执行。

列表未显示某个已拥有的游戏时，可输入 Steam 商店链接中的 App ID，点击“添加游戏”。受保护的成就和统计项仍遵循上游限制。

## 构建与验证

在 Windows 上安装 Visual Studio 2022 的 .NET 桌面开发工作负载、.NET 8 SDK 和 Node.js 22.12 或更高版本，在开发者 PowerShell 中执行：

```powershell
npm --prefix SAM.UI ci
npm --prefix SAM.UI run build
msbuild SAM.sln /restore /p:Configuration=Release /p:Platform=x86
msbuild tests/LocalizationSmoke.csproj /restore /p:Configuration=Release /p:Platform=x86
./tests/bin/x86/Release/net48/LocalizationSmoke.exe
```

开发预览：执行 `npm --prefix SAM.UI run dev`，在浏览器中打开终端显示的本地地址。预览模式使用示例数据，不连接 Steam；正式构建不包含示例数据。修改前端后先重新构建 Vue，再重新构建解决方案。主程序输出位于 `upload/`。测试使用内存中的模拟数据，不连接 Steam，也不写入账号成就或统计数据。使用 Visual Studio 的 MSBuild 构建，以支持原项目的 WinForms 图像资源。

推送到本分支后，GitHub Actions 会构建、运行本地化测试并上传 `SteamAchievementManager-zh-CN` 便携包。

## 来源与鸣谢

- 原作者：[Rick / gibbed](https://github.com/gibbed)。原始 SAM 于 2008 年发布，后续开源至 7.0 系列。
- 中文化：jianchen。
- 大部分图标来自 [Fugue Icons](https://p.yusukekamiyamane.com/)。
- 许可证见 [LICENSE.txt](LICENSE.txt)。
