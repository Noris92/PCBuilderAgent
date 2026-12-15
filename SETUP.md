# PC Builder Agent – Setup

Everything you must change yourself is marked in the code with:

```
// >>> CHANGE ME: ...
// WHERE TO GET IT: ...
```

Search for `CHANGE ME` in VS Code (Ctrl+Shift+F) to see every spot.

---

## 1. What to install

| # | Tool | Required? | Why | Where |
|---|------|-----------|-----|-------|
| 1 | **.NET 10 SDK** | **Yes** – installed ✔ (10.0.405) | Builds and runs the C# project | https://dotnet.microsoft.com/download/dotnet/10.0 (choose *SDK x64* for Windows) |
| 2 | **C# Dev Kit** extension for VS Code | Recommended | IntelliSense, debugging | In VS Code: Extensions → search "C# Dev Kit" |
| 3 | Git | Already installed ✔ | Version control for the team | – |
| 4 | Azure account | Already have it ✔ (Azure for Students) | Hosts the AI model | https://ai.azure.com |
| 5 | **Docker Desktop** | Optional | Only for Qdrant (proposal's vector DB). The project works without it. | https://www.docker.com/products/docker-desktop/ |

Check .NET after installing:

```powershell
dotnet --version
```

## 2. NuGet packages

Downloaded automatically by `dotnet restore` (listed in `src/PcBuilder.Agent/PcBuilder.Agent.csproj`):

- `Microsoft.Agents.AI.OpenAI` 1.23.0 – Microsoft Agent Framework (same version as the course labs; brings in `Microsoft.Extensions.AI` + `OpenAI`)
- `Azure.AI.OpenAI` 2.1.0 – connects to your Azure OpenAI deployment (same as the labs)
- `Microsoft.Extensions.Configuration.*` – settings + user-secrets
- `Microsoft.Data.Sqlite` – long-term memory
- `System.Numerics.Tensors` – vector similarity for RAG

## 3. Azure OpenAI (Azure for Students) – the model this project uses

You need **one endpoint + one key + two deployments** (chat + embeddings for RAG).

1. Go to **https://ai.azure.com** (Azure AI Foundry) and sign in with your student account.
2. Open your project (or **Create project** → it also creates the Azure OpenAI resource).
   Pick a region that has the models, e.g. *Sweden Central* or *East US*.
3. **Models + endpoints → Deploy model → Deploy base model**:
   - `gpt-4.1-mini` → deployment type *Global Standard* → note the **deployment name** (e.g. `gpt-4.1-mini`).
   - `text-embedding-3-small` → same steps → note its deployment name.
4. On the project **Overview** page copy:
   - **Azure OpenAI endpoint** – `https://<resource-name>.openai.azure.com/`
   - **API key** (KEY 1)

   (Same values are in https://portal.azure.com → your Azure OpenAI resource → **Keys and Endpoint**.)
5. Put them in the project:

| Value | Goes in |
|-------|---------|
| Endpoint | `appsettings.json` → `Llm:Endpoint` |
| Chat deployment name | `appsettings.json` → `Llm:ChatModel` |
| Embedding deployment name | `appsettings.json` → `Llm:EmbeddingModel` |
| API key | **user-secrets** (step 4 below) – never in a file |

**Watch your credit:** Azure for Students gives a fixed credit (check it at https://www.microsoftazuresponsor.com/balance). `gpt-4.1-mini` costs fractions of a cent per request, so testing is cheap – but don't leave loops running. If you see **429** errors, raise the *tokens per minute* limit on the deployment (Deployments → Edit).

> If your free model is **not** an OpenAI model (e.g. Phi, Llama, DeepSeek in Foundry), tell me – that uses a different endpoint and needs a small code change.

### Other providers (only if you switch away from Azure)

Set `Llm:Provider` in `appsettings.json` (the endpoint is filled in automatically except for `OpenAICompatible`):

| `Provider` | Key from | Models |
|----------|----------|--------|
| `GitHubModels` | https://github.com/settings/tokens (Models: Read) | `openai/gpt-4.1-mini`, `openai/text-embedding-3-small` |
| `OpenAI` | https://platform.openai.com/api-keys | `gpt-4.1-mini`, `text-embedding-3-small` |
| `Ollama` | none | `qwen2.5`, `nomic-embed-text` |
| `OpenAICompatible` | depends | set `Endpoint` yourself |

**Other keys:**

- **Price/stock API** – there is no free public API for Romanian shops (eMAG / PC Garage / Altex only give APIs to registered sellers, and scraping breaks their terms). Options: build a small mock API in the team, or just use the local snapshot `Data/catalog.json` (works out of the box). No key needed unless your own API has one.
- **Qdrant** – no key when run locally with Docker. If you use Qdrant Cloud instead (free tier: https://cloud.qdrant.io), you get a URL + API key there.

## 4. Store your API key safely (never in the code)

Run inside the project folder:

```powershell
cd "$HOME\Desktop\PcBuilderAgent\src\PcBuilder.Agent"
```

```powershell
dotnet user-secrets set "Llm:ApiKey" "PASTE-YOUR-AZURE-KEY-1-HERE"
```

The key is stored in `%APPDATA%\Microsoft\UserSecrets\...`, outside the project, so it never gets committed to git. Each team member does this on their own PC with their own key.

## 5. Run it

```powershell
dotnet run
```

Try the three scenarios from the proposal:

1. `Vreau un PC de gaming 1440p în buget de 7.500 RON, fără periferice, prefer procesor AMD.`
2. `Am deja o sursă de 650W și o carcasă ATX. Fă-mi un build de editare video 4K în 6.000 RON care să le folosească.`
3. `Vreau un PC care să ruleze Cyberpunk 2077 în 4K Ultra cu Path Tracing și să antreneze modele LLM locale, în buget maxim de 3.000 RON.`

After every answer you see `[tokens] this turn: ..., N LLM calls | session total: ...` (criterion 6 metric).

**Token optimization results** (gpt-4.1-mini, one request per scenario):

| Version | Scenario 1 | Scenario 2 | Scenario 3 |
|---------|-----------|-----------|-----------|
| First version (sample catalog) | 10,758 | – | – |
| Batched search + short prompt/tools + compact results + trimmed history (sample catalog) | ~5,100 | ~5,100 | ~5,400 |
| Real PC Garage catalog (64 parts), Dec 2026 | ~6,800–17,800 | ~12,700 | ~6,900 |
| **Build planner in C# (PlanBuildWithinBudget), 137 parts** | **~5,100** | **~3,800–7,900** | **~3,500** |

With real prices the budgets are tight (RAM is expensive), so the agent often repairs the build several times (up to 5 LLM calls) before answering – that is where the extra tokens go.

What was done: one catalog call for all categories (was ~7 calls), links only for chosen parts, 2 results per category, RAG top-3 cut to 400 chars, short instructions and tool descriptions, history keeps only final answers. Every build needs at least 3 LLM round-trips (search → validate → answer), and each one re-sends the prompt and tool list, so ~4.5–5.5k is close to the floor without moving decisions out of the LLM.

## 5b. Tests (xUnit) and tracing (OpenTelemetry)

Run the tests from the `PcBuilderAgent` folder:

```powershell
dotnet test
```

149 deterministic tests (no API key): compatibility, budget cap, catalog, memory + deletion, export, native approval, step budget, performance index, Steam parsing, comparison, RAG chunking/hybrid search. Evaluation with the real model: `dotnet run -- --eval` and `dotnet run -- --eval-rag` (results in `docs/EVALUATION.md`).

> **If you see "An Application Control policy has blocked this file"**: Windows **Smart App Control** is on and blocks newly built test DLLs. Options: run the tests on a teammate's PC, or in GitHub Actions (CI), or turn Smart App Control off yourself in *Windows Security → App & browser control → Smart App Control*. Note: once turned off, Windows does not let you turn it back on without reinstalling, so decide carefully. The app itself (`dotnet run`) is not blocked.

**Tracing:** in `appsettings.json` → `Telemetry`:
- `"ConsoleExporter": true` prints a trace for each agent run, LLM call and tool call.
- `"OtlpEndpoint": "http://localhost:4317"` sends traces to a dashboard, e.g. the free .NET Aspire dashboard (needs Docker):
  ```powershell
  docker run --rm -p 18888:18888 -p 4317:18889 mcr.microsoft.com/dotnet/aspire-dashboard
  ```
  then open http://localhost:18888.

## 6. Still to do (team)

| What | Who |
|------|-----|
| Commit your own files (see `TEAM_PARTS.txt`) – the course asks for commits from every member | everyone |
| Refresh prices in `Data/catalog.json` before the demo (HOW_TO_RUN.txt section 9) | Member 1 |
| Optional: Aspire dashboard (Docker) to show traces live | Member 3 |

## How this builds on the course baseline

Baseline: https://github.com/adelingabriel08/upt-ai-agentic-labs-2026

| Lab | What it teaches | Where it is used here |
|-----|-----------------|-----------------------|
| Lab 1&2 | `IChatClient`, `AsAIAgent()`, message history, system prompt | `Program.cs` – chat loop with `history`, `instructions` |
| Lab 3/4 | Tools with `AIFunctionFactory` + `[Description]`, tool errors, `ChatClientFactory` | `Tools/*.cs`, `ChatClientFactory.cs` |
| (new) | RAG, long-term memory, HITL approval, tool-call budget, tests, OpenTelemetry | `Rag/`, `Memory/`, `ExportTools.cs`, `UseFunctionInvocation(...)`, `tests/`, `Telemetry` |

Same versions as the labs: .NET 10, `Microsoft.Agents.AI.OpenAI` 1.23.0, `Azure.AI.OpenAI` 2.1.0, `gpt-4.1-mini`.
One deliberate difference: the labs put the key as a string at the top of `Program.cs`; here it comes from **user-secrets**, so it is never committed (the labs list key management as expected knowledge).

## Project structure

```
PcBuilderAgent/
├─ PcBuilderAgent.slnx         ← solution (open this in VS / VS Code)
├─ SETUP.md                    ← this file
├─ docker-compose.yml          ← optional Qdrant
├─ README.md                   ← architecture, criteria C1–C6, limitations
├─ docs/EVALUATION.md          ← evaluation results
├─ tools/fetch-corpus.ps1      ← re-downloads the RAG corpus
├─ tests/PcBuilder.Agent.Tests/ ← xUnit tests (149)
└─ src/PcBuilder.Agent/
   ├─ Program.cs               ← settings, telemetry, chat loop, --eval modes
   ├─ ChatClientFactory.cs     ← provider switch (like Lab3)
   ├─ appsettings.json         ← settings
   ├─ Runtime/                 ← AgentHost (ReAct, one turn), StepTracker (steps, budget, escalation),
   │                             Approvers (HITL), AgentMetrics (OTel metrics + logs)
   ├─ Tools/
   │  ├─ BuildPlannerTools.cs  ← PlanBuildWithinBudget (hard budget cap, game scores)
   │  ├─ CatalogTools.cs       ← SearchComponentsCatalog (API + fallback)
   │  ├─ CompatibilityTools.cs ← CheckBuildCompatibility
   │  ├─ KnowledgeTools.cs     ← SearchKnowledgeBase (RAG, citations)
   │  ├─ WebTools.cs           ← GetGameRequirements (Steam) + SearchWeb (Wikipedia)
   │  ├─ CompareTools.cs       ← CompareParts + GetPartDetails
   │  ├─ ExportTools.cs        ← ExportBuildProposal (native approval = HITL)
   │  └─ MemoryTools.cs        ← SaveUserConstraints + ForgetUserData
   ├─ Knowledge/PerformanceIndex.cs ← relative GPU/CPU scores
   ├─ Rag/KnowledgeBase.cs     ← chunking, dedup, embeddings cache, hybrid search
   ├─ Memory/UserProfileStore.cs ← SQLite long-term memory
   ├─ Evaluation/              ← agent + RAG evaluation
   ├─ Models/Component.cs
   └─ Data/ catalog.json, performance-index.json, knowledge/, eval/
```
