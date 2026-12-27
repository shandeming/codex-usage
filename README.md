# Codex Usage Tray

一款常驻 Windows 屏幕边缘的 Codex 额度监视器。两条竖线分别显示 **5 小时和每周的剩余额度**。双线下方常驻显示 **5 小时额度重置倒计时**。鼠标移入时展开百分比和中文倒计时，移开后自动收起。

| 贴边显示 | 鼠标悬停 |
| :---: | :---: |
| ![贴边双线下方显示 2h34](docs/images/compact.png) | ![悬停后展开，5 小时剩余 48%，2 小时 34 分后重置，每周剩余 92%](docs/images/hover.png) |

实机截图中的 `2h34` 表示距 5 小时额度重置还有约 2 小时 34 分钟。当时 5 小时额度剩余 48%，每周额度剩余 92%。

## 倒计时怎么看

- **超过 10 分钟**时显示小时和分钟，剩余时间向上取整到分钟。
- **最后 10 分钟**切换为橙色分秒显示，每秒更新。例如 `08:23` 表示还剩 8 分 23 秒。
- **到达重置时间**时显示「待更新」，并额外请求一次最新额度。实际额度以 Codex 返回的数据为准。
- **没有重置时间**时显示 `--`。可从托盘详情查看刷新状态。

倒计时根据 Codex 返回的重置时间在本机计算。常规额度查询仍为每 5 分钟一次。

## 功能与操作

| 操作 | 效果 |
| --- | --- |
| 查看侧标 | 左侧绿色为 5 小时额度，右侧紫色为每周额度。任一额度剩余不超过 20% 时，对应进度条变红。 |
| 悬停 | 展开查看 5H 和 7D 的百分比及 5H 重置倒计时。收起时尺寸为 44 × 134 个逻辑像素，随 Windows 显示缩放调整。 |
| 按住左键拖动 | 松开后自动吸附到最近的左右屏幕边缘。窗口保持置顶，下次启动时恢复位置。 |
| 右键单击侧标或托盘图标 | 选择「刷新额度」「开机自启」或「退出」。默认每 5 分钟自动刷新一次。 |
| 左键单击托盘数字 | 查看两个周期的额度、重置倒计时、刷新状态和每周用量趋势。托盘数字本身只显示每周剩余百分比。 |

额度较低时，程序会在每个重置周期内为相应额度提醒一次。详情面板的历史曲线支持复制为 PNG，也可以将记录导出为 CSV。曲线预测仅供参考。

## 安装

本分支支持 **Windows x64**，从源码构建，无需管理员权限安装本工具。以下命令在 PowerShell 中执行。

### 1. 准备环境

- 安装 [Git for Windows](https://git-scm.com/download/win) 和 [.NET 9 SDK（Windows x64）](https://dotnet.microsoft.com/download/dotnet/9.0)。编译需要 SDK，仅安装运行时不够。
- 如果还没有 Codex CLI，先安装 [Node.js](https://nodejs.org/)，再执行以下命令。已有 CLI 且已使用 ChatGPT 账号登录的用户可跳过此步。

```powershell
npm.cmd install --global @openai/codex
codex login
```

重新打开终端，确认环境。登录状态应显示使用 ChatGPT 账号登录。仅使用 API 密钥时可能无法获取订阅额度。

```powershell
git --version
dotnet --list-sdks
codex --version
codex login status
```

### 2. 编译并启动

在准备存放源码的目录中运行以下命令。程序会安装到当前用户的本地应用目录，源码目录和安装目录相互独立。

```powershell
git clone https://github.com/shandeming/codex-usage.git
Set-Location codex-usage
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\CodexUsageTray'
dotnet publish .\CodexUsageTray.csproj -c Release -r win-x64 --self-contained false -o $installDir
if ($LASTEXITCODE -ne 0) { throw '发布失败，请检查上方的构建日志。' }
Start-Process (Join-Path $installDir 'CodexUsageTray.exe')
```

首次启动后，屏幕右侧会出现双线侧标。等待首次刷新完成，再将鼠标移到侧标上确认读数。右键勾选「开机自启」即可在当前用户登录 Windows 时启动。

如果把程序复制到另一台电脑，请复制整个发布目录，并在目标电脑安装 .NET 9 **桌面运行时**（x64）和 Codex CLI，再登录自己的账号。

## 数据与隐私

程序通过本机 `codex app-server --stdio` 查询通用 Codex 额度，登录与凭据刷新由 CLI 管理。程序不直接读取 `auth.json`，也不显示具体模型的独立额度或另购点数。

本地数据保存在 `%LOCALAPPDATA%\CodexUsageTray` 下。

| 文件 | 内容 |
| --- | --- |
| `edge.txt` | 侧标停靠位置 |
| `alerts.json` | 防止重复提醒的重置时间记录 |
| `usage-history.json` | 最近 7 天的采样时间和每周剩余百分比 |

开机自启使用当前用户注册表 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `CodexUsageTray` 项。移动安装目录后，请在新位置启动程序并重新勾选自启。

## 常见问题

- **侧标显示灰点或展开后显示 `--`**。左键单击托盘数字查看错误信息。运行 `codex login status` 检查登录状态，必要时重新执行 `codex login`，然后右键刷新。若只缺一个周期，可能是服务未返回该周期的数据。
- **找不到 Codex**。在命令提示符运行 `where.exe codex`，确认 CLI 已加入 PATH。修改环境变量后退出并重新启动工具。如果设置了 `CODEX_HOME`，确认工具与终端使用相同的配置目录。
- **看不到托盘数字**。检查任务栏的隐藏图标区域。若侧标位置异常，退出工具后删除 `edge.txt`，再启动即可恢复默认位置。
- **CLI 更新后刷新失败**。本工具依赖实验性的 app-server 协议。可在源码目录运行以下自检，其中包含一次真实额度查询，需要联网并登录。

```powershell
dotnet run -c Release -- --self-test
```

## 更新与卸载

**更新**时先右键退出程序，在源码目录执行 `git pull --ff-only`，再重新执行安装步骤中从 `$installDir =` 开始的命令。程序不会自动更新。

**卸载**时先取消「开机自启」，再选择「退出」，删除 `%LOCALAPPDATA%\Programs\CodexUsageTray`。如果也要清除位置和历史记录，可另行删除 `%LOCALAPPDATA%\CodexUsageTray`。

## 来源与许可

本项目基于 [Tooblippe/codex-usage](https://github.com/Tooblippe/codex-usage) 开发。本分支新增双线贴边侧标、5 小时额度重置倒计时、悬停面板和位置记忆，将托盘菜单改为中文，并将目标框架调整为 .NET 9。项目采用 [MIT 许可证](LICENSE)。
