# DSH Nebula Splash

给 Windows 版 DeepSeek Harness 加一段 5 秒的黑白雷达开屏动画。徽章、旋转刻度和两侧扫描线随窗口大小调整。拖动窗口边缘或最大化时，圆形徽章保持正圆，四角信息和进度条会重新排布。

**[下载 Windows x64 便携版](https://github.com/saegrada/-saegrada-dsh-nebula-splash/raw/refs/heads/main/downloads/DSH-Nebula-Splash-3.0.0-win-x64.zip)** · [观看 1080p 视频](assets/dsh_boot_1080p.mp4) · [从源码构建](#从源码构建)

![黑白 DSH 雷达开屏动画。九颗星依次点亮，环形刻度旋转，底部进度条走到 100%。](assets/preview.gif)

## 快速使用

完整解压到一个当前用户可写、准备长期保留的文件夹。首次使用可以只打开预览。

| 文件 | 用法 |
| --- | --- |
| `Preview.cmd` | 单独预览，无需安装 DSH。拖动边框改变画幅，单击画面或按空格重播，按 Esc 退出。 |
| `HarnessBoot.exe` | 启动 DSH，找到主窗口后播放动画。单击画面或按 Esc 跳过，最小化会结束本次播放。 |
| `BootOptions.exe` | 可选的快捷方式开关。确认后会备份并更新当前用户的默认快捷方式，再次运行可还原。 |

需要 64 位 Windows 和 .NET Framework 4.8。启动模式按以下默认路径查找客户端。

```text
%LOCALAPPDATA%\Programs\DeepSeek Harness\DeepSeek Harness.exe
```

快捷方式开关只处理桌面根目录和开始菜单程序目录中的 `DeepSeek Harness.lnk`，且该快捷方式须直接指向上述客户端、不带参数。使用自定义目录时，可以为 `HarnessBoot.exe` 单独创建一个快捷方式。

**移动或删除便携版之前**，如果曾经启用开关，请先在原目录运行 `BootOptions.exe` 还原快捷方式。请保留它在本机产生的 `.lnk.bak` 备份，不要将备份分享给别人。

## 播放方式

- 启动器会等待主窗口最多 12 秒。未找到合适窗口时会放弃播放，客户端仍可继续启动。
- 16∶9 画幅直接使用 1920 × 1080、30 fps 的原片。其他比例分开绘制雷达、读数、水平线和进度条，标题栏保持可操作。
- 动画中的坐标、频率、版本号和加载进度均为画面元素，不读取真实位置或启动进度。
- 直接打开原客户端或从托盘恢复时不会触发此启动器。项目无需改动 DSH 安装文件或用户配置。

## 从源码构建

在 Windows x64 上准备 .NET Framework 4.8 的 C# 编译器、PowerShell 和 Python 3.11 或更高版本。在仓库根目录运行以下命令。

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\build.ps1 -Python .\.venv\Scripts\python.exe -Test
.\build\HarnessBoot.exe --preview
```

构建脚本通过 `tools/pack_frames.py` 将视频打包为 150 个可独立解码的灰度帧，再嵌入 WPF 程序。运行成品无需 Python。默认构建会检查全部帧能否解码。加上 `-Test` 会运行布局与窗口跟随测试，加上 `-Package` 会在 `downloads/` 生成便携包。

| 路径 | 内容 |
| --- | --- |
| [src/Artwork.cs](src/Artwork.cs) | 自适应布局、雷达与侧边线条绘制 |
| [src/ClientArea.cs](src/ClientArea.cs) | 客户端窗口识别、边界和 DPI 计算 |
| [src/HarnessBoot.cs](src/HarnessBoot.cs) | 启动、预览、逐帧解码与淡出 |
| [src/BootOptions.cs](src/BootOptions.cs) | 快捷方式备份与恢复 |
| [src/LayoutTest.cs](src/LayoutTest.cs) | 尺寸扫描、离屏渲染和窗口跟随测试 |
| [art/](art/) | 原始动画生成脚本和自绘字形 |

### 重新绘制动画

常规构建直接读取仓库中的 MP4。若要修改动画美术，可在具备脚本所用 Windows 字体的环境中运行以下命令。

```powershell
.\.venv\Scripts\python.exe -m pip install -r art\requirements.txt
.\.venv\Scripts\python.exe art\dsh_boot_anim.py
```

新素材会写到 `art/output/`。确认效果后可替换 `assets/dsh_boot_1080p.mp4` 和 `assets/preview.gif`，再重新构建。调整雷达或四角读数的位置时，请同步更新 `Artwork.cs` 中的裁切区域。

## 版本与校验

这是非官方社区项目。仓库内的 3.0.0 便携包未经代码签名，可以在 PowerShell 中核对下载文件的 SHA-256 值。

```powershell
Get-FileHash .\DSH-Nebula-Splash-3.0.0-win-x64.zip -Algorithm SHA256
```

```text
8ECE1AFF864D500A91C528F5A087C5872535C0BA3ED3A6407C4CC45731310E9A
```
