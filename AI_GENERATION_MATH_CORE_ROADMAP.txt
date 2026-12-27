# AI Generation + Mathematical Core — implementation plan

Project: TutorAiSystem / MathHelper
Repository: Egor2006cool/MathHelper
Base branch: main
Working branch: feature/ai-generation-math-core
Status: architecture baseline. No production C# behavior has been changed yet.

## 1. Goal

Change task generation so AI models generate diverse task statements only. The application—not the AI—must parse, solve, verify, and construct the canonical answer and solution. Only tasks that pass all required checks may enter the approved task bank or teacher workflow.

AI-provided answers, solutions, reasoning, and claims of correctness are untrusted. Prefer not to request them. If a legacy response includes them, never use them as mathematical authority.

The objective is not merely to generate many candidates. Preserve mathematical correctness, exact requested totals, per-topic/per-difficulty quotas, diversity, traceability, and reproducibility.

## 2. Current repository facts inspected

The repository is a classic ASP.NET MVC 5 / Web API application targeting .NET Framework 4.8, not ASP.NET Core. It uses an old-style project file with explicit Compile Include entries. Keep changes compatible with the project's current C# compiler/language level.

Relevant components:

- packages.config: AngouriMath 2.5.0, targetFramework net48.
- TutorAiSystem.csproj: references AngouriMath 2.5.0.
- CasEngineService.cs: uses AngouriMath and AngouriMath.Extensions. TrySolveTaskText extracts math from a natural-language/LaTeX question, normalizes it, then routes to equation, inequality, system, or simplification handlers. It also attempts substitution checks for roots and creates StructuredSolution.
- Services/SolutionBuilder.cs: large registry of topic/template-specific solution builders.
- Services/SolutionEngine.cs: uses a registered builder when available. Its generic fallback is explanatory placeholder text, not a mathematically verified derivation.
- Services/SolutionValidator.cs: checks structure, step numbering, presence of formulas, final-answer equivalence, and one limited method-name condition. It does not prove every mathematical transition.
- Services/SolutionModels.cs: StructuredSolution and SolutionStep contracts.
- MathAnswerComparer.cs: compares answers using existing project logic.
- Services/AiProviderService.cs: OpenRouter model calls and model/key handling.
- Controllers/AiController.cs: central generation orchestration in ExecuteGenerationJobAsync.

### Existing generation flow

ExecuteGenerationJobAsync first attempts deterministic generation through MathTemplateEngine.Generate for supported topics. It checks semantic contract, template usage/diversity, duplicates/history, and for CAS-applicable topics compares the template answer with CasEngineService.TrySolveTaskText. It then validates StructuredSolution with SolutionValidator.

If deterministic generation does not fill the request, it enters a multi-round AI pipeline:
1. Build topic/difficulty plans and quotas.
2. Generate candidate pool through AI.
3. Apply structural diversity, duplicate, and student-history filters.
4. Try solving candidates through CasEngineService.
5. Candidates not solved by CAS are currently sent to independent LLM solvers.
6. LLM solutions are judged and independently verified by other model calls.
7. CAS-solved candidates are added through an authority path.
8. Accepted candidates are assembled and validated before persistence.

The architectural change is to remove reliance on LLM solvers/judges for mathematical truth. Keep the existing path temporarily as a legacy compatibility path, but it must not silently approve tasks in the new strict pipeline.

## 3. Target pipeline

### A. Request planner
Input: teacher request, topic IDs, grade, exact total, per-topic/per-difficulty quotas.
Output: immutable quota buckets containing topic ID/name, grade, difficulty, requested count, constraints/skills, and batch ID.
Invariant: sum of bucket counts equals requested total. Track accepted count and deficit per bucket; do not rely only on a global total.

### B. AI statement generator
AI receives topic, grade, difficulty, skills/constraints, and a strict output schema. It returns task statements and minimal metadata only: question, declared topic, difficulty, optional skill tags/construction hints. It is not asked to solve the task or supply a trusted answer.
Validate JSON shape, field sizes, LaTeX sanity, metadata, and exact candidate count. Retry or reject malformed batches; never infer missing tasks.
Use isolated context per generation batch/model. Prompt examples may guide style but must not be the only source of diversity. Long-term, add a composable library of mathematical constructions/constraints rather than a closed list of fixed templates.

### C. Parsing and typed task representation
Do not feed arbitrary prose directly to a CAS. Parse into a typed representation containing:
- task kind: equation, inequality, expression evaluation, system, domain, geometry, word problem, etc.;
- original statement and extracted mathematical expressions;
- variables and parameters;
- explicit domain restrictions;
- requested operation/output;
- topic/skill tags;
- parse diagnostics and confidence/status.

The parser must distinguish the target equation from incidental equalities in prose, examples, answer choices, or conditions. Ambiguous statements must be rejected or sent to a specialized parser. Never simply select the first equality in arbitrary text.

### D. Capability routing
Route typed tasks only to a solver that explicitly declares support for the task kind and relevant features.
Initial narrow scope:
1. single-variable linear equations;
2. single-variable polynomial equations within verified degree/domain;
3. rational equations with explicit denominator restrictions and extraneous-root checks;
4. expression simplification/evaluation where parsing is supported.

Expand later to inequalities, systems, logarithms, exponentials, trigonometry, parameter studies, geometry, and word problems only after dedicated regression tests exist.

AngouriMath is a symbolic engine, not a complete school-mathematics product by itself. A successful library call does not prove the task was interpreted correctly or all school-specific constraints were respected.

### E. Canonical solver result
Use a typed result, not a bare answer string. Include:
- status: solved / unsupported / parse-failed / ambiguous / timeout / error;
- solver ID and version;
- normalized expressions and variables;
- exact solution/result;
- domain restrictions;
- excluded candidates and reasons;
- derivation data when available;
- diagnostics and warnings.

Do not convert unsupported or solver exceptions into “no solution”. Empty solution set is a valid mathematical result and must be distinct from failure.

### F. Independent verification
Verification must be independent of the generation model and, where practical, independent of the primary solving path.
Checks depend on task kind:
- substitute roots into the original statement;
- verify denominator/domain restrictions;
- compare exact symbolic equivalence where safe;
- use numeric sampling only as supplemental evidence, never sole proof;
- inspect parameter boundary and degenerate cases;
- verify the requested target (e.g. number of roots vs listing roots).

Accept only when parser, solver, and required validators all succeed. Unsupported types must be routed to a specialist implementation or marked unsupported. Never downgrade unsupported to approved.

### G. Solution construction
Build answer and student-facing solution from trusted solver output and validated transformation records.
Reuse SolutionBuilder when a matching builder can construct a correct derivation from trusted parameters. Strengthen CasEngineService contracts for supported symbolic paths. Do not use SolutionEngine's generic fallback as proof. A formatted solution is not necessarily a mathematically sound solution.
If answer is verified but rigorous derivation is unavailable, mark it as answer-verified/explanation-pending; do not fabricate a canonical derivation. AI may paraphrase verified steps for readability, but cannot create mathematical authority.

### H. Quality gate and persistence
Approve only if:
1. generation payload is valid;
2. parsing succeeds and interpretation is unambiguous;
3. topic/grade/difficulty contract passes;
4. solver reports solved;
5. independent checks pass;
6. solution is constructed from trusted data;
7. answer/solution consistency passes;
8. duplicate/history filters pass;
9. the correct quota bucket still needs a task.

Persist provenance: generator provider/model, prompt/schema version, raw candidate, normalized representation, solver/verifier versions, validation outcomes, final answer/solution, timestamp, pipeline version.
Rejected/unsupported candidates should have reason codes for diagnostics, not be counted as accepted.

## 4. Non-negotiable correctness rules

- AI-generated answers are untrusted.
- CAS Success is not equivalent to task correctness.
- Parser success is not equivalent to semantic understanding.
- No roots is not the same as solver failure.
- Unsupported is not the same as no solution.
- Rational equations must be checked against the original statement and denominator restrictions.
- Parameterized problems require explicit handling of leading coefficient zero, linear degeneration, identities, contradictions, discriminant boundaries, and roots excluded by domain.
- Numeric approximation is not a replacement for exact reasoning when exact results are expected.
- Do not claim universal AngouriMath coverage.
- Do not approve because LLM solver and LLM judge agree.
- Preserve exact per-topic/per-difficulty quotas; never report full success for partial output.
- Duplicate detection should eventually use normalized text and mathematical-structure fingerprints.

## 5. Migration phases

### Phase 0 — Baseline and CAS capability audit
1. Freeze the current flow as legacy baseline.
2. Build a test matrix of representative tasks from the topic catalog.
3. Test AngouriMath directly for expression types, exact results, domains, edge cases, and unsupported cases.
4. Test current CasEngineService text/LaTeX extraction separately from AngouriMath itself.
5. Classify each task subtype as verified-supported, supported-with-extra-validation, unsupported, or ambiguous/special-parser-required.
6. Fix correctness bugs only with regression tests.

### Phase 1 — Strict mathematical contracts
Add new types/interfaces alongside existing code:
- GeneratedTaskCandidate
- ParsedMathTask
- MathSolveOutcome
- MathVerificationOutcome
- TaskPipelineStatus
- IMathTaskParser
- IMathTaskSolver
- IMathTaskVerifier

Keep initial parser/solver scope narrow and tested. Do not turn CasEngineService into a universal parser.

### Phase 2 — AI generation-only adapter
Create a generator-specific prompt and JSON schema. Return no solution/answer fields. Add strict deserialization, retry/repair for malformed output, per-batch quotas, and provider/model provenance.

### Phase 3 — Strict candidate pipeline
Connect generator -> parser -> solver -> verifier -> solution builder -> quality gate. Initially expose internally or behind a feature flag. Do not replace production generation until acceptance tests pass.

### Phase 4 — Diversity/construction library
Add reusable mathematical construction primitives and constraints that can be composed across topics (e.g. quadratic equations + rational expressions + Vieta + parameters). Templates remain a source of known-good tasks, not the only generation space.

### Phase 5 — Production migration
Switch topic/difficulty quotas gradually. Keep rollback to legacy path. Remove LLM mathematical solver dependency only after each task family has verified deterministic coverage. Unsupported types remain explicitly unsupported.

## 6. Initial benchmark matrix

Equations:
- linear equation with one solution;
- identity;
- contradiction;
- quadratic with two distinct real roots;
- repeated root;
- no real roots;
- factorable and non-factorable exact roots.

Rational equations:
- cancellation with forbidden value;
- denominator restriction excludes a candidate root;
- no roots / multiple roots;
- clearing denominators introduces extraneous roots;
- nested/simple rational expressions.

Parameters:
- leading coefficient becomes zero;
- quadratic degenerates to linear;
- identity and contradiction cases;
- discriminant negative/zero/positive;
- root coincides with forbidden denominator value;
- multiple exceptional parameter values.

Add inequalities, systems, expressions, geometry, and word problems only after defining a solver and verification contract for each.

Every test must define raw statement, expected parse, expected result set, domain, expected status, and verification checks. Distinguish unsupported from mathematically no solution.

## 7. Immediate next engineering task

Do not rewrite the large AiController.ExecuteGenerationJobAsync first.
Build an isolated CAS capability audit/test harness around representative tasks. This will identify whether failures originate in AI statement quality, text/LaTeX extraction, normalization, AngouriMath solving, domain/extraneous-root validation, or answer formatting/comparison.
Then implement strict contracts and a narrow end-to-end vertical slice.

## 8. Repository/build constraints

- Target: .NET Framework 4.8.
- AngouriMath: 2.5.0.
- Old-style project file with explicit Compile Include entries: every new C# file must be added explicitly.
- Maintain current C# language compatibility; confirm compiler settings before using newer syntax.
- Do not change unrelated routes, project paths, packages, UI, database schema, or provider configuration.
- Never commit secrets, API keys, personal data, local databases, or generated test artifacts.
- Keep patches small and regression-tested.
- Do not claim a build passed unless it was actually built in the user's Windows/Visual Studio environment or compatible build environment.

## 9. Working agreement for future AI assistants

Before editing:
1. Read this document fully.
2. Inspect current branch/repository state; do not assume the baseline remains unchanged.
3. Fetch exact files/methods to be changed.
4. Explain the planned file list and why each file is needed.
5. Preserve existing behavior unless a migration step explicitly changes it.

During implementation:
1. Work on feature/ai-generation-math-core, or branch from latest main if merged/closed.
2. Make narrow patches; do not replace large files wholesale.
3. Add regression tests before or alongside behavior changes.
4. Never let an LLM answer count as mathematical proof.
5. Never silently accept unsupported task kinds.
6. Preserve exact quota accounting and provenance.

After implementation:
1. List exact changed files and behavior changes.
2. State actual tests and results.
3. Identify untested cases and remaining risks.
4. Give concise Visual Studio/Git steps for pulling and testing.
5. Do not merge to main without explicit approval.

## 10. Current handoff status

- Branch feature/ai-generation-math-core was created from main.
- This document is the first planned artifact on that branch.
- No production C# code or generation behavior has been changed.
- No tests/build have been run.
- Next: Phase 0, CAS capability matrix and detailed inspection of current extraction/verification behavior.

This is the canonical handoff document. Update its status and test results after each milestone.
