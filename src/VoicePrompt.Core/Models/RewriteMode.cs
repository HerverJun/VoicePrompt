namespace VoicePrompt.Core.Models;

public enum RewriteMode
{
    Normal,
    PromptBuilder,
    Todo,
    Acceptance,
    CodeReview
}

public static class RewriteModeExtensions
{
    public static string ToConfigString(this RewriteMode mode) => mode switch
    {
        RewriteMode.Normal => "normal",
        RewriteMode.PromptBuilder => "prompt_builder",
        RewriteMode.Todo => "todo",
        RewriteMode.Acceptance => "acceptance",
        RewriteMode.CodeReview => "code_review",
        _ => "normal"
    };

    public static RewriteMode FromConfigString(string? value) => value?.ToLowerInvariant() switch
    {
        "normal" => RewriteMode.Normal,
        "prompt_builder" => RewriteMode.PromptBuilder,
        "todo" => RewriteMode.Todo,
        "acceptance" => RewriteMode.Acceptance,
        "code_review" => RewriteMode.CodeReview,
        _ => RewriteMode.Normal
    };

    public static string GetDisplayName(this RewriteMode mode) => mode switch
    {
        RewriteMode.Normal => "普通整理",
        RewriteMode.PromptBuilder => "Prompt 构造",
        RewriteMode.Todo => "TODO 生成",
        RewriteMode.Acceptance => "验收 Prompt",
        RewriteMode.CodeReview => "代码审查",
        _ => "普通整理"
    };
}
