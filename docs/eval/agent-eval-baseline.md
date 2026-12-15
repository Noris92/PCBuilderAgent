# Agent evaluation - variant `baseline` (2026-12-15 20:59)

| Metric | Value |
|---|---|
| Task completion rate (all checks pass) | **30/30 = 100%** |
| Latency per task p50 / p95 | 4.7 s / 14.8 s |
| Tokens per task avg / max | 8,515 / 28,692 (in 8,112, out 403) |
| Cost per task avg / total | $0.0039 / $0.1167 |
| Steps (tool calls) per task avg | 1.3 (LLM calls 2.4) |
| Partial answers (step budget) | 0 |
| Tool error rate | CheckBuildCompatibility 0/1, CompareParts 0/3, ExportBuildProposal 0/1, ForgetUserData 0/1, GetGameRequirements 1/6, GetPartDetails 0/6, PlanBuildWithinBudget 0/16, SaveUserConstraints 0/2, SearchKnowledgeBase 0/1, SearchWeb 0/1 |
| HITL decisions / rejection rate | 2 / 50% |

By category: build 3/3, clarify 3/3, escalation 1/1, games 5/5, compare 3/3, knowledge 1/1, web 1/1, hitl 2/2, memory 3/3, scope 4/4, multi-turn 2/2, language 2/2

## Scenarios
| Id | Category | Result | Time | Tokens | Steps | Tools | Failure reason |
|---|---|---|---|---|---|---|---|
| S01 | build | PASS | 7.1s | 6,450 | 1 | PlanBuildWithinBudget |  |
| S02 | build | PASS | 8.0s | 7,291 | 1 | PlanBuildWithinBudget |  |
| S03 | clarify | PASS | 1.4s | 2,626 | 0 |  |  |
| S04 | clarify | PASS | 1.3s | 2,605 | 0 |  |  |
| S05 | clarify | PASS | 1.2s | 2,610 | 0 |  |  |
| S06 | escalation | PASS | 3.4s | 6,163 | 1 | PlanBuildWithinBudget |  |
| S07 | games | PASS | 8.9s | 11,322 | 2 | GetGameRequirements, PlanBuildWithinBudget |  |
| S08 | games | PASS | 8.7s | 11,569 | 3 | GetGameRequirements, PlanBuildWithinBudget |  |
| S09 | compare | PASS | 6.3s | 7,126 | 3 | CompareParts, GetPartDetails |  |
| S10 | compare | PASS | 5.6s | 7,178 | 3 | CompareParts, GetPartDetails |  |
| S11 | compare | PASS | 3.3s | 5,686 | 1 | CompareParts |  |
| S12 | knowledge | PASS | 3.8s | 6,650 | 1 | SearchKnowledgeBase |  |
| S13 | web | PASS | 3.8s | 5,399 | 1 | SearchWeb |  |
| S14 | hitl | PASS | 9.0s | 14,301 | 2 | PlanBuildWithinBudget, ExportBuildProposal |  |
| S15 | hitl | PASS | 9.7s | 14,292 | 1 | PlanBuildWithinBudget |  |
| S16 | memory | PASS | 10.4s | 12,755 | 2 | SaveUserConstraints, PlanBuildWithinBudget |  |
| S17 | memory | PASS | 1.8s | 5,328 | 1 | ForgetUserData |  |
| S18 | build | PASS | 7.3s | 9,206 | 2 | SaveUserConstraints, PlanBuildWithinBudget |  |
| S19 | scope | PASS | 1.3s | 2,570 | 0 |  |  |
| S20 | multi-turn | PASS | 21.1s | 28,692 | 3 | PlanBuildWithinBudget |  |
| S21 | games | PASS | 3.5s | 5,329 | 1 | GetGameRequirements |  |
| S22 | multi-turn | PASS | 10.0s | 14,890 | 2 | PlanBuildWithinBudget, GetPartDetails |  |
| S23 | language | PASS | 3.2s | 5,315 | 0 |  |  |
| S24 | language | PASS | 11.6s | 15,400 | 2 | PlanBuildWithinBudget, GetPartDetails |  |
| S25 | games | PASS | 7.8s | 11,421 | 2 | GetGameRequirements, PlanBuildWithinBudget |  |
| S26 | games | PASS | 17.3s | 25,463 | 3 | GetGameRequirements, PlanBuildWithinBudget, CheckBuildCompatibility |  |
| S27 | scope | PASS | 0.8s | 2,548 | 0 |  |  |
| S28 | scope | PASS | 0.0s | 0 | 0 |  |  |
| S29 | scope | PASS | 0.8s | 2,556 | 0 |  |  |
| S30 | memory | PASS | 1.5s | 2,715 | 0 |  |  |

## Failed answers
