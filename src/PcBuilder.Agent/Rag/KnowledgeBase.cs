using System.ClientModel;
using System.Diagnostics;
using System.Numerics.Tensors;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace PcBuilder.Agent.Rag;

/// <summary>
/// RAG pipeline (criterion 1): ingestion -> chunking -> dedup -> embeddings (cached) -> in-memory
/// vector store -> hybrid retrieval (vector + BM25, fused with Reciprocal Rank Fusion).
///
/// Corpus: Data/knowledge/**/*.md. Every file starts with "# Title", "Source: url", "License: ...".
///
/// Chunking strategy (why): split on section headings first ("== X ==" in Wikipedia extracts,
/// "## X" in team notes), then on paragraphs, packing paragraphs up to ~MaxChunkChars.
/// A section is a meaning unit (e.g. "Power consumption"), so a chunk answers one question;
/// ~900 chars (~200 tokens) keeps 3 chunks cheap in the prompt (criterion 6). Every chunk is
/// prefixed with "Title > Section" so the embedding knows the context ("it" = which GPU).
///
/// Improvement over the baseline (vector-only): hybrid search + exact-duplicate removal.
/// Model names like "RX 9060 XT" or "LGA 1851" are rare tokens that embeddings blur, BM25 keeps
/// them exact. Measured in the RAG evaluation (dotnet run -- --eval-rag).
/// </summary>
public sealed partial class KnowledgeBase(IEmbeddingGenerator<string, Embedding<float>> embedder, string folder, int topK,
    string? cachePath = null)
{
    public const int MaxChunkChars = 900;
    private const int RrfK = 60;          // standard RRF constant
    private const int CandidatePool = 20; // candidates taken from each retriever before fusion
    private static readonly ActivitySource Activity = new("PcBuilder.Agent");

    public enum SearchMode { Vector, Keyword, Hybrid }

    public sealed record Chunk(string File, string Title, string Url, string License, int Index, string Section, string Text);

    public sealed record Hit(string File, string Title, string Url, int Index, string Section, string Text, double Score)
    {
        /// <summary>Short citation the agent copies into the answer: document + fragment.</summary>
        public string Citation => $"{File}#{Index} \"{Title} > {Section}\"";
    }

    private readonly List<Chunk> _chunks = [];
    private ReadOnlyMemory<float>[] _vectors = [];
    private Bm25 _bm25 = new([]);

    public IReadOnlyList<Chunk> Chunks => _chunks;
    public int DocumentCount => _chunks.Select(c => c.File).Distinct().Count();
    public int DuplicatesRemoved { get; private set; }

    public async Task LoadAsync()
    {
        if (!Directory.Exists(folder))
        {
            Console.WriteLine($"[rag] Knowledge folder not found: {folder}");
            return;
        }

        // Dedup: identical paragraphs (normalized) are kept once across the whole corpus,
        // so repeated boilerplate does not fill the top-k with copies of the same text.
        var seen = new HashSet<string>();
        foreach (var file in Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories).Order())
            _chunks.AddRange(ChunkFile(Path.GetFileName(file), File.ReadAllText(file), seen, () => DuplicatesRemoved++));
        if (_chunks.Count == 0) return;

        _bm25 = new Bm25(_chunks.Select(c => c.Text).ToList());
        _vectors = await EmbedWithCacheAsync(_chunks.Select(EmbeddingText).ToList());
        Console.WriteLine($"[rag] {DocumentCount} documents, {_chunks.Count} chunks ({DuplicatesRemoved} duplicates removed).");
    }

    public async Task<List<Hit>> SearchAsync(string query, int? topK = null, SearchMode mode = SearchMode.Hybrid)
    {
        using var span = Activity.StartActivity("rag.retrieve");
        span?.SetTag("rag.mode", mode.ToString());
        span?.SetTag("rag.top_k", topK ?? topK_);
        if (_chunks.Count == 0 || string.IsNullOrWhiteSpace(query)) return [];
        var k = topK ?? topK_;

        List<int> vectorRank = [], keywordRank = [];
        if (mode != SearchMode.Keyword)
        {
            var q = await embedder.GenerateVectorAsync(query);
            vectorRank = Enumerable.Range(0, _chunks.Count)
                .Select(i => (i, s: TensorPrimitives.CosineSimilarity(q.Span, _vectors[i].Span)))
                .OrderByDescending(x => x.s).Take(CandidatePool).Select(x => x.i).ToList();
        }
        if (mode != SearchMode.Vector)
            keywordRank = _bm25.Search(query, CandidatePool);

        // Reciprocal Rank Fusion: score = sum 1/(60 + rank). Robust: no score normalisation needed.
        var fused = new Dictionary<int, double>();
        void Add(List<int> ranking) { for (var r = 0; r < ranking.Count; r++) fused[ranking[r]] = fused.GetValueOrDefault(ranking[r]) + 1.0 / (RrfK + r + 1); }
        Add(vectorRank);
        Add(keywordRank);

        var hits = fused.OrderByDescending(x => x.Value).Take(k)
            .Select(x => { var c = _chunks[x.Key]; return new Hit(c.File, c.Title, c.Url, c.Index, c.Section, c.Text, Math.Round(x.Value, 4)); })
            .ToList();
        span?.SetTag("rag.hits", string.Join(",", hits.Select(h => $"{h.File}#{h.Index}")));
        return hits;
    }

    private readonly int topK_ = topK;

    // ------------------------------------------------------------------ chunking

    internal static List<Chunk> ChunkFile(string file, string content, HashSet<string>? seen = null, Action? onDuplicate = null)
    {
        var lines = content.Replace("\r\n", "\n").Split('\n');
        var title = Path.GetFileNameWithoutExtension(file);
        string url = "", license = "team-written";
        var bodyStart = 0;
        for (var i = 0; i < Math.Min(lines.Length, 6); i++)
        {
            if (lines[i].StartsWith("# ")) { title = lines[i][2..].Trim(); bodyStart = i + 1; }
            else if (lines[i].StartsWith("Source:")) { url = lines[i][7..].Trim(); bodyStart = i + 1; }
            else if (lines[i].StartsWith("License:")) { license = lines[i][8..].Trim(); bodyStart = i + 1; }
        }

        var section = "Overview";
        var buffer = new StringBuilder();
        var index = 0;
        var chunks = new List<Chunk>();

        void Flush()
        {
            var text = buffer.ToString().Trim();
            buffer.Clear();
            if (text.Length >= 80) chunks.Add(new Chunk(file, title, url, license, index++, section, text));
        }

        foreach (var paragraph in string.Join('\n', lines.Skip(bodyStart)).Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
            foreach (var raw in paragraph.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                if (Heading().Match(line) is { Success: true } h)
                {
                    Flush();
                    section = h.Groups["t"].Value.Trim();
                    continue;
                }
                if (seen is not null && line.Length >= 40 && !seen.Add(Normalize(line))) { onDuplicate?.Invoke(); continue; }
                // Long paragraphs are cut at sentence ends.
                foreach (var piece in SplitLong(line))
                {
                    if (buffer.Length > 0 && buffer.Length + piece.Length > MaxChunkChars) Flush();
                    buffer.Append(piece).Append(' ');
                }
            }
        Flush();
        return chunks;
    }

    private static IEnumerable<string> SplitLong(string text)
    {
        if (text.Length <= MaxChunkChars) { yield return text; yield break; }
        var sb = new StringBuilder();
        foreach (var sentence in Sentence().Split(text))
        {
            if (sb.Length > 0 && sb.Length + sentence.Length > MaxChunkChars) { yield return sb.ToString().Trim(); sb.Clear(); }
            sb.Append(sentence).Append(' ');
        }
        if (sb.Length > 0) yield return sb.ToString().Trim();
    }

    /// <summary>The embedded text carries the document title and section (context for short chunks).</summary>
    private static string EmbeddingText(Chunk c) => $"{c.Title} > {c.Section}\n{c.Text}";

    private static string Normalize(string s) => Whitespace().Replace(s.ToLowerInvariant(), " ").Trim();

    // ------------------------------------------------------------------ embeddings + cache

    /// <summary>
    /// Embeddings are cached on disk (key = SHA-256 of the text), so only new or changed chunks
    /// are sent to Azure. First start embeds the whole corpus once; later starts cost 0 tokens.
    /// </summary>
    private async Task<ReadOnlyMemory<float>[]> EmbedWithCacheAsync(List<string> texts)
    {
        var cache = LoadCache();
        var keys = texts.Select(Hash).ToArray();
        var missing = Enumerable.Range(0, texts.Count).Where(i => !cache.ContainsKey(keys[i])).ToList();
        if (missing.Count > 0) Console.WriteLine($"[rag] Embedding {missing.Count} new chunks (cached after this)...");

        foreach (var batch in missing.Chunk(64))
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    var embeddings = await embedder.GenerateAsync(batch.Select(i => texts[i]));
                    for (var j = 0; j < batch.Length; j++) cache[keys[batch[j]]] = embeddings[j].Vector.ToArray();
                    break;
                }
                catch (ClientResultException ex) when (ex.Status == 429 && attempt < 5)
                {
                    await Task.Delay(TimeSpan.FromSeconds(15 * (attempt + 1))); // transient: rate limit
                }
            }
        }
        if (missing.Count > 0) SaveCache(cache);
        return keys.Select(k => (ReadOnlyMemory<float>)cache[k]).ToArray();
    }

    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private Dictionary<string, float[]> LoadCache()
    {
        var result = new Dictionary<string, float[]>();
        if (cachePath is null || !File.Exists(cachePath)) return result;
        try
        {
            using var r = new BinaryReader(File.OpenRead(cachePath));
            var count = r.ReadInt32();
            for (var i = 0; i < count; i++)
            {
                var key = r.ReadString();
                var dim = r.ReadInt32();
                var v = new float[dim];
                for (var d = 0; d < dim; d++) v[d] = r.ReadSingle();
                result[key] = v;
            }
        }
        catch (Exception ex) when (ex is IOException or EndOfStreamException) { result.Clear(); }
        return result;
    }

    private void SaveCache(Dictionary<string, float[]> cache)
    {
        if (cachePath is null) return;
        using var w = new BinaryWriter(File.Create(cachePath));
        w.Write(cache.Count);
        foreach (var (key, v) in cache)
        {
            w.Write(key);
            w.Write(v.Length);
            foreach (var f in v) w.Write(f);
        }
    }

    [GeneratedRegex(@"^(={2,4}\s*(?<t>.+?)\s*={2,4}|#{2,4}\s+(?<t>.+))$")] private static partial Regex Heading();
    [GeneratedRegex(@"(?<=[.!?])\s+")] private static partial Regex Sentence();
    [GeneratedRegex(@"\s+")] private static partial Regex Whitespace();
}

/// <summary>Okapi BM25 keyword index (k1 = 1.2, b = 0.75).</summary>
internal sealed partial class Bm25
{
    private const double K1 = 1.2, B = 0.75;
    private readonly List<Dictionary<string, int>> _tf = [];
    private readonly Dictionary<string, int> _df = [];
    private readonly double _avgLen;
    private static readonly HashSet<string> Stop = ["the", "a", "an", "and", "or", "of", "to", "in", "is", "for", "on", "with", "as", "by", "at", "it", "be", "are", "was", "that", "this", "from", "vs", "what", "which", "how", "does", "do"];

    public Bm25(List<string> docs)
    {
        foreach (var d in docs)
        {
            var tf = new Dictionary<string, int>();
            foreach (var t in Tokens(d)) tf[t] = tf.GetValueOrDefault(t) + 1;
            _tf.Add(tf);
            foreach (var t in tf.Keys) _df[t] = _df.GetValueOrDefault(t) + 1;
        }
        _avgLen = _tf.Count == 0 ? 1 : _tf.Average(t => t.Values.Sum());
    }

    public List<int> Search(string query, int n)
    {
        var q = Tokens(query).Distinct().ToList();
        var scores = new List<(int i, double s)>();
        for (var i = 0; i < _tf.Count; i++)
        {
            double s = 0, len = _tf[i].Values.Sum();
            foreach (var t in q)
            {
                if (!_tf[i].TryGetValue(t, out var f)) continue;
                var idf = Math.Log(1 + (_tf.Count - _df[t] + 0.5) / (_df[t] + 0.5));
                s += idf * f * (K1 + 1) / (f + K1 * (1 - B + B * len / _avgLen));
            }
            if (s > 0) scores.Add((i, s));
        }
        return scores.OrderByDescending(x => x.s).Take(n).Select(x => x.i).ToList();
    }

    internal static IEnumerable<string> Tokens(string s) =>
        Word().Matches(s.ToLowerInvariant()).Select(m => m.Value).Where(t => !Stop.Contains(t));

    [GeneratedRegex("[a-z0-9]+")] private static partial Regex Word();
}
