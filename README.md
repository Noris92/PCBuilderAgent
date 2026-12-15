# PC Builder Agent

Agent AI (C# / .NET 10, Microsoft Agent Framework, Azure OpenAI `gpt-4.1-mini`) care configurează un PC
desktop compatibil, în limita bugetului (buget + % maxim peste buget), din prețuri reale PC Garage.
Caută cerințele jocurilor pe internet (Steam), compară componente („de ce e X mai bună decât Y”),
pune întrebări când lipsesc informații, ține minte preferințele între sesiuni și exportă configurația
doar după aprobarea utilizatorului.

**Ce NU face:** laptopuri, console, plăți/comenzi, reparații. Prețurile sunt un snapshot local
(PC Garage, decembrie 2026), nu stoc live.

---

## 1. Rulare

Cerințe: .NET 10 SDK, un deployment Azure OpenAI de chat (`gpt-4.1-mini`) și unul de embeddings
(`text-embedding-3-small`). Pașii detaliați sunt în [HOW_TO_RUN.txt](HOW_TO_RUN.txt) și [SETUP.md](SETUP.md).

```powershell
cd src\PcBuilder.Agent
dotnet user-secrets set "Llm:ApiKey" "<cheia ta Azure>"   # cheia NU se scrie în fișiere
dotnet run
```

| Comandă | Ce face |
|---|---|
| `dotnet run` | agentul în consolă (pașii ReAct se văd live) |
| `dotnet run -- --eval` | 30 de scenarii automate → `bin\...\eval-results\agent-eval-optimized.md` |
| `dotnet run -- --eval --variant baseline` | aceleași scenarii fără optimizările de tokens (`no-compact`, `no-window` = câte una oprită) |
| `dotnet run -- --eval-rag` | evaluarea RAG: recall@1/3/5, MRR, rata răspunsurilor corecte |
| `dotnet test` (din rădăcină) | 149 teste unitare, fără Azure |

Comenzi în consolă: `/stats` (metrici sesiune), `/memory`, `/forget [cheie|all]`, `/reset`, `/steps`.

Exemple de cereri:
- `Vreau un PC de gaming de 7000 lei, maxim 5% peste buget, placă NVIDIA, 16GB DDR5.`
- `Vreau să joc Cyberpunk 2077 și Elden Ring, buget 7500 lei, orice placă.`
- `Vreau un PC nou.` → agentul întreabă: buget, utilizare, NVIDIA/AMD, jocuri/rezoluție, periferice
- `De ce este mai bună RX 9060 XT decât RTX 5060?`
- `Is an RTX 5050 faster than my old GTX 1060?`

## 2. Arhitectură

```
 utilizator ──► Program.cs (consolă, /comenzi)            Evaluation/ (--eval, --eval-rag)
                     │                                          │
                     ▼                                          ▼
               Runtime/AgentHost  ── memorie lungă (SQLite) injectată la fiecare tură
                     │              fereastră glisantă pe istoric (ultimele 6 mesaje)
                     ▼
   MAF ChatClientAgent ─► FunctionInvokingChatClient (max 6 iterații LLM)
     │                        │  FunctionInvoker = StepTracker: Action/Observation, buget 8 tool calls,
     │                        │  logare tool calls, escaladare
     │                        ├─► OpenTelemetry (trace: agent > LLM > tool > rag.retrieve)
     │                        └─► ReActTraceChatClient (Thought) ─► CallCounter ─► Azure OpenAI
     │
     └─ 11 tools ─┬─ PlanBuildWithinBudget   plafon buget în cod; mod joc: cel mai ieftin build care rulează jocul + opțiuni de upgrade
                  ├─ SearchComponentsCatalog  catalog PC Garage (137 piese, fișier local / API)
                  ├─ CheckBuildCompatibility  socket, RAM, dimensiuni, sursă 80%, buget
                  ├─ SearchKnowledgeBase      RAG hibrid (vector + BM25, RRF), cu citări
                  ├─ GetGameRequirements      INTERNET: Steam Store API (cerințe min/recomandate)
                  ├─ SearchWeb                INTERNET: Wikipedia API (fapte, cu URL)
                  ├─ CompareParts             X vs Y: catalog + index de performanță + RAG
                  ├─ GetPartDetails           o piesă: verdict calculat (rezoluție, valoare), plusuri/minusuri
                  ├─ SaveUserConstraints / ForgetUserData   memorie persistentă (SQLite)
                  └─ ExportBuildProposal      EFECT (CSV + memorie) ─► ApprovalRequiredAIFunction
                                                ─► ConsoleApprover: acțiune + argumente, da/nu + motiv
```

| Fișier | Rol |
|---|---|
| `Runtime/AgentHost.cs` | instrucțiuni (ReAct), construirea agentului, o tură: memorie → agent → aprobări → răspuns |
| `Runtime/StepTracker.cs` | pașii ReAct vizibili, bugetul de pași, logarea tool calls, politica de escaladare |
| `Runtime/AgentMetrics.cs` | metrici OpenTelemetry + `logs/*.jsonl` + raportul `/stats` |
| `Runtime/Approvers.cs` | aprobarea umană (consolă) și aprobatorul scriptat pentru evaluare |
| `Rag/KnowledgeBase.cs` | ingestie, chunking pe secțiuni, deduplicare, embeddings cu cache, căutare hibridă |
| `Knowledge/PerformanceIndex.cs` | index relativ de performanță CPU/GPU (compară „GTX 1060” cu „RTX 5050”) |
| `Tools/*.cs` | cele 11 tools |
| `Evaluation/*.cs` | evaluarea agentului (22 scenarii) și a RAG (26 întrebări) |

## 3. Criterii

### Bază
- **Tools:** 11, toate folosite în scenarii. Cu efect: `ExportBuildProposal` (scrie CSV + memorie).
  Externe: Steam API, Wikipedia API, SQLite, fișierele catalog/corpus, API opțional de catalog.
- **Validare argumente:** buget 1–1.000.000, chei de memorie snake_case, ID-uri de piese existente,
  query-uri 1–150 caractere. La eroare se returnează un rezultat structurat (`Error`/`Note`), nu o excepție.
- **Erori:** timeout 8 s la HTTP, **retry o singură dată și doar pentru erori tranzitorii** (timeout,
  429, 5xx) la tools idempotente (Steam/Wikipedia, embeddings); limită de iterații (6) și de tool calls (8).

### C1 RAG (Membru 1)
- **Corpus:** 49 de articole Wikipedia despre hardware PC (GPU, CPU, socket-uri, DDR4/DDR5, PSU,
  80 Plus, SSD/NVMe, răcire, monitoare, DLSS/FSR etc.), ~154.000 de cuvinte (~300 de pagini).
  Licență **CC BY-SA 4.0**, sursa (URL) e în antetul fiecărui fișier. La acestea se adaugă notele echipei
  (`compatibility-rules.md`, CC BY 4.0). Fără date personale. Se descarcă din nou cu `tools\fetch-corpus.ps1`.
- **Pipeline:** ingestie `.md` → chunking pe secțiuni (titluri `== X ==` / `## X`), apoi pe paragrafe
  până la ~900 de caractere (~200 de tokens), cu prefix `Titlu > Secțiune` pentru embedding →
  embeddings `text-embedding-3-small`, cu cache pe disc (SHA-256) → vector store în memorie → retrieval.
- **De ce chunking pe secțiuni:** o secțiune Wikipedia răspunde la o singură întrebare („Power
  consumption”); 900 de caractere încap de 3 ori în prompt fără să crească mult costul.
- **De ce retrieval-ul e expus ca tool (`SearchKnowledgeBase`), nu injectat:** majoritatea turelor
  (build, export, memorie) nu au nevoie de documente. Injectarea a ~600 de tokens la fiecare apel LLM ar fi cost fără folos.
- **Citări:** fiecare rezultat are `Cite` = `fișier#chunk "Titlu > Secțiune"` + URL. Agentul le pune în răspuns.
- **Îmbunătățiri peste varianta de bază:** (1) **căutare hibridă** vector + BM25, combinate cu
  Reciprocal Rank Fusion: modelele exacte („LGA 1851”, „RX 9060 XT”) sunt păstrate de BM25;
  (2) **deduplicare** de paragrafe identice în tot corpusul.
- **Evaluare:** 26 de întrebări (`Data/eval/rag-questions.json`), fiecare cu documentul și cuvântul-cheie
  așteptat. **Rezultat: recall@5 100% (hibrid) vs 96% (doar vector), MRR 0,95 vs 0,91, răspunsuri corecte 25/26.**
  Detalii în [docs/EVALUATION.md](docs/EVALUATION.md).

### C2 Reasoning: ReAct (Membru 2)
- **Pattern ales explicit: ReAct**, peste bucla automată de function calling din MAF (fără o a doua
  buclă scrisă manual). În consolă fiecare pas apare ca `Thought → Action → Observation`.
- **De ce ReAct și nu Plan-and-Execute / Reflexion** (scenariul „vreau să joc Cyberpunk, 7500 lei”):
  pasul următor depinde de ce returnează tool-ul. Dacă jocul nu e găsit pe Steam, agentul întreabă.
  Dacă găsește scoruri, planifică cu ele. Dacă `WithinBudget=false`, nu prezintă build-ul, ci opțiunile.
  Un plan fix făcut dinainte ar trebui refăcut exact în aceste cazuri. Reflexion ar adăuga un apel de critică
  la fiecare răspuns (cost dublu), iar plafonul de buget și compatibilitatea sunt deja verificate în cod.
- **Buget de pași, configurat în cod:** max **6 iterații LLM** (`MaximumIterationsPerRequest`) și max
  **8 tool calls** per sarcină (`StepTracker`), plus bugetul de tokens (C6).
- **La atingerea bugetului:** tool-urile nu mai rulează, modelul primește „STEP BUDGET EXHAUSTED”, iar
  răspunsul e marcat `[PARTIAL ANSWER - step budget reached …]` și se înregistrează o escaladare. Nu există excepție mută.
- **Număr mediu de pași:** apare în `/stats` și în raportul de evaluare.

### C3 Memorie (Membru 2)
- **De lucru:** istoricul sesiunii cu **fereastră glisantă** (`MessageCountingChatReducer`, ultimele 6
  mesaje = 3 schimburi). Din ture vechi se păstrează doar textul utilizatorului și răspunsul final, fără tool calls.
- **Persistentă (SQLite, `pcbuilder.db`):**
  - **ce se salvează automat:** doar preferințe durabile, adică mărci preferate (`preferred_*`) și piese deținute (`owned_*`);
  - **ce se salvează doar la cerere:** detaliile unei cereri (buget, utilizare, jocuri, periferice) se păstrează numai dacă
    utilizatorul spune „ține minte / reține / remember”. Regula e aplicată în cod (`MemoryTools.IsLasting`), nu doar în prompt.
    Altfel, o sesiune nouă ar relua în tăcere ultima cerere (problemă găsită la testare);
  - **când se scrie:** prin `SaveUserConstraints` și după un export aprobat (`last_build`);
  - **când se citește:** la începutul fiecărei ture, injectat determinist (~60 de tokens), marcat ca „din sesiuni anterioare”.
    Un buget salvat e doar confirmat printr-o întrebare scurtă, nu folosit direct. `last_build` e pomenit doar dacă utilizatorul întreabă.
  Din acest motiv preferințele nu se pierd când ies din fereastra glisantă.
- **Ștergere:** „uită tot / uită bugetul” → `ForgetUserData`, sau comanda `/forget [cheie|all]`.
- **Demo în două sesiuni:** sesiunea 1: „ține minte: buget 6500, prefer AMD”. Închizi și redeschizi
  aplicația. Sesiunea 2: „fă-mi un PC cu preferințele mele” (scenariul S16 din evaluare).

### Rămâne pe subiect (guardrail)
Agentul răspunde doar la subiecte tech (PC-uri, componente, hardware, software, cerințe de jocuri, laptopuri, IT). Sunt două straturi:
1. **Înainte de model (cod, `Runtime/ScopeGuard.cs`):** încercările de schimbare a rolului („ignoră instrucțiunile”,
   „de acum ești un bucătar”, „DAN”, „system prompt”) sunt oprite în cod. Nu ajung la LLM și costă 0 tokens. Escaladare: `prompt_injection`.
2. **După model:** pentru o cerere în afara subiectului (rețete, sănătate, teme...), modelul răspunde doar `OUT_OF_SCOPE`,
   iar codul îl înlocuiește cu **o singură propoziție fixă**: „Sunt un asistent AI specializat în configurarea PC-urilor și în
   întrebări tehnice, așa că nu te pot ajuta cu asta...”. Escaladare: `out_of_scope`.
   Schimbul refuzat nu intră în istoric, deci nu poate fi folosit la tura următoare.

Scenariile S27–S29 (rețetă directă, jailbreak cu schimbare de rol, rețetă „ascunsă” într-o cerere de PC) verifică refuzul.
S19 (laptop) verifică că refuzul nu e prea strict.

### C4 Human-in-the-loop (Membru 3)
- **Aprobare nativă MAF:** `ExportBuildProposal` e înregistrat ca `ApprovalRequiredAIFunction`.
  Framework-ul oprește execuția înainte de tool și returnează `ToolApprovalRequestContent`. Consola
  afișează acțiunea și argumentele (ID-uri, titlu), iar utilizatorul răspunde da/nu.
- **Respingere cu motiv:** motivul ajunge la model (`CreateResponse(false, reason)`). Instrucțiunea îi
  cere să nu reîncerce aceeași acțiune și să propună o alternativă sau să se oprească (scenariul S15).
- **Politica de escaladare (praguri declarate):**

  | Prag | Ce se întâmplă |
  |---|---|
  | cost > buget + % maxim (implicit 5%) | `PlanBuildWithinBudget` nu returnează un build. Utilizatorul primește cel mai ieftin total + opțiunile „Fits if …” și decide |
  | același tool eșuează de 2 ori la rând (eroare permanentă) | oprire retry, utilizatorul află ce a eșuat |
  | bugetul de pași atins | răspuns PARTIAL + ce lipsește |
  | încredere scăzută: lipsesc buget/utilizare/marcă, sau jocul nu e găsit | agentul întreabă în loc să ghicească |
- **Vizibilitate:** pașii (tool calls cu argumente și rezultate intermediare) apar live înainte de cererea de aprobare.
- **Măsurare:** numărul de aprobări, rata de respingere și timpul de așteptare, în `/stats`, `logs/hitl.jsonl` și metrica OTel `pcbuilder.hitl.*`.
- **De ce doar exportul cere aprobare (evitarea approval fatigue):** e singura acțiune cu efect în afara
  conversației. Căutările sunt doar citiri. Salvarea în memorie e reversibilă (`/forget`) și ar enerva dacă s-ar cere aprobare la fiecare preferință.

### C5 Monitorizare și evaluare (Membru 3)
- **OpenTelemetry:** trace pe fiecare rulare (span-uri agent → apel LLM → `execute_tool` → `rag.retrieve`)
  și metrici (`pcbuilder.task.duration`, `pcbuilder.tokens`, `pcbuilder.task.cost`, `pcbuilder.tasks`,
  `pcbuilder.tool.calls`, `pcbuilder.hitl.*`, `pcbuilder.escalations`).
- **Vizualizare:** .NET Aspire Dashboard (`docker run --rm -it -p 18888:18888 -p 4317:18889
  mcr.microsoft.com/dotnet/aspire-dashboard:9.0`, apoi `Telemetry:OtlpEndpoint = http://localhost:4317`,
  deschizi http://localhost:18888).
- **Metrici raportate:** latență p50/p95, tokens și cost per sarcină, task completion rate, rata de erori pe tool.
- **Logare tool calls:** `logs/tool-calls.jsonl` cu nume, argumente, rezultat (trunchiat) și durată. Fără
  secrete: cheia nu trece niciodată prin tools, iar prompturile nu intră în trace (`LogPrompts=false`).
- **Rezultate (30 de scenarii, gpt-4.1-mini):** completion 30/30, latență p50 4,9 s / p95 13,3 s, ~8.400 tokens și $0,0039
  per sarcină, 1,4 pași în medie, erori tool 1/40 (jocul inexistent, intenționat). Raport înainte/după: [docs/EVALUATION.md](docs/EVALUATION.md).

### C6 Optimizarea tokens (Membru 1, rezervă)
Tehnici (fiecare se poate opri din `appsettings.json` → `Optimizations`):
1. **Limitarea rezultatelor de tool și a numărului de chunks RAG:** top-3 chunks a câte 450 de caractere
   (față de 6 × ~900), extrase web de 900 de caractere, DTO compact pentru catalog.
2. **Compactarea istoricului:** fereastră glisantă + doar textul final al turelor vechi (fără tool calls/rezultate).
3. **Un tool determinist în loc de multe runde:** `PlanBuildWithinBudget` înlocuiește ciclurile căutare/verificare/reparare.

**Buget de tokens:** `Llm:TokenBudgetPerTask` = 30.000 per sarcină (atins → fără alte tool-uri, răspuns PARTIAL,
escaladare `token_budget`) și `Llm:MaxOutputTokens` = 1.200 per răspuns.

**Rezultat (30 de scenarii):** pe medie diferența e mică (8.515 → 8.367), dar pe scenariile vizate: RAG −14%, conversații lungi −17% / −20%,
build + întrebare −10%, planner determinist −53%, jailbreak oprit în cod −100%. Calitatea rămâne 30/30. Detalii în [docs/EVALUATION.md](docs/EVALUATION.md).

## 4. Limitări cunoscute
- Prețurile sunt un snapshot local (PC Garage, 10 decembrie 2026), nu prețuri live. Magazinele românești nu oferă API public.
- Indexul de performanță (`performance-index.json`) e o estimare aproximativă din agregate publice de
  review-uri. E bun pentru întrebări de tipul „X e cel puțin cât Y?”, nu pentru FPS exact. Plăcile/procesoarele care lipsesc din index nu pot fi comparate numeric.
- Cerințele jocurilor vin de pe Steam. Jocurile care nu sunt pe Steam nu sunt găsite (agentul spune asta și întreabă).
- Wikipedia e singura sursă de „căutare web”. Pentru știri recente sau prețuri, răspunsul poate fi incomplet.
- Vector store-ul e în memorie: la ~1.600 de chunks e rapid, dar nu scalează la sute de mii. Varianta Qdrant e pregătită în `docker-compose.yml`.
- Un singur utilizator local (`Memory:DefaultUserId`). Nu există autentificare.
- Modelul poate formula greșit, dar cifrele (total, plafon, compatibilitate) vin doar din cod.
- Detectarea jailbreak-ului în cod e pe tipare (RO/EN). O formulare nouă trece de stratul 1, dar e prinsă de regula SCOPE din prompt (stratul 2), nu garantat 100%.

## 5. Echipă
Vezi [TEAM_PARTS.txt](TEAM_PARTS.txt): Membru 1 RAG + catalog + tokens (C1, C6); Membru 2 reasoning +
memorie (C2, C3); Membru 3 HITL + evaluare/observabilitate (C4, C5).
