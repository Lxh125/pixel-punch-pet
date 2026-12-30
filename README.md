# 🥊 PixelPunchPet

> **反 Bongo Cat 像素格斗解压桌宠** — 别人打字是小猫拍键盘，你打字是两只 16-bit 橙色拳套左右开弓狂锤目标，蓄满气自动召唤 **9 机 Swarm 蜂群空降群殴 + 双随机 K.O. 终结技**！

![PixelPunchPet Live Preview](docs/preview.png)

## ✨ 特性

- **纯单文件免安装（~2.9 MB）**：基于 Windows 原生 `.NET Framework 4.x WPF` 编译，全部 22 张透明像素图内嵌进单个 `.exe`，**零外部依赖、零联网、零写盘、零音效**，办公室低调解压。
- **Live2D 式头身分离受击**：固定深蓝西装领口 + 独立颈部弹簧甩头 + 专属像素级脸颊砸凹受击帧 + 街机卡肉顿帧。
- **纯键盘全局触发**：
  - 左半区键盘 → 左记重勾拳；右半区键盘 → 右记重勾拳；空格键 → 左右交替。
  - 按 `Backspace` 删字 → 触发 0.5 秒歪嘴嘲讽彩蛋。
  - 停手 3 秒 → 自动切回搓手谄媚 / 微笑 / 开心待机并缓慢回血。
- **20 连击自动触发 `CLAWD SWARM!!` 超必杀**：
  1. **入场集结**：5 道橙色光柱空降，9 只格斗像素小机器人 Q 弹落地半圆包围。
  2. **斜切特写 + 蜂群群殴**：32 连击漫天星芒狂轰，血条带延迟红血动态扣减。
  3. **50% / 50% 双随机终结 K.O.**：
     - **💣 方式 1（自爆 K.O.）**：同伴吓得四散逃跑，1 只小机器人贴脸变红膨胀自爆，炸出橙色蘑菇云与焦黑冒烟熊猫眼。
     - **🦶 方式 2（飞踢上天）**：领队燃焰骑士飞踢一脚把目标旋转踢飞出天际「叮✨」变星芒，5 只开心小机器人排排站蹦迪后目标掉回原位滑跪。
- **极简桌面交互**：透明无边框置顶；左键拖拽换位置；**右键菜单**支持 75%/90%/115% 缩放、锁定位置、一键试看两种 K.O.、退出。

---

## 🚀 直接下载使用

前往右侧 **[Releases](../../releases)** 下载 `PixelPunchPet.exe`（或 `.zip` 解压后），在 Windows 10 / 11 上直接双击即可运行。

> 若首次运行弹出 Windows SmartScreen 提示“已保护你的电脑”，点击 **「更多信息 → 仍要运行」** 即可（自编译开源程序未购买商业代码签名）。

---

## 🛠️ 二次开发与 5 秒换皮教程

本项目专为**零门槛换皮与二次开发**设计，无需安装 Visual Studio、Python 或 Node.js，Windows 自带编译器即可一键打包成单文件 `.exe`！

### 1. 目录结构

```text
pixel-punch-pet/
├── src/PixelPunchPet.cs     # 完整单文件 C# WPF 60fps 源码
├── assets/                  # 22 张运行时透明 PNG + app.ico（换皮改这里！）
├── assets-pack/             # 完整素材参考包（3 张原图 + 6 角度 + 10 表情 + 特效件）
├── build.ps1                # 一键编译脚本（把 assets/ 内嵌打包成单文件 exe）
└── docs/preview.png         # 实机预览图
```

### 2. 换皮肤 / 改角色（5 秒完成）

1. 直接替换 `assets/` 下对应名称的透明 PNG（参考 `assets-pack/` 的尺寸与构图）：
   - `expr-fawning.png` / `expr-happy.png` / `expr-laughing.png` — 待机表情
   - `rig-suit.png` — 固定不动的前景肩膀层
   - `head-furious.png` / `head-hysterical.png` / `head-blackeye.png` / `head-confused.png` — 战斗与战损头部层
   - `head-impact-r.png` / `head-impact-l.png` / `head-impact-up.png` — 挨拳受击帧
   - `sf-glove-orange.png` / `clawd-fighter.png` / `clawd-kicker.png` / `clawd-happy.png` — 拳套与小机器人
   - `app.ico` & `app-icon.png` — 桌面与任务栏图标
2. 如需修改角色名、血条文字、连击触发次数（默认 `_power + 5.0` 即 20 下满气），直接编辑 `src/PixelPunchPet.cs`。
3. 在 PowerShell 运行一键打包：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

生成的全新单文件免安装程序会自动输出到 `dist\PixelPunchPet.exe`！

---

## ⚠️ Disclaimer / 免责声明

This project is a purely fictional, fan-made parody desktop toy created for entertainment, decompression, and open-source learning / modding purposes only. It is not affiliated with, endorsed by, or associated with any company or individual. All code is released under the [MIT License](LICENSE).
