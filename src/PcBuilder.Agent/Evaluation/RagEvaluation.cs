using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using PcBuilder.Agent.Rag;

namespace PcBuilder.Agent.Evaluation;

/// <summary>
/// RAG evaluation (criterion 1) on Data/eval/rag-questions.json (question, expected document(s),
/// answer keywords). Reports recall@1/3/5 and MRR for vector-only (baseline), keyword-only (BM25)
/// and hybrid (the improvement), plus the rate of correct answers generated from the top-3 hybrid
/// chunks (answer contains an expected keyword - programmatic check, no LLM judge).
/// </summary>
public static class RagEvaluation
{
    private sealed record Raw(string Id, string Question, List<string> ExpectedDocs, List<string> AnswerKeywords);

    public static async Task RunAsync(IConfiguration config, IEmbeddingGenerator<string, Embedding<float>> embedder, IChatClient chat)
    {
        var baseDir = AppContext.BaseDirectory;
        var kb = new KnowledgeBase(embedder, Path.Combine(baseDir, config["Rag:KnowledgeFolder"] ?? "Data/knowledge"), 5,
            Path.Combine(baseDir, "rag-embeddings.cache"));
        await kb.LoadAsync();
        var questions = JsonSerializer.Deserialize<List<Raw>>(
            File.ReadAllText(Path.Combine(baseDir, "Data", "eval", "rag-questions.json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        var sb = new StringBuilder();
        sb.AppendLine($"# RAG evaluation ({DateTime.Now:yyyy-MM-dd HH:mm})");
        sb.AppendLine();
        sb.AppendLine($"Corpus: {kb.DocumentCount} documents, {kb.Chunks.Count} chunks (max {KnowledgeBase.MaxChunkChars} chars, section-aware), {kb.DuplicatesRemoved} duplicate chunks removed. Questions: {questions.Count}.");
        sb.AppendLine();
        sb.AppendLine("| Retrieval | recall@1 | recall@3 | recall@5 | MRR |\n|---|---|---|---|---|");

        var hybridTop = new Dictionary<string, List<KnowledgeBase.Hit>>();
        var perQuestion = new Dictionary<string, Dictionary<KnowledgeBase.SearchMode, int>>();
        foreach (var mode in new[] { KnowledgeBase.SearchMode.Vector, KnowledgeBase.SearchMode.Keyword, KnowledgeBase.SearchMode.Hybrid })
        {
            int r1 = 0, r3 = 0, r5 = 0; double mrr = 0;
            foreach (var q in questions)
            {
                var hits = await kb.SearchAsync(q.Question, topK: 5, mode: mode);
                var rank = hits.FindIndex(h => q.ExpectedDocs.Contains(h.File, StringComparer.OrdinalIgnoreCase)) + 1; // 0 = not found
                if (rank == 1) r1++;
                if (rank is >= 1 and <= 3) r3++;
                if (rank >= 1) { r5++; mrr += 1.0 / rank; }
                (perQuestion.TryGetValue(q.Id, out var d) ? d : perQuestion[q.Id] = [])[mode] = rank;
                if (mode == KnowledgeBase.SearchMode.Hybrid) hybridTop[q.Id] = hits.Take(3).ToList();
            }
            var n = questions.Count;
            sb.AppendLine($"| {mode}{(mode == KnowledgeBase.SearchMode.Vector ? " (baseline)" : mode == KnowledgeBase.SearchMode.Hybrid ? " (used by the agent)" : "")} | {r1 * 100.0 / n:0}% | {r3 * 100.0 / n:0}% | {r5 * 100.0 / n:0}% | {mrr / n:0.00} |");
            Console.WriteLine($"{mode,-8} recall@1 {r1}/{n}  recall@3 {r3}/{n}  recall@5 {r5}/{n}  MRR {mrr / n:0.00}");
        }

        // Answer correctness: generate from the top-3 hybrid chunks, check expected keyword.
        var correct = 0;
        var rows = new List<string>();
        foreach (var q in questions)
        {
            var context = string.Join("\n\n", hybridTop[q.Id].Select(h => $"[{h.Citation}]\n{h.Text}"));
            var resp = await chat.GetResponseAsync(
            [
                new ChatMessage(ChatRole.System, "Answer in 1-2 sentences using ONLY the context. Cite the source in brackets. If the context does not contain the answer, say 'not found'."),
                new ChatMessage(ChatRole.User, $"Context:\n{context}\n\nQuestion: {q.Question}"),
            ]);
            var answer = resp.Text.ReplaceLineEndings(" ");
            var ok = q.AnswerKeywords.Any(k => answer.Contains(k, StringComparison.OrdinalIgnoreCase));
            if (ok) correct++;
            var ranks = perQuestion[q.Id];
            rows.Add($"| {q.Id} | {q.Question} | {string.Join(", ", q.ExpectedDocs)} | {R(ranks[KnowledgeBase.SearchMode.Vector])} | {R(ranks[KnowledgeBase.SearchMode.Hybrid])} | {(ok ? "yes" : "**no**")} | {answer.Replace("|", "/")} |");
        }
        sb.AppendLine();
        sb.AppendLine($"Correct answers (generated from top-3 hybrid chunks, expected keyword present): **{correct}/{questions.Count} = {correct * 100.0 / questions.Count:0}%**");
        Console.WriteLine($"Correct answers: {correct}/{questions.Count}");
        sb.AppendLine();
        sb.AppendLine("## Per question (rank of the first expected document; - = not in top 5)");
        sb.AppendLine("| Id | Question | Expected doc | Vector rank | Hybrid rank | Correct | Answer |\n|---|---|---|---|---|---|---|");
        rows.ForEach(r => sb.AppendLine(r));

        var outDir = Path.Combine(baseDir, "eval-results");
        Directory.CreateDirectory(outDir);
        var path = Path.Combine(outDir, "rag-eval.md");
        await File.WriteAllTextAsync(path, sb.ToString());
        Console.WriteLine($"Report: {path}");

        static string R(int rank) => rank == 0 ? "-" : rank.ToString();
    }
}
