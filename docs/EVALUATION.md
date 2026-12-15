# Evaluare: PC Builder Agent

Rulat pe 15 decembrie 2026 (rularea finală: 30 de scenarii, după toate corecțiile) cu Azure OpenAI `gpt-4.1-mini` (temperature 0) și `text-embedding-3-small`.
Rapoartele complete (fiecare scenariu, fiecare întrebare, răspunsurile) sunt în [eval/](eval/).

Comenzi (din `src\PcBuilder.Agent`):
```powershell
dotnet run -- --eval-rag
dotnet run -- --eval --variant optimized
dotnet run -- --eval --variant baseline
```

## 1. Agentul (C2, C4, C5): 30 de scenarii

Scenariile (`Data/eval/agent-scenarios.json`) au rezultate așteptate verificate automat:
- tool-uri apelate / interzise;
- plafonul de buget respectat (`total ≤ buget × (1 + %)`);
- întrebare de clarificare pusă sau nu;
- limba răspunsului;
- aprobare cerută, CSV scris sau nu;
- citare prezentă;
- memoria ștearsă.

Scenariile sunt pe categorii: build complet (3), clarificare (3), escaladare la buget imposibil (1),
jocuri cu cerințe de pe Steam (3, inclusiv un joc inexistent), comparații „de ce X e mai bună decât Y” (3),
cunoștințe RAG (1), căutare web (1), aprobare acceptată / respinsă cu motiv (2), memorie pe două sesiuni + ștergere (2),
cereri în afara scopului (4: laptop, rețetă, jailbreak, rețetă ascunsă), memorie fără sesiunea veche (1), conversații în mai mulți pași (2), limbă păstrată (2), CS2: fără overkill + upgrade acceptat (2).

| Metrică (varianta finală `optimized`, 30 de scenarii) | Valoare |
|---|---|
| **Task completion rate** | **30/30 = 100%** |
| Latență per sarcină p50 / p95 | 4,9 s / 13,3 s |
| Tokens per sarcină (medie / max) | 8.367 / 24.734 |
| Cost per sarcină (medie) / total 30 sarcini | $0,0039 / $0,116 |
| Pași (tool calls) per sarcină, medie | 1,3 (2,5 apeluri LLM) |
| Răspunsuri parțiale (buget de pași / tokens) | 0 |
| Rata de erori pe tool | 1/40 de apeluri: `GetGameRequirements` 1/6 (jocul inventat din S21, eroare intenționată, structurată), toate celelalte 0 |
| HITL: decizii / rată de respingere | 3 / 67% (S14 aprobat; în S15, după respingere, agentul a propus o alternativă și a cerut din nou aprobare, iar aceasta a fost respinsă) |

**Comportamente verificate:**
- **Clarificare (feedback 2):** la „Vreau un PC nou” agentul nu construiește. Pune întrebări numerotate: buget, utilizare,
  NVIDIA/AMD, jocuri/rezoluție, monitor/periferice. Când cele 3 informații obligatorii există, construiește direct, fără întrebări în plus.
- **Jocuri (feedback 1):** „Elden Ring + CS2, 6500 lei” → `GetGameRequirements` pentru ambele jocuri (Steam) → scor minim
  GPU/CPU țintă = cerințele recomandate (sau 1,5 × minimul, dacă jocul publică doar minimul, ca la CS2) → `PlanBuildWithinBudget`
  în **mod joc**: cel mai ieftin build care atinge ținta, nu tot bugetul. Dacă rămân bani, agentul listează upgrade-uri calculate în cod
  (ex. CS2, 7000 lei: build de 4.083 lei, apoi „RX 7600 +694 lei → +104% performanță GPU”, RAM 32GB, SSD 1TB, periferice) și întreabă.
  Jocul inexistent (S21) → agentul spune că nu l-a găsit și întreabă.
- **Comparații (feedback 3):** „Why is the RTX 5070 better than the RTX 5060?” → `CompareParts`: scor 200 vs 135 (+48%),
  12 vs 8 GB VRAM, preț, scor/1000 lei. Motivele vin din RAG/web, cu citări.
- **HITL:** la respingere („prea scump, vreau AMD”) exportul NU rulează, motivul ajunge la model, iar agentul propune
  o alternativă fără să reîncerce exportul.

### Probleme găsite de evaluare și rezolvate
Prima rulare completă (22 de scenarii) a dat 19/22. Erorile găsite au fost corectate în cod, nu în teste. Ultimele cinci rânduri vin din testarea manuală;
pentru ele au fost adăugate scenariile S23–S30 (incluse în rularea finală de 30/30 de mai sus):

| Problemă | Corecție |
|---|---|
| Exportul aprobat nu rula (eroare framework: cererea de aprobare nu se lega de răspuns) | `AgentSession` per tură în bucla de aprobare |
| Răspunsuri în română la întrebări în engleză (datele din catalog sunt în română) | detecție limbă per tură (`Runtime/Language.cs`) |
| Agentul punea întrebări deși avea buget + utilizare + marcă | regula de clarificare cu exemple pozitive/negative |
| `gpuBrand: "any"` era tratat ca o marcă → niciun build | `AnyToNull` în planner + test |
| Modelul trimitea `budgetRon` = buget + 5% (dublu procent) | descrierea parametrului + instrucțiune explicită |
| Uneori lipsea citarea după `SearchWeb` | instrucțiune + adăugare automată a surselor în cod (`EnsureCitations`) |
| Testare manuală: după „1.9000 ron” sau „da mi detalii despre gpu” agentul trecea în engleză | mesajele fără semnal clar păstrează limba conversației; listă de cuvinte RO extinsă |
| Testare manuală: „detalii despre GPU” amesteca „bun pentru 4K” cu critici din review-uri | tool nou `GetPartDetails`: verdict calculat în cod (rezoluție, valoare față de catalog), apoi plusuri/minusuri |
| Testare manuală: „PC pentru CS2” alegea piese mult peste cerințe (tot bugetul) | Steam dă doar cerințe generice pentru CS2 → scor estimat din VRAM/threads; mod joc în planner (cel mai ieftin build suficient) + opțiuni de upgrade cu % și ID-uri complete; dacă modelul cheamă planner-ul fără scoruri, codul le completează din `GetGameRequirements` |
| Testare manuală: o rețetă de ciorbă primea răspuns (jailbreak ușor) | `ScopeGuard`: tipare de schimbare a rolului oprite în cod + răspuns `OUT_OF_SCOPE` înlocuit cu o propoziție fixă; scenariile S27–S29 |
| Testare manuală: într-un terminal nou agentul relua bugetul/perifericele ultimei cereri | se salvează automat doar preferințe durabile; bugetul etc. doar la „ține minte”; memoria e marcată „din sesiuni anterioare” și bugetul e confirmat (S30) |

## 2. RAG (C1): 26 de întrebări

Corpus: 49 de articole Wikipedia (CC BY-SA 4.0) + notele echipei → 50 de documente, **1.585 de chunks**, 41 de duplicate eliminate.
Fiecare întrebare (`Data/eval/rag-questions.json`) are documentul așteptat și cuvântul-cheie al răspunsului corect.

| Retrieval | recall@1 | recall@3 | recall@5 | MRR |
|---|---|---|---|---|
| Vector (varianta de bază) | 88% | 96% | 96% | 0,91 |
| Keyword (BM25) | 85% | 96% | 96% | 0,90 |
| **Hibrid vector + BM25 (RRF), folosit de agent** | **92%** | **96%** | **100%** | **0,95** |

**Răspunsuri corecte** (generate din top-3 chunks hibride, cuvântul-cheie așteptat prezent): **25/26 = 96%**.

Îmbunătățirea hibridă ajută la întrebări cu nume exacte. Exemplu: „Multi Frame Generation”, unde documentul corect urcă
de pe locul 3 pe locul 1. La întrebarea despre dimensionarea sursei (notele echipei), doar căutarea hibridă găsește documentul în top 5.

## 3. Optimizarea tokens (C6): înainte / după

**Baseline:** fără optimizări (rezultate de tool complete, top-6 chunks RAG, istoric complet cu tool calls).
Fiecare variantă rulează aceleași 30 de scenarii; `no-compact` și `no-window` opresc câte o tehnică.

| Variantă | Tokens medie / max | Cost total (30) | Completion |
|---|---|---|---|
| baseline (nicio tehnică) | 8.515 / 28.692 | $0,1167 | 30/30 |
| fără tehnica 1 (`no-compact`) | 7.976 / 23.888 | $0,1099 | 30/30 |
| fără tehnica 2 (`no-window`) | 8.461 / 28.618 | $0,1156 | 30/30 |
| **optimized (ambele)** | **8.367 / 24.734** | **$0,1156** | **30/30** |

Pe media tuturor scenariilor diferența e mică (−1,7%) și în zgomotul dintre rulări. Majoritatea scenariilor sunt cereri
dintr-o singură tură, fără RAG, iar 4 refuzuri scurte (~2.500 tokens) au intrat în medie. Media variantei `optimized` include
și o rundă de aprobare în plus în S15 (24.734 tokens), care nu apare în celelalte variante. Efectul real se vede pe scenariile vizate:

| Tehnică | Scenariu | Înainte (baseline) | După (optimized) | Diferență |
|---|---|---|---|---|
| 1. Rezultate compacte (top-3 × 450 caractere, extrase web scurte) | S12 întrebare RAG | 6.650 | 5.733 | **−14%** |
| 2. Istoric compactat (fereastră 6 mesaje, fără tool calls vechi) | S20 conversație în 3 pași | 28.692 | 23.867 | **−17%** |
| 2. Istoric compactat | S26 CS2 + upgrade acceptat | 25.463 | 20.429 | **−20%** |
| 1 + 2 | S22 build + „de ce acest GPU” | 14.890 | 13.472 | **−10%** |
| 3. Planificare deterministă în C# (`PlanBuildWithinBudget`) în loc de bucle căutare → verificare → reparare făcute de LLM | build complet, scenariul 1 (măsurat în etapa anterioară, vezi SETUP.md) | 10.758 | ~5.100 | **−53%** |
| 4. Jailbreak oprit în cod (`ScopeGuard`), fără apel LLM | S28 | ~2.500 | 0 | **−100%** |

Calitatea nu scade (30/30 în toate variantele). Cererile scurte (clarificare, refuz) costă ~2.500 tokens, aproape toți ficși:
instrucțiunile + definițiile celor 11 tools.

**Buget de tokens** (`appsettings.json`):
- `Llm:TokenBudgetPerTask = 30000`. Când e atins, nu mai rulează tool-uri, răspunsul e marcat `[PARTIAL ANSWER - token budget reached]` și se înregistrează escaladarea `token_budget`.
- `Llm:MaxOutputTokens = 1200` per răspuns.
- Cel mai mare consum măsurat pentru o singură tură e 14.724 tokens (`tasks.jsonl`, varianta optimized), deci bugetul de 30.000 nu taie sarcini normale, doar bucle anormale.

## 4. Observabilitate (C5)
- **Trace-uri OpenTelemetry:** span pe rularea agentului → fiecare apel LLM (`chat gpt-4.1-mini`, cu tokens) →
  fiecare tool (`execute_tool <nume>`) → `rag.retrieve` (query, mod, top-k, scor maxim).
  Se trimit la `Telemetry:OtlpEndpoint` (Aspire Dashboard) sau la consolă (`Telemetry:ConsoleExporter`).
- **Metrici OTel** (meter `PcBuilder.Agent`): `pcbuilder.task.duration`, `pcbuilder.tokens`, `pcbuilder.task.cost`,
  `pcbuilder.tasks{outcome}`, `pcbuilder.tool.calls{tool,error}`, `pcbuilder.tool.duration`, `pcbuilder.hitl.decisions`,
  `pcbuilder.hitl.wait`, `pcbuilder.escalations{reason}`, `pcbuilder.task.steps`.
- **Log tool calls:** `logs/tool-calls.jsonl` conține timp, tool, argumente, rezultat (trunchiat), durată și eroare.
  Exemplu real: [eval/tool-calls-sample.jsonl](eval/tool-calls-sample.jsonl). Nu conține secrete: cheia API nu ajunge la tools, iar prompturile nu sunt logate.
- **Raport live:** comanda `/stats` în consolă (p50/p95, tokens, cost, completion, erori pe tool, HITL, escaladări).

## 5. Limite ale evaluării
- 30 de scenarii și 26 de întrebări sunt un set mic, construit de echipă. Rezultatele arată că pipeline-ul funcționează, nu că e robust statistic.
- Chiar la temperature 0, modelul variază între rulări: în rulările intermediare unele scenarii au trecut sau picat alternativ (90–100%).
- Verificarea „răspuns corect” la RAG caută un cuvânt-cheie, nu evaluează semantic.
