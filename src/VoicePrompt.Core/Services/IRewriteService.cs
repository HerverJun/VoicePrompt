using VoicePrompt.Core.Models;

namespace VoicePrompt.Core.Services;

public interface IRewriteService
{
    Task<RewriteResult> RewriteAsync(string rawTranscript, RewriteMode mode, CancellationToken ct = default);
}
