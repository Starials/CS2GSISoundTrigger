# CS2 GSI Sound Trigger

基于 Counter-Strike 2 Game State Integration 的游戏事件音效触发工具。在 CS2 中击杀、爆头、安包、拆包、被闪等事件触发时，自动播放你自定义的音效。

**✅ VAC Safe** — GSI 是 Valve 官方对外开放的 API，仅接收游戏主动发送的 HTTP 数据，不涉及任何内存读取或 DLL 注入。

## 功能亮点

- 🎯 **50+ 游戏事件**：回合、击杀、爆头、炸弹、闪光、燃烧等全覆盖
- 🔪 **连杀递进**：支持 1~6 杀分级音效，每级独立配置
- 🔊 **音量调节**：主音量 0~200%，单项映射独立音量
- 📦 **一键导出/导入**：配置打包为 ZIP，方便分享预设
- ⌨️ **可自定义快捷键**：启停监听一键切换
- 🚀 **开箱即用**：自包含单文件发布，无需安装运行时

## 快速开始

1. 下载 `publish/CS2GSISoundTrigger.App.exe`，双击运行
2. 点击「生成GSI配置」，自动写入 CS2 目录
3. 添加事件→音效映射，点击「启动监听」
4. 进入 CS2 游戏，音效自动触发

## 开发

```bash
# 构建
dotnet build CS2GSISoundTrigger.slnx -c Release

# 发布自包含单文件
dotnet publish CS2GSISoundTrigger.App/ -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

### 技术栈

| 组件 | 技术 |
|------|------|
| 语言 | C# 12 / .NET 8.0 |
| UI | WPF + MVVM |
| GSI | CounterStrike2GSI |
| 音效 | NAudio 2.x |
| 配置 | JSON |

## 项目结构

```
CS2GSISoundTrigger.App/   # WPF 桌面应用
CS2GSISoundTrigger.Core/  # 核心业务逻辑
docs/                     # 文档
sounds/                   # 音效文件目录
```

## 许可

MIT License
