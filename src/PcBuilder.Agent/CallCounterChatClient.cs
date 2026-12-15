using Microsoft.Extensions.AI;

namespace PcBuilder.Agent;

/// <summary>
/// Counts LLM round-trips and tokens per user turn (each tool step = one more call re-sending the prompt).
/// The token count feeds the per-task token budget (criterion 6) in StepTracker.
/// </summary>
public sealed class CallCounterChatClient(IChatClient inner) : DelegatingChatClient(inner)
{
    public int Calls { get; private set; }
    public long Tokens { get; private set; }
    public void Reset() { Calls = 0; Tokens = 0; }

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        Calls++;
        var response = await base.GetResponseAsync(messages, options, cancellationToken);
        Tokens += response.Usage?.TotalTokenCount ?? (response.Usage?.InputTokenCount ?? 0) + (response.Usage?.OutputTokenCount ?? 0);
        return response;
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Calls++;
        await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken))
        {
            foreach (var u in update.Contents.OfType<UsageContent>())
                Tokens += u.Details.TotalTokenCount ?? (u.Details.InputTokenCount ?? 0) + (u.Details.OutputTokenCount ?? 0);
            yield return update;
        }
    }
}
