# PixelPunchPet v1.1.0

Nova 和 Swarm Bot 是一对住在桌面上的像素陪练。打字时，左右键区分别触发左右拳，空格交替出拳。能量条蓄满后，从十招里随机播放一招，连续两次不会重复。

[下载 v1.1.0](https://github.com/Lxh125/pixel-punch-pet/releases/tag/v1.1.0) · 适用于 64 位 Windows，需 .NET Framework 4.x 和 WPF。直接运行 PixelPunchPet.exe，或先解压同版本 ZIP。程序通过全局键盘钩子响应输入。

![Nova 在 Skydive 中打开降落伞](docs/preview.png)

## Nova 剧场

右键打开「Nova 剧场 · 四招试看」，可逐招播放 v1.1.0 的四段新演出。播放中按 Esc 立即回到待机。

| 招式 | 演出 |
| --- | --- |
| Skydive | 从高空平台跃下，在自由落体中展开降落伞 |
| Booster Catch | 助推器点火减速，两侧机械臂合拢回收 |
| Cold-Jet Coupe | 跑车接上 Nova，用冷气喷流完成空中翻滚 |
| Queue Slap | 编号机器人排队上场，依次送出连环掌 |

另外六招可从右键的「试看 AI 专属大招 & 彩蛋」中选择，包括蜂群自爆、蜂群飞踢、光标回收、上下文液压机、幻觉撕裂和多智能体核爆。右键还可以缩放、锁定位置或退出。

## 素材与构建

- `assets/` 包含 22 张运行时 PNG 和应用图标。替换素材时保留文件名、透明背景和画布尺寸。
- `assets-pack/` 收录原创素材总览、待机表情、战斗头部、道具与特效。
- `src/art.py` 使用 Python 3 标准库生成原始素材。运行前请备份自定义图片，生成器会重写素材。
- `src/PixelPunchPet.cs` 负责桌面交互、状态和招式调度，`src/Cinema.cs` 绘制四段剧场动画。

在安装了 .NET Framework 4.x 编译器和 WPF 的 64 位 Windows 上，从仓库根目录打开 PowerShell 运行以下命令。仓库已包含素材，构建无需 Python。

```powershell
.\build.ps1
.\dist\PixelPunchPet.exe
```
