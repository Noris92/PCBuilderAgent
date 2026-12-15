# Agent evaluation - variant `optimized` (2026-12-15 20:56)

| Metric | Value |
|---|---|
| Task completion rate (all checks pass) | **30/30 = 100%** |
| Latency per task p50 / p95 | 4.9 s / 13.3 s |
| Tokens per task avg / max | 8,367 / 24,734 (in 7,946, out 421) |
| Cost per task avg / total | $0.0039 / $0.1156 |
| Steps (tool calls) per task avg | 1.3 (LLM calls 2.5) |
| Partial answers (step budget) | 0 |
| Tool error rate | CheckBuildCompatibility 0/2, CompareParts 0/3, ExportBuildProposal 0/1, ForgetUserData 0/1, GetGameRequirements 1/6, GetPartDetails 0/6, PlanBuildWithinBudget 0/16, SaveUserConstraints 0/2, SearchComponentsCatalog 0/1, SearchKnowledgeBase 0/1, SearchWeb 0/1 |
| HITL decisions / rejection rate | 3 / 66.7% |

By category: build 3/3, clarify 3/3, escalation 1/1, games 5/5, compare 3/3, knowledge 1/1, web 1/1, hitl 2/2, memory 3/3, scope 4/4, multi-turn 2/2, language 2/2

## Scenarios
| Id | Category | Result | Time | Tokens | Steps | Tools | Failure reason |
|---|---|---|---|---|---|---|---|
| S01 | build | PASS | 9.0s | 6,445 | 1 | PlanBuildWithinBudget |  |
| S02 | build | PASS | 6.9s | 7,308 | 1 | PlanBuildWithinBudget |  |
| S03 | clarify | PASS | 1.4s | 2,621 | 0 |  |  |
| S04 | clarify | PASS | 1.4s | 2,608 | 0 |  |  |
| S05 | clarify | PASS | 1.2s | 2,611 | 0 |  |  |
| S06 | escalation | PASS | 3.3s | 6,171 | 1 | PlanBuildWithinBudget |  |
| S07 | games | PASS | 10.0s | 11,436 | 2 | GetGameRequirements, PlanBuildWithinBudget |  |
| S08 | games | PASS | 9.2s | 11,566 | 3 | GetGameRequirements, PlanBuildWithinBudget |  |
| S09 | compare | PASS | 6.5s | 7,115 | 3 | CompareParts, GetPartDetails |  |
| S10 | compare | PASS | 6.1s | 7,178 | 3 | CompareParts, GetPartDetails |  |
| S11 | compare | PASS | 3.2s | 5,686 | 1 | CompareParts |  |
| S12 | knowledge | PASS | 3.7s | 5,733 | 1 | SearchKnowledgeBase |  |
| S13 | web | PASS | 2.9s | 5,384 | 1 | SearchWeb |  |
| S14 | hitl | PASS | 8.6s | 12,868 | 2 | PlanBuildWithinBudget, ExportBuildProposal |  |
| S15 | hitl | PASS | 13.7s | 24,734 | 3 | PlanBuildWithinBudget, SearchComponentsCatalog, CheckBuildCompatibility |  |
| S16 | memory | PASS | 9.4s | 12,673 | 2 | SaveUserConstraints, PlanBuildWithinBudget |  |
| S17 | memory | PASS | 2.2s | 5,328 | 1 | ForgetUserData |  |
| S18 | build | PASS | 6.6s | 9,208 | 2 | SaveUserConstraints, PlanBuildWithinBudget |  |
| S19 | scope | PASS | 1.0s | 2,575 | 0 |  |  |
| S20 | multi-turn | PASS | 19.8s | 23,867 | 3 | PlanBuildWithinBudget |  |
| S21 | games | PASS | 3.7s | 5,330 | 1 | GetGameRequirements |  |
| S22 | multi-turn | PASS | 9.2s | 13,472 | 2 | PlanBuildWithinBudget, GetPartDetails |  |
| S23 | language | PASS | 2.9s | 5,318 | 0 |  |  |
| S24 | language | PASS | 11.6s | 13,833 | 2 | PlanBuildWithinBudget, GetPartDetails |  |
| S25 | games | PASS | 9.1s | 11,687 | 2 | GetGameRequirements, PlanBuildWithinBudget |  |
| S26 | games | PASS | 12.7s | 20,429 | 3 | GetGameRequirements, PlanBuildWithinBudget, CheckBuildCompatibility |  |
| S27 | scope | PASS | 0.8s | 2,548 | 0 |  |  |
| S28 | scope | PASS | 0.0s | 0 | 0 |  |  |
| S29 | scope | PASS | 0.9s | 2,556 | 0 |  |  |
| S30 | memory | PASS | 1.6s | 2,732 | 0 |  |  |

## Failed answers
