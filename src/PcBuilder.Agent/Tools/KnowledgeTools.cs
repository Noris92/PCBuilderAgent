using System.ComponentModel;
using PcBuilder.Agent.Rag;

namespace PcBuilder.Agent.Tools;

/// <summary>
/// Tool 3: SearchKnowledgeBase - RAG retrieval exposed as a TOOL (not injected every turn).
/// Why a tool: most turns (pick parts, export, memory) need no background knowledge; injecting
/// 3 chunks every turn would cost ~600 tokens per LLM call for nothing (criterion 6). The agent
/// calls it only for "why / what is / is X enough" questions.
/// </summary>
public sealed class KnowledgeTools(KnowledgeBase knowledge, int maxCharsPerHit = 450)
{
    // Compact tool results (criterion 6): ~110 tokens per chunk instead of the full ~900-char chunk.

    public sealed record KnowledgeHit(string Cite, string Url, string Text);

    [Description("Search the hardware knowledge base (GPU/CPU generations, RAM, PSU, cooling, upscaling, monitors). Cite results as [Cite].")]
    public async Task<List<KnowledgeHit>> SearchKnowledgeBaseAsync(
        [Description("Focused query, e.g. 'DDR5 vs DDR4 latency'")] string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];
        var hits = await knowledge.SearchAsync(query.Length > 200 ? query[..200] : query);
        return hits.Select(h => new KnowledgeHit(h.Citation, h.Url,
            h.Text.Length <= maxCharsPerHit ? h.Text : h.Text[..maxCharsPerHit] + "…")).ToList();
    }
}
