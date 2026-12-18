# 小傻龙 · XiaoShaLong

一个住在 Windows 桌面上的龙公主。双击切换 Q 版和正常版，给她挑一套衣服，或让她在你学习时坐下来一起敲键盘。

**[免费下载 Windows 版](../../releases/latest)**　·　[使用指南](Project/Guide.txt)　·　[反馈问题](../../issues)

**小傻龙免费下载，所有桌宠功能都可以免费使用。** 本地互动无需登录。可选的联网聊天使用你自己的账号或 API，可能消耗额度或产生费用。

![小傻龙 4.0.0 控制中心，显示实验室白大褂和角色大小、置顶与动作设置](docs/control-center.png)

## 选一个版本开始

需要 Windows 10 或 11，以及 .NET Framework 4.8。新用户默认使用本地互动，无需登录。

| 版本 | 下载文件 | 怎么用 |
| --- | --- | --- |
| 安装版 | `XiaoShaLong-4.0.0.msi` | 双击安装，之后从开始菜单或桌面快捷方式打开 |
| 便携版 | `XiaoShaLong-4.0.0-portable.zip` | 解压后运行 `小傻龙.exe` |

两个版本共用本机存档。升级或切换版本前，先在托盘菜单中选择「退出小傻龙」。下载页上由 GitHub 自动生成的 Source code 压缩包不能直接运行。

## 试试这些操作

- **摸头和变身**　单击头部看她的反应，双击角色切换形态。滚动鼠标滚轮可以调大小。
- **换装**　右键打开衣橱，在两个形态下试穿六套服装，点「穿上这套」保存。
- **学习陪伴**　在控制中心的「陪伴」页开启工作陪伴、休息提醒或全屏避让。主动陪伴默认关闭。
- **找回角色**　单击系统托盘里的龙头像打开控制中心，双击让她回到主屏幕右下角。关闭控制中心后，桌宠会继续运行。

## 自愿支持

喜欢小傻龙的话，可以在[爱发电](https://afdian.com/a/xiaoshalong)请她吃点零食。打赏完全自愿，所有人用到的功能都一样。打赏不会增加 ChatGPT 或 API 额度。

## 聊天和数据

本地互动可以离线使用。联网聊天需要自行配置。ChatGPT 对话模式依赖本机带 Codex 命令行组件的客户端和用户自己的登录状态，会使用该账号的额度。也可以连接 OpenAI、DeepSeek、兼容接口或本机 Ollama。使用远程 API 可能产生费用，测试连接也会发送请求。

启用聊天后，请注意所选服务会接收对话内容。API 模式默认不附带历史和长期记忆。启用主动陪伴时，程序会在本机根据前台进程名、窗口尺寸和空闲时间判断场景。

存档位于 `%LOCALAPPDATA%\XiaoShaLong\TwinDragon`，卸载后会保留。反馈问题时，请说明 Windows 版本、操作步骤和实际现象，避免上传个人存档、密钥和聊天记录。

## 核对下载文件

4.0.0 版没有数字签名。请从本仓库的 Releases 下载，并保持 Windows 安全保护开启。在下载目录打开 PowerShell，可用以下命令计算文件的 SHA-256，与同一版本中的 `SHA256SUMS.txt` 核对。

```powershell
Get-FileHash .\XiaoShaLong-4.0.0.msi -Algorithm SHA256
Get-FileHash .\XiaoShaLong-4.0.0-portable.zip -Algorithm SHA256
```

## 从源码构建

在装有 .NET Framework 4.8 和 WPF 的 Windows 上，从仓库根目录打开 Windows PowerShell，运行以下命令。

```powershell
.\Project\Build.ps1 -Verify -Installer
```

脚本调用系统的 C# 编译器，运行自检并在 `Project\out` 生成可执行文件和 MSI，不会自动安装。仅构建桌宠可运行 `.\Project\Build.ps1`。详见 [工程结构与构建说明](Project/README.txt)。
