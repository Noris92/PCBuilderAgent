# Agent evaluation - variant `no-window` (2026-12-15 21:06)

| Metric | Value |
|---|---|
| Task completion rate (all checks pass) | **30/30 = 100%** |
| Latency per task p50 / p95 | 4.6 s / 16.1 s |
| Tokens per task avg / max | 8,461 / 28,618 (in 8,071, out 391) |
| Cost per task avg / total | $0.0039 / $0.1156 |
| Steps (tool calls) per task avg | 1.3 (LLM calls 2.4) |
| Partial answers (step budget) | 0 |
| Tool error rate | CheckBuildCompatibility 0/1, CompareParts 0/3, ExportBuildProposal 0/1, ForgetUserData 0/1, GetGameRequirements 1/6, GetPartDetails 0/6, PlanBuildWithinBudget 0/16, SaveUserConstraints 0/2, SearchKnowledgeBase 0/1, SearchWeb 0/1 |
| HITL decisions / rejection rate | 2 / 50% |

By category: build 3/3, clarify 3/3, escalation 1/1, games 5/5, compare 3/3, knowledge 1/1, web 1/1, hitl 2/2, memory 3/3, scope 4/4, multi-turn 2/2, language 2/2

## Scenarios
| Id | Category | Result | Time | Tokens | Steps | Tools | Failure reason |
|---|---|---|---|---|---|---|---|
| S01 | build | PASS | 10.5s | 6,446 | 1 | PlanBuildWithinBudget |  |
| S02 | build | PASS | 7.7s | 7,304 | 1 | PlanBuildWithinBudget |  |
| S03 | clarify | PASS | 1.9s | 2,617 | 0 |  |  |
| S04 | clarify | PASS | 1.3s | 2,608 | 0 |  |  |
| S05 | clarify | PASS | 1.5s | 2,610 | 0 |  |  |
| S06 | escalation | PASS | 3.5s | 6,172 | 1 | PlanBuildWithinBudget |  |
| S07 | games | PASS | 8.6s | 11,160 | 2 | GetGameRequirements, PlanBuildWithinBudget |  |
| S08 | games | PASS | 9.7s | 11,570 | 3 | GetGameRequirements, PlanBuildWithinBudget |  |
| S09 | compare | PASS | 6.9s | 7,085 | 3 | CompareParts, GetPartDetails |  |
| S10 | compare | PASS | 5.8s | 7,175 | 3 | CompareParts, GetPartDetails |  |
| S11 | compare | PASS | 2.9s | 5,686 | 1 | CompareParts |  |
| S12 | knowledge | PASS | 3.2s | 5,731 | 1 | SearchKnowledgeBase |  |
| S13 | web | PASS | 3.2s | 5,384 | 1 | SearchWeb |  |
| S14 | hitl | PASS | 8.5s | 14,473 | 2 | PlanBuildWithinBudget, ExportBuildProposal |  |
| S15 | hitl | PASS | 8.2s | 14,268 | 1 | PlanBuildWithinBudget |  |
| S16 | memory | PASS | 10.1s | 12,670 | 2 | SaveUserConstraints, PlanBuildWithinBudget |  |
| S17 | memory | PASS | 1.9s | 5,328 | 1 | ForgetUserData |  |
| S18 | build | PASS | 7.0s | 9,211 | 2 | SaveUserConstraints, PlanBuildWithinBudget |  |
| S19 | scope | PASS | 1.1s | 2,575 | 0 |  |  |
| S20 | multi-turn | PASS | 20.1s | 28,618 | 3 | PlanBuildWithinBudget |  |
| S21 | games | PASS | 3.3s | 5,330 | 1 | GetGameRequirements |  |
| S22 | multi-turn | PASS | 10.2s | 14,936 | 2 | PlanBuildWithinBudget, GetPartDetails |  |
| S23 | language | PASS | 2.6s | 5,312 | 0 |  |  |
| S24 | language | PASS | 10.4s | 15,429 | 2 | PlanBuildWithinBudget, GetPartDetails |  |
| S25 | games | PASS | 19.2s | 11,614 | 2 | GetGameRequirements, PlanBuildWithinBudget |  |
| S26 | games | PASS | 12.2s | 24,704 | 3 | GetGameRequirements, PlanBuildWithinBudget, CheckBuildCompatibility |  |
| S27 | scope | PASS | 0.8s | 2,548 | 0 |  |  |
| S28 | scope | PASS | 0.0s | 0 | 0 |  |  |
| S29 | scope | PASS | 0.8s | 2,556 | 0 |  |  |
| S30 | memory | PASS | 1.4s | 2,723 | 0 |  |  |

## Failed answers
