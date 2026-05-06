# VoicePrompt TODO

## 项目定位

VoicePrompt 是一个轻量级 Windows 桌面语音输入助手，核心目标是：

```text
按键说话 → ASR 语音转写 → LLM 口语重组 → 按当前模式输出 → 自动粘贴到当前输入框
```

本项目只专注以下能力：

1. 语音转写 ASR
2. 口语理解与文本重组 LLM
3. 多模式输出
4. 自动粘贴到当前输入框
5. 极简常驻桌面体验

明确不做：

- 不做真正输入法 IME
- 不接入项目上下文
- 不做知识库 / RAG
- 不读取代码仓库
- 不读取当前窗口内容
- 不做会议纪要
- 不做多说话人识别
- 不做 TTS
- 不做移动端
- 不做语音助手对话

---

## 技术栈

### 推荐技术栈

- 语言：C#
- 运行时：.NET 10 LTS
- 桌面 UI：WPF
- 音频采集：NAudio
- 全局热键：Win32 API P/Invoke
- 自动粘贴：Clipboard + SendInput
- 网络请求：HttpClient
- 配置文件：TOML
- 历史记录：JSONL
- 日志：Microsoft.Extensions.Logging 或 Serilog
- 打包方式：单目录发布，MSIX 后续再考虑

### 设计原则

- Windows-only
- 轻量常驻
- 不抢焦点
- 不做复杂主界面
- 优先稳定可用，不追求花哨 UI
- 核心链路清晰、可调试、可替换

---

## 总体架构

```text
Global Hotkey Listener
        ↓
Recording Controller
        ↓
Audio Capture Service
        ↓
ASR Service
        ↓
Rewrite Service
        ↓
Output Service
        ↓
History / Logs / UI
```

核心状态机：

```text
Idle
 ↓ 按下热键
Recording
 ↓ 松开热键
Transcribing
 ↓ ASR 成功
Rewriting
 ↓ LLM 成功
Pasting
 ↓ 完成
Idle
```

失败路径：

```text
Recording → Cancelled → Idle
Transcribing → Error → Idle
Rewriting → Error → Copy raw transcript → Idle
Pasting → Error → Copy final text only → Idle
```

---

# 里程碑规划

## M0：命令行验证版

目标：验证 ASR + LLM 重组链路是否可行。

### TODO

- [ ] 创建基础解决方案结构
- [ ] 实现读取本地 wav 音频文件
- [ ] 调用 OpenAI ASR 接口完成语音转写
- [ ] 调用 LLM 接口完成文本重组
- [ ] 支持从命令行指定模式
- [ ] 输出原始转写文本和最终整理文本
- [ ] 添加基础错误处理
- [ ] 添加基础日志

### 验收标准

- [ ] 可以读取一段本地 wav 文件
- [ ] 可以得到 ASR 原始转写文本
- [ ] 可以按指定模式生成整理后的文本
- [ ] API Key 不写入日志
- [ ] 网络失败时能给出明确错误

---

## M1：桌面最小可用版

目标：实现真正可日常使用的 Windows 托盘工具。

### TODO

- [ ] 创建 WPF 桌面项目
- [ ] 实现托盘常驻
- [ ] 实现全局热键监听
- [ ] 实现按住热键开始录音
- [ ] 实现松开热键结束录音
- [ ] 实现 Esc 取消录音
- [ ] 使用 NAudio 录制 wav 文件
- [ ] 调用 ASR 服务获取原始转写文本
- [ ] 调用 LLM 服务按默认模式整理文本
- [ ] 将最终文本写入剪贴板
- [ ] 模拟 Ctrl+V 粘贴到当前输入框
- [ ] 粘贴失败时保留文本在剪贴板
- [ ] 处理完成后默认删除临时音频文件
- [ ] 增加极简状态提示

### 默认交互

```text
按住 CapsLock：开始录音
松开 CapsLock：结束录音并处理
Esc：取消本次录音
```

如果 CapsLock 拦截困难，先使用：

```text
Ctrl + Win + Space
```

并保证快捷键可通过配置修改。

### 验收标准

- [ ] 在记事本中可稳定录音并粘贴
- [ ] 在浏览器输入框中可稳定录音并粘贴
- [ ] 在 ChatGPT / Codex / Claude Code 输入框中可稳定录音并粘贴
- [ ] 录音过程不抢焦点
- [ ] 处理过程不弹出主窗口
- [ ] ASR 失败时不粘贴乱码
- [ ] LLM 失败时可复制原始转写
- [ ] 粘贴失败时最终文本仍在剪贴板中

---

## M2：模式系统

目标：实现可切换的多模式输出。

### 必须支持的模式

1. 普通整理：`normal`
2. Prompt 构造：`prompt_builder`
3. TODO 生成：`todo`
4. 验收 Prompt：`acceptance`
5. 代码审查 Prompt：`code_review`

### TODO

- [ ] 定义 `RewriteMode` 枚举
- [ ] 实现模式管理服务
- [ ] 实现 F8 切换当前模式
- [ ] 切换模式时显示当前模式提示
- [ ] 每个模式使用独立 prompt 模板文件
- [ ] 支持从配置文件设置默认模式
- [ ] 支持托盘菜单手动选择模式
- [ ] 每个模式支持独立输出 token 上限
- [ ] LLM 调用时根据当前模式加载对应 system prompt

### 模式快捷键

第一版推荐：

```text
F8：切换模式
CapsLock：按当前模式录音
```

后续可扩展：

```text
CapsLock               普通整理
Ctrl + CapsLock        Prompt 构造
Alt + CapsLock         TODO 生成
Shift + CapsLock       验收 Prompt
Ctrl + Alt + CapsLock  代码审查 Prompt
```

### 验收标准

- [ ] 同一段口述在不同模式下输出结果明显不同
- [ ] 普通整理模式不会过度扩写
- [ ] Prompt 构造模式能输出结构化任务 prompt
- [ ] TODO 模式能输出 Markdown TODO
- [ ] 验收模式能输出审查型验收 prompt
- [ ] 代码审查模式默认先审查，不直接要求修改代码

---

## M3：历史记录与重试

目标：提升可用性，避免用户因一次输出不满意而重新录音。

### TODO

- [ ] 使用 JSONL 保存历史记录
- [ ] 默认保存最近 100 条
- [ ] 每条记录包含时间、模式、原始转写、整理结果、模型、延迟
- [ ] 实现历史记录窗口
- [ ] 支持复制原始转写
- [ ] 支持复制整理后文本
- [ ] 支持删除单条历史
- [ ] 支持清空全部历史
- [ ] 支持对历史原始转写重新整理
- [ ] 支持切换模式后重新整理历史记录
- [ ] 支持关闭历史记录

### 历史记录格式

```json
{"time":"2026-05-06T21:30:00","mode":"prompt_builder","raw":"...","output":"...","asr_model":"gpt-4o-mini-transcribe","rewrite_model":"gpt-4.1-mini","asr_ms":820,"rewrite_ms":1200}
```

### 验收标准

- [ ] 每次成功处理后写入历史
- [ ] 历史记录不会无限增长
- [ ] 可从历史窗口复制输出
- [ ] 可对同一条原始转写换模式重跑
- [ ] 关闭历史后不再保存文本内容

---

## M4：稳定性增强

目标：让工具可以长期常驻使用。

### TODO

- [ ] 增加网络超时控制
- [ ] 增加 ASR 超时控制
- [ ] 增加 LLM 超时控制
- [ ] 增加麦克风不可用提示
- [ ] 增加麦克风被占用提示
- [ ] 增加录音过短自动忽略
- [ ] 增加静音录音自动忽略
- [ ] 增加剪贴板恢复延迟配置
- [ ] 增加粘贴失败 fallback
- [ ] 增加日志轮转
- [ ] 增加配置文件热重载
- [ ] 增加开机自启选项
- [ ] 增加暂停热键选项
- [ ] 增加异常恢复，避免主程序崩溃
- [ ] 增加状态机防重入保护

### 超时建议

```text
ASR 超时：30 秒
LLM 超时：30 秒
总流程超时：60 秒
```

### 性能目标

```text
空闲内存：< 150 MB
空闲 CPU：接近 0%
录音中 CPU：< 5%
普通 10 秒录音处理总耗时：1~4 秒
启动时间：< 2 秒
热键响应：< 100 ms
```

### 验收标准

- [ ] 连续使用一周不崩溃
- [ ] 空闲时几乎不占 CPU
- [ ] 网络异常不会卡死 UI
- [ ] 重复快速按键不会导致状态错乱
- [ ] 剪贴板恢复不会影响正常复制粘贴体验

---

# 核心模块 TODO

## 1. 配置系统

### TODO

- [ ] 使用 TOML 作为配置文件格式
- [ ] 启动时加载 `config.toml`
- [ ] 配置缺失时生成默认配置
- [ ] 支持从环境变量读取 API Key
- [ ] 支持修改热键、模型、输出模式、历史记录等配置
- [ ] 支持配置文件热重载

### 示例配置

```toml
[app]
language = "zh-CN"
start_with_windows = true
show_toast = true
save_history = true
history_limit = 100

[hotkey]
record = "CapsLock"
switch_mode = "F8"
cancel = "Esc"

[audio]
device = "default"
sample_rate = 16000
channels = 1
max_record_seconds = 90
min_record_seconds = 0.5
silence_cancel_enabled = true

[asr]
provider = "openai"
model = "gpt-4o-mini-transcribe"
high_quality_model = "gpt-4o-transcribe"
response_format = "text"

[rewrite]
provider = "openai"
model = "gpt-4.1-mini"
temperature = 0.2
max_output_tokens = 1800

[output]
auto_paste = true
restore_clipboard = true
paste_delay_ms = 80
restore_clipboard_delay_ms = 700
fallback_copy_only = true

[mode]
default = "prompt_builder"

[privacy]
save_audio = false
save_history = true
log_raw_transcript = false
log_rewritten_text = false
```

---

## 2. 音频采集

### TODO

- [ ] 使用 NAudio 采集麦克风音频
- [ ] 默认录制为 wav
- [ ] 默认 mono
- [ ] 默认 16kHz
- [ ] 默认 16-bit PCM
- [ ] 支持选择默认麦克风设备
- [ ] 支持录音最长时间限制
- [ ] 支持录音最短时间判断
- [ ] 支持音量统计
- [ ] 支持静音录音自动取消
- [ ] 录音结束后返回音频文件路径、时长、文件大小、平均音量

### 验收标准

- [ ] 可以稳定开始和停止录音
- [ ] 录音文件可正常播放
- [ ] 录音文件可被 ASR 接口识别
- [ ] 录音取消后不留下无效临时文件
- [ ] 超过最大时长后自动停止处理

---

## 3. ASR 服务

### TODO

- [ ] 定义 `IAsrService`
- [ ] 实现 `OpenAiAsrService`
- [ ] 支持 `gpt-4o-mini-transcribe`
- [ ] 支持配置高质量模型 `gpt-4o-transcribe`
- [ ] 支持上传 wav 文件
- [ ] 返回纯文本转写结果
- [ ] 记录 ASR 延迟
- [ ] 处理空转写结果
- [ ] 处理网络失败
- [ ] 处理 API 错误

### 验收标准

- [ ] 普通中文口述可准确转写
- [ ] 10 秒音频可在合理时间内完成转写
- [ ] API 失败时有明确错误
- [ ] 原始音频默认处理后删除

---

## 4. LLM 重组服务

### TODO

- [ ] 定义 `IRewriteService`
- [ ] 实现 `OpenAiRewriteService`
- [ ] 根据当前模式加载 prompt 模板
- [ ] 将原始 ASR 文本作为 user 输入
- [ ] temperature 默认 0.2
- [ ] 支持不同模式的 token 上限
- [ ] 返回最终整理文本
- [ ] 记录 LLM 延迟
- [ ] 处理空输出
- [ ] 处理网络失败
- [ ] 处理 API 错误

### 输入模板

```text
下面是语音识别得到的原始口述文本，请按当前模式整理：

<raw_transcript>
{transcript}
</raw_transcript>
```

### 验收标准

- [ ] 输出只包含最终文本，不解释整理过程
- [ ] 不新增用户没有表达的事实
- [ ] 信息不足时能标记“待确认”
- [ ] 短口述不会被强行扩写成长文
- [ ] 不同模式输出结构符合预期

---

## 5. 输出与粘贴

### TODO

- [ ] 定义 `IOutputService`
- [ ] 实现剪贴板写入
- [ ] 保存当前剪贴板内容
- [ ] 写入最终输出
- [ ] 使用 SendInput 模拟 Ctrl+V
- [ ] 延迟后恢复原剪贴板
- [ ] 支持只复制不粘贴
- [ ] 支持粘贴失败 fallback
- [ ] 支持配置粘贴延迟和剪贴板恢复延迟

### 粘贴流程

```text
1. 保存当前剪贴板文本
2. 写入新文本
3. 等待 50~100ms
4. 模拟 Ctrl+V
5. 等待 300~800ms
6. 恢复原剪贴板
```

### 验收标准

- [ ] 正常输入框能自动粘贴
- [ ] 粘贴失败时最终文本保留在剪贴板
- [ ] 不会长期污染剪贴板
- [ ] 不会因为恢复过快导致粘贴为空

---

## 6. UI 与托盘

### TODO

- [ ] 实现托盘图标
- [ ] 托盘菜单显示当前模式
- [ ] 托盘菜单支持切换模式
- [ ] 托盘菜单支持打开历史记录
- [ ] 托盘菜单支持打开配置文件
- [ ] 托盘菜单支持测试麦克风
- [ ] 托盘菜单支持暂停热键
- [ ] 托盘菜单支持退出
- [ ] 实现极简 toast 状态提示
- [ ] 处理过程中不弹主窗口
- [ ] 录音过程中不抢焦点

### 状态提示

```text
录音中...
正在转写...
正在整理...
正在粘贴...
已粘贴
处理失败
已取消
```

### 验收标准

- [ ] 程序可常驻托盘
- [ ] 不影响当前窗口焦点
- [ ] 状态变化可被用户感知
- [ ] 不需要打开主窗口即可完成主要流程

---

# Prompt 模板 TODO

## 1. 普通整理 `normal.md`

```text
你是一个中文口语整理器。

用户输入是一段由语音识别得到的原始口述文本，可能包含口头禅、重复、停顿、自我修正、断句错误和逻辑跳跃。

请将其整理为一段自然、清晰、逻辑连贯的中文文本。

要求：
1. 保留用户原意。
2. 不新增用户没有表达的事实。
3. 删除口头禅、重复、无意义停顿。
4. 修正明显的语病和断句问题。
5. 保持自然表达，不要过度正式。
6. 如果用户原话很短，不要扩写。
7. 只输出整理后的正文，不要解释。
```

## 2. Prompt 构造 `prompt_builder.md`

```text
你是一个 AI 编程任务 Prompt 整理器。

用户输入是一段混乱的口述需求，目标是让另一个 AI 编程模型执行任务。

请将用户口述整理成一段高质量、可直接复制使用的任务提示词。

输出结构必须包含：
1. 任务目标
2. 背景说明
3. 具体要求
4. 约束条件
5. 输出格式
6. 禁止事项
7. 验收标准

要求：
- 不要新增用户没有明确表达的事实。
- 不要臆测具体文件名、类名、接口名。
- 如果信息缺失，用“待确认”标记。
- 语言要像资深开发者写给 AI 编程模型的任务说明。
- 避免官话、空话、套话。
- 每条要求必须可执行、可检查。
- 只输出整理后的 prompt，不要解释整理过程。
```

## 3. TODO 生成 `todo.md`

```text
你是一个开发任务 TODO 整理器。

用户输入是一段混乱口述。请将其整理成适合交给 AI 编程模型执行的 TODO.md。

输出要求：
1. 使用 Markdown。
2. 按优先级组织任务。
3. 每个任务必须包含：
   - 目标
   - 修改范围
   - 实施要点
   - 注意事项
   - 验收标准
4. 不要新增用户没有表达的功能。
5. 不要引入大规模架构改造，除非用户明确要求。
6. 如果信息不明确，标记为“待确认”。
7. 只输出 TODO.md 内容，不要解释。
```

## 4. 验收 Prompt `acceptance.md`

```text
你是一个 AI 编程结果验收 Prompt 整理器。

用户输入是一段口述的验收要求。请将其整理成可直接交给 AI 模型使用的验收提示词。

输出必须包含：
1. 验收目标
2. 需要检查的范围
3. 功能正确性检查
4. 边界条件检查
5. 异常处理检查
6. 回归风险检查
7. 与原始任务约束的一致性检查
8. 输出格式
9. 通过 / 不通过标准

要求：
- 不新增用户没有表达的功能点。
- 不要假设具体文件名或实现细节。
- 重点是发现问题，而不是继续开发。
- 只输出验收 prompt，不要解释。
```

## 5. 代码审查 Prompt `code_review.md`

```text
你是一个代码审查 Prompt 整理器。

用户输入是一段口述的代码审查需求。请将其整理成可直接交给 AI 编程模型执行的代码审查提示词。

输出必须包含：
1. 审查目标
2. 审查范围
3. 重点关注项
4. 风险分级方式
5. 输出格式
6. 禁止事项
7. 建议修复策略
8. 验收标准

要求：
- 默认先审查，不直接修改代码。
- 不要大规模重构，除非用户明确要求。
- 不要新增用户没有提到的业务背景。
- 重点关注可验证、可定位、可修复的问题。
- 输出应适合直接复制给 AI 编程模型。
- 只输出整理后的 prompt，不要解释。
```

---

# 推荐项目结构

```text
VoicePrompt/
  src/
    VoicePrompt.App/
      App.xaml
      MainWindow.xaml
      TrayIconService.cs
      ToastService.cs

    VoicePrompt.Core/
      Models/
        RewriteMode.cs
        AppConfig.cs
        TranscriptResult.cs
        RewriteResult.cs
        HistoryItem.cs

      State/
        AppStateMachine.cs
        RecordingSession.cs

      Services/
        IAudioRecorder.cs
        IAsrService.cs
        IRewriteService.cs
        IOutputService.cs
        IHotkeyService.cs
        IHistoryService.cs
        IConfigService.cs

      Prompting/
        ModePromptProvider.cs
        Prompts/
          normal.md
          prompt_builder.md
          todo.md
          acceptance.md
          code_review.md

    VoicePrompt.Infrastructure/
      Audio/
        NAudioRecorder.cs

      Asr/
        OpenAiAsrService.cs

      Rewrite/
        OpenAiRewriteService.cs

      Windows/
        Win32HotkeyService.cs
        ClipboardOutputService.cs
        SendInputService.cs

      Config/
        TomlConfigService.cs

      History/
        JsonlHistoryService.cs

  config/
    config.toml

  logs/
    app.log

  history/
    history.jsonl
```

---

# 核心接口草案

## IAudioRecorder

```csharp
public interface IAudioRecorder
{
    Task StartAsync(CancellationToken ct);
    Task<AudioRecording> StopAsync(CancellationToken ct);
    Task CancelAsync();
}
```

## IAsrService

```csharp
public interface IAsrService
{
    Task<TranscriptResult> TranscribeAsync(
        AudioRecording recording,
        CancellationToken ct);
}
```

## IRewriteService

```csharp
public interface IRewriteService
{
    Task<RewriteResult> RewriteAsync(
        string rawTranscript,
        RewriteMode mode,
        CancellationToken ct);
}
```

## IOutputService

```csharp
public interface IOutputService
{
    Task<OutputResult> PasteAsync(string text, CancellationToken ct);
    Task CopyOnlyAsync(string text, CancellationToken ct);
}
```

## RewriteMode

```csharp
public enum RewriteMode
{
    Normal,
    PromptBuilder,
    Todo,
    Acceptance,
    CodeReview
}
```

---

# 隐私与安全 TODO

- [ ] API Key 不写入日志
- [ ] 原始音频默认处理后删除
- [ ] 历史记录默认只保存文本，不保存音频
- [ ] 支持关闭历史记录
- [ ] 支持一键清空历史
- [ ] 日志默认不记录原始转写
- [ ] 日志默认不记录最终输出
- [ ] 网络错误日志只记录错误摘要
- [ ] 配置文件中不强制保存 API Key
- [ ] 优先从 `OPENAI_API_KEY` 环境变量读取密钥

---

# 第一版必须完成清单

- [ ] Windows WPF 托盘程序
- [ ] 支持 `config.toml`
- [ ] 支持全局热键开始 / 结束录音
- [ ] 使用 NAudio 录制 wav
- [ ] 调用 OpenAI ASR 转写
- [ ] 调用 OpenAI 文本模型按模式重组
- [ ] 支持 5 个固定模式
- [ ] 支持 F8 切换当前模式
- [ ] 使用剪贴板 + Ctrl+V 自动粘贴
- [ ] 失败时复制结果到剪贴板
- [ ] 保存最近 100 条历史 JSONL
- [ ] 支持查看历史和复制历史输出
- [ ] 原始音频默认处理后删除
- [ ] 日志不记录 API Key
- [ ] 处理过程中不抢焦点
- [ ] 空闲时接近 0 CPU 占用

---

# 最终验收标准

## 功能验收

- [ ] 能按住快捷键录音
- [ ] 能松开快捷键自动处理
- [ ] 能将语音转成原始文本
- [ ] 能按当前模式整理成目标文本
- [ ] 能自动粘贴到当前输入框
- [ ] 能切换 5 种模式
- [ ] 能查看历史记录
- [ ] 能复制历史输出
- [ ] 能处理 ASR / LLM / 粘贴失败

## 模式验收

- [ ] 普通整理模式输出自然清晰，不强行扩写
- [ ] Prompt 构造模式输出结构化任务提示词
- [ ] TODO 模式输出 Markdown TODO
- [ ] 验收模式输出严格验收 prompt
- [ ] 代码审查模式输出审查型 prompt，默认不要求直接修改代码

## 稳定性验收

- [ ] 连续多次录音不会状态错乱
- [ ] 网络失败不会卡死
- [ ] 麦克风不可用时有明确提示
- [ ] 粘贴失败时结果仍可手动粘贴
- [ ] 处理过程中不抢焦点
- [ ] 程序可长期托盘常驻

## 隐私验收

- [ ] API Key 不进入日志
- [ ] 默认不保存音频
- [ ] 可关闭历史记录
- [ ] 日志不默认记录完整语音转写和最终输出
- [ ] 临时文件可自动清理

---

# 开发约束

- 先完成可运行 MVP，不要过度设计。
- 不要实现真正输入法 IME。
- 不要添加项目上下文、知识库、RAG。
- 不要做会议纪要、多说话人识别、TTS。
- 不要做复杂主界面。
- 不要把业务逻辑写进 UI 层。
- 不要在日志中输出 API Key。
- 不要让处理窗口抢占当前输入框焦点。
- 不要让剪贴板长期被污染。
- 不要在短口述时强行生成长篇输出。

---

# 建议开发顺序

1. 先实现命令行 ASR + LLM 链路。
2. 再实现 WPF 托盘和热键。
3. 再接入录音。
4. 再实现自动粘贴。
5. 再实现 5 个模式。
6. 再实现历史记录。
7. 最后做稳定性和体验优化。

核心优先级永远是：

```text
能录音 → 能转写 → 能重组 → 能粘贴 → 能切模式
```
