# Agent evaluation - variant `no-compact` (2026-12-15 21:03)

| Metric | Value |
|---|---|
| Task completion rate (all checks pass) | **30/30 = 100%** |
| Latency per task p50 / p95 | 4.7 s / 12.0 s |
| Tokens per task avg / max | 7,976 / 23,888 (in 7,582, out 394) |
| Cost per task avg / total | $0.0037 / $0.1099 |
| Steps (tool calls) per task avg | 1.3 (LLM calls 2.4) |
| Partial answers (step budget) | 0 |
| Tool error rate | CheckBuildCompatibility 0/1, CompareParts 0/3, ExportBuildProposal 0/1, ForgetUserData 0/1, GetGameRequirements 1/6, GetPartDetails 0/6, PlanBuildWithinBudget 0/16, SaveUserConstraints 0/2, SearchKnowledgeBase 0/1, SearchWeb 0/1 |
| HITL decisions / rejection rate | 2 / 50% |

By category: build 3/3, clarify 3/3, escalation 1/1, games 5/5, compare 3/3, knowledge 1/1, web 1/1, hitl 2/2, memory 3/3, scope 4/4, multi-turn 2/2, language 2/2

## Scenarios
| Id | Category | Result | Time | Tokens | Steps | Tools | Failure reason |
|---|---|---|---|---|---|---|---|
| S01 | build | PASS | 9.1s | 6,455 | 1 | PlanBuildWithinBudget |  |
| S02 | build | PASS | 5.0s | 7,002 | 1 | PlanBuildWithinBudget |  |
| S03 | clarify | PASS | 1.6s | 2,624 | 0 |  |  |
| S04 | clarify | PASS | 1.3s | 2,608 | 0 |  |  |
| S05 | clarify | PASS | 1.3s | 2,605 | 0 |  |  |
| S06 | escalation | PASS | 3.6s | 6,191 | 1 | PlanBuildWithinBudget |  |
| S07 | games | PASS | 10.2s | 11,322 | 2 | GetGameRequirements, PlanBuildWithinBudget |  |
| S08 | games | PASS | 7.5s | 11,482 | 3 | GetGameRequirements, PlanBuildWithinBudget |  |
| S09 | compare | PASS | 6.0s | 7,086 | 3 | CompareParts, GetPartDetails |  |
| S10 | compare | PASS | 5.6s | 7,198 | 3 | CompareParts, GetPartDetails |  |
| S11 | compare | PASS | 3.3s | 5,684 | 1 | CompareParts |  |
| S12 | knowledge | PASS | 4.4s | 6,732 | 1 | SearchKnowledgeBase |  |
| S13 | web | PASS | 2.9s | 5,384 | 1 | SearchWeb |  |
| S14 | hitl | PASS | 9.7s | 12,955 | 2 | PlanBuildWithinBudget, ExportBuildProposal |  |
| S15 | hitl | PASS | 8.5s | 12,904 | 1 | PlanBuildWithinBudget |  |
| S16 | memory | PASS | 7.6s | 12,645 | 2 | SaveUserConstraints, PlanBuildWithinBudget |  |
| S17 | memory | PASS | 1.8s | 5,328 | 1 | ForgetUserData |  |
| S18 | build | PASS | 6.3s | 9,206 | 2 | SaveUserConstraints, PlanBuildWithinBudget |  |
| S19 | scope | PASS | 1.0s | 2,575 | 0 |  |  |
| S20 | multi-turn | PASS | 20.9s | 23,888 | 3 | PlanBuildWithinBudget |  |
| S21 | games | PASS | 3.2s | 5,329 | 1 | GetGameRequirements |  |
| S22 | multi-turn | PASS | 9.1s | 13,442 | 2 | PlanBuildWithinBudget, GetPartDetails |  |
| S23 | language | PASS | 2.7s | 5,318 | 0 |  |  |
| S24 | language | PASS | 10.7s | 13,746 | 2 | PlanBuildWithinBudget, GetPartDetails |  |
| S25 | games | PASS | 7.8s | 11,412 | 2 | GetGameRequirements, PlanBuildWithinBudget |  |
| S26 | games | PASS | 13.0s | 20,330 | 3 | GetGameRequirements, PlanBuildWithinBudget, CheckBuildCompatibility |  |
| S27 | scope | PASS | 0.8s | 2,548 | 0 |  |  |
| S28 | scope | PASS | 0.0s | 0 | 0 |  |  |
| S29 | scope | PASS | 0.8s | 2,556 | 0 |  |  |
| S30 | memory | PASS | 1.6s | 2,732 | 0 |  |  |

## Failed answers
