# DSH Nebula Splash

**Nebula Live 4.0.0** 把 5 秒的雷达开屏和 12 秒循环的对话背景接在一起。开屏结束后，徽章移到对话区中央并逐渐变暗，侧栏和主界面先显现，输入框随后淡入。

**[下载 4.0.0 插件与离线预览](https://github.com/saegrada/-saegrada-dsh-nebula-splash/raw/refs/heads/main/downloads/DSH-Nebula-Live-4.0.0.zip)** · [单独下载 HTML 预览](https://github.com/saegrada/-saegrada-dsh-nebula-splash/raw/refs/heads/main/live/preview.html) · [查看插件源码](live/nebula-live/) · [旧版 3.0.0](README-v3.md)

![离线预览中，旋转星环和镂空字标在输入框上方，左侧显示模拟侧栏。](assets/nebula-live.png)

*图中为离线预览。安装插件后使用 DSH 自带的侧栏、会话和输入框。*

## 先看效果

解压后用浏览器打开 `preview.html`，可以收起侧栏、调整窗口、切换到对话预览或重播开屏。预览中的文字只在当前页面显示，刷新即清空。

- 徽章随实际对话区域等比缩放。更改窗口尺寸或收放侧栏时，循环继续播放。
- 空白会话显示逐字亮起的标语和英文字幕。进入对话后，标语降低亮度，让消息更容易阅读。
- 单击开屏或按 `Esc` 跳过。窗口最小化时暂停背景，恢复窗口时继续播放。
- 动画中的频率、坐标和进度均为装饰。动效素材全部保存在本地。

## 安装到 Windows 桌面版

这是非官方社区插件。已在 DeepSeek Harness `0.3.0-rc.2` 的深色界面验证。其他版本的插件加载方式和窗口结构可能不同。

1. 从 DSH 的「应用」菜单选择「退出」。从 3.0 升级时，请先还原旧启动器修改的快捷方式，或直接打开官方客户端，避免开屏重复播放。
2. 在资源管理器地址栏打开 `%USERPROFILE%\.dsh\profiles\desktop`，备份 `cordis.patch.yml`。
3. 把解压得到的 `nebula-live` 文件夹放入 `plugins`。检查 `plugins\nebula-live\index.js` 是否存在。
4. 若已有 `nebula-live` 条目，保留一份即可。否则在 `cordis.patch.yml` 原有的顶层列表末尾追加下方配置，保留已有设置。若文件只包含空列表 `[]`，用这段内容替换它。
5. 保存后重新启动 DSH。

```yaml
- insert:
    - id: nebula-live
      name: './plugins/nebula-live/index.js'
```

**停用**时先完全退出 DSH，再移除本次新增的配置段。如果多个插件共用同一个 `insert` 列表，请只移除 `nebula-live` 的两行。保存后重新打开客户端。

## 开发与校验

运行插件无需构建。修改 [动画逻辑](live/nebula-live/stage.js)、[样式](live/nebula-live/stage.css) 或 [打字时间表](live/nebula-live/timing.json) 后，可以在仓库根目录用 Node.js 重新生成离线预览。

```powershell
Set-Location live
node build.mjs
Start-Process .\preview.html
```

[美术脚本](art/) 使用 Windows 字体。需要重新生成字形、辉光、徽章和时间表时，在仓库根目录安装 `art/requirements.txt` 中的依赖，然后运行 `python art/live_assets.py`。运行 `python art/wallpaper.py` 可单独渲染循环壁纸。

下载包 `DSH-Nebula-Live-4.0.0.zip` 的 SHA-256 校验值为

```text
625c415cf42cedc0026629904965f302c31508d02b6068b78560388add720d90
```

## 旧版独立启动器

[3.0.0 便携版和构建说明](README-v3.md) 继续保留。根目录下的 `build.ps1`、`QUICKSTART.txt` 和 `src/` 对应该版本。只需开屏的用户可以单独使用旧版。
