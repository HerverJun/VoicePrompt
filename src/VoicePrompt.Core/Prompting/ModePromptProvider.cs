using VoicePrompt.Core.Models;

namespace VoicePrompt.Core.Prompting;

public class ModePromptProvider
{
    private readonly Dictionary<RewriteMode, string> _prompts = new();

    public string GetPrompt(RewriteMode mode)
    {
        if (_prompts.TryGetValue(mode, out var prompt))
            return prompt;
        return _prompts.GetValueOrDefault(RewriteMode.Normal, string.Empty);
    }

    public void LoadPrompts(string promptsDirectory)
    {
        _prompts.Clear();

        foreach (RewriteMode mode in Enum.GetValues<RewriteMode>())
        {
            var fileName = $"{mode.ToConfigString()}.md";
            var filePath = Path.Combine(promptsDirectory, fileName);

            if (File.Exists(filePath))
            {
                _prompts[mode] = File.ReadAllText(filePath);
            }
        }

        if (!_prompts.ContainsKey(RewriteMode.Normal))
        {
            _prompts[RewriteMode.Normal] = DefaultNormalPrompt;
        }
    }

    private const string DefaultNormalPrompt = @"你是一个中文口语整理器。

用户输入是一段由语音识别得到的原始口述文本，可能包含口头禅、重复、停顿、自我修正、断句错误和逻辑跳跃。

请将其整理为一段自然、清晰、逻辑连贯的中文文本。

要求：
1. 保留用户原意。
2. 不新增用户没有表达的事实。
3. 删除口头禅、重复、无意义停顿。
4. 修正明显的语病和断句问题。
5. 保持自然表达，不要过度正式。
6. 如果用户原话很短，不要扩写。
7. 只输出整理后的正文，不要解释。";
}
