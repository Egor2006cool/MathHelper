using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Hosting;
using TutorAiSystem.Services;

namespace TutorAiSystem.Tests
{
    public static class SolutionRegressionTest
    {
        public static void Run()
        {
            try
            {
                TopicCatalogService.EnsureLoaded();
                var topics = TopicCatalogService.GetAll();
                if (topics == null || !topics.Any()) return;

                // Диагностика наличия тем в каталоге.
                var requiredTopicIds = new[]
                {
                    // Темы 65–69
                    "math-05-nat-ops",
                    "math-05-rounding",
                    "math-06-rational-ops",
                    "math-06-fract-mixed-ops",
                    "alg-07-monomials-poly",

                    // Темы 70–74
                    "alg-08-intervals",
                    "alg-08-integer-powers",
                    "alg-09-nonlinear-systems",
                    "geom-09-trig-basic",
                    "alg-10-func-analysis-deriv",

                    "alg-11-log-func",
                    "geom-11-revolution-bodies",
                    "math-05-word-sum-diff-parts",
                    "math-05-motion-formulas",
                    "math-06-dec-ops",

                    "math-05-div-remainder",
                    "math-05-divisibility",
                    "math-05-primes-gcd-lcm",
                    "math-05-equations",
                    "math-05-fractions-basic",

                    "math-05-powers",
                    "math-06-dec-mult-div",
                    "math-06-percents-basic",
                    "math-06-percents-tasks",
                    "math-06-proportions",

                    "math-06-prop-dependence",
                    "math-06-circle-geometry",
                    "math-06-equations-brackets",
                    "alg-09-rational-expressions",
                    "alg-09-rational-equations",

                    "alg-09-quadratic-func",
                    "alg-09-quadratic-ineq",
                    "alg-09-interval-method",
                    "alg-09-progressions",
                    "alg-09-complex-word-problems",

                    "alg-10-trig-functions",
                    "alg-10-trig-formulas",
                    "alg-10-inverse-trig",
                    "alg-10-trig-eq",
                    "alg-10-derivative-meaning",

                    "alg-10-diff-rules",
                    "geom-10-stereometry-axioms",
                    "geom-10-skew-lines",
                    "geom-10-parallel-line-plane",
                    "geom-10-parallel-planes",

                    "geom-10-perp-line-plane",
                    "geom-10-space-angles",
                    "geom-10-space-distances",
                    "geom-10-cross-sections",
                    "alg-11-exponential-func",

                    "alg-11-exponential-eq",
                    "alg-11-exponential-ineq",
                    "alg-11-log-calc",
                    "alg-11-log-eq",
                    "alg-11-log-ineq",

                    // Пакет 120–124
                    "alg-11-irrational-eq",
                    "alg-11-parameters",
                    "geom-11-polyhedra",
                    "geom-11-volumes-surfaces",
                    "geom-11-body-combinations",

                    "alg-11-power-function",
"geom-11-pyramid",
"geom-11-cone",
"geom-11-sphere-ball",
"geom-11-regular-polyhedra",

"alg-08-rational-fractions",
"geom-07-right-triangle-30",
"geom-08-pythagoras",

"geom-07-circle",
"geom-08-circle-tangent",
"geom-09-inscribed-circumscribed-circles",
"geom-09-circles-quadrilaterals",
"alg-10-irrational-equations"
                };

                var catalogIds = new HashSet<string>(
                    topics.Select(t => t.Id),
                    StringComparer.OrdinalIgnoreCase);

                var missingTopicIds = requiredTopicIds
                    .Where(id => !catalogIds.Contains(id))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                if (missingTopicIds.Length > 0)
                {
                    System.Diagnostics.Debug.WriteLine(
                        "[SolutionRegressionTest] Темы отсутствуют в каталоге: " +
                        string.Join(", ", missingTopicIds));
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine(
                        "[SolutionRegressionTest] Все ID из списка диагностики присутствуют в каталоге.");
                }

                var difficulties = new[]
                {
                    "Базовый",
                    "Средний",
                    "Сложный"
                };

                int totalTested = 0;
                int validSolutions = 0;
                int invalidSolutions = 0;
                int missingSteps = 0;
                int wrongAnswers = 0;

                var failuresLog = new List<string>();

                // Все уникальные темы, которые фактически попали в тест.
                var testedTopicIds = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                int duplicateTopicRowsSkipped = 0;
                var duplicateTopicIds = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                foreach (var topic in topics)
                {
                    // Проверяем расширенный пул стабильных тем.
                    if (topic.Id != "alg-08-quad-eq" &&
                        topic.Id != "alg-07-linear-eq" &&
                        topic.Id != "alg-08-inequalities" &&
                        topic.Id != "alg-07-powers" &&
                        topic.Id != "alg-08-square-roots" &&
                        topic.Id != "alg-07-rational-fractions" &&
                        topic.Id != "alg-08-inverse-prop" &&
                        topic.Id != "alg-08-intervals" &&
                        topic.Id != "alg-08-fractional-eq" &&
                        topic.Id != "alg-08-biquad-eq" &&
                        topic.Id != "alg-08-integer-powers" &&
                        topic.Id != "alg-08-word-problems" &&
                        topic.Id != "alg-07-monomials-poly" &&
                        topic.Id != "alg-07-mult-formulas" &&
                        topic.Id != "alg-07-factoring" &&
                        topic.Id != "alg-07-linear-func" &&
                        topic.Id != "alg-07-linear-systems" &&
                        topic.Id != "geom-07-basic-measure" &&
                        topic.Id != "geom-07-adjacent-vertical" &&
                        topic.Id != "geom-07-parallel-secant" &&
                        topic.Id != "geom-07-triangles-elements" &&
                        topic.Id != "geom-08-quadrilaterals" &&
                        topic.Id != "geom-08-thales-midline" &&
                        topic.Id != "geom-08-circle-angles-chords" &&
                        topic.Id != "alg-09-function-properties" &&
                        topic.Id != "alg-10-radicals-n" &&
                        topic.Id != "geom-11-volumes-surfaces" &&
                        topic.Id != "geom-11-vectors-space" &&
                        topic.Id != "math-05-geometry-basic" &&
                        topic.Id != "math-06-coord-plane" &&
                        topic.Id != "math-06-prop-division" &&
                        topic.Id != "geom-07-parallel-secant" &&
                        topic.Id != "geom-07-circle-tangent" &&
                        topic.Id != "alg-08-inverse-prop" &&
                        topic.Id != "geom-08-quadrilaterals" &&
                        topic.Id != "geom-09-triangle-area-formulas" &&
                        topic.Id != "geom-09-regular-polygons" &&
                        topic.Id != "alg-10-rational-powers" &&
                        topic.Id != "geom-10-perp-theorem-3" &&
                        topic.Id != "geom-11-polyhedra" &&
                        topic.Id != "math-05-nat-ops" &&
                        topic.Id != "math-05-rounding" &&
                        topic.Id != "math-06-rational-ops" &&
                        topic.Id != "math-06-fract-mixed-ops" &&
                        topic.Id != "alg-07-monomials-poly" &&
                        topic.Id != "alg-08-intervals" &&
                        topic.Id != "alg-08-integer-powers" &&
                        topic.Id != "alg-09-nonlinear-systems" &&
                        topic.Id != "geom-09-trig-basic" &&
                        topic.Id != "alg-10-func-analysis-deriv" &&
                        topic.Id != "alg-11-log-func" &&
                        topic.Id != "geom-11-revolution-bodies" &&
                        topic.Id != "math-05-word-sum-diff-parts" &&
                        topic.Id != "math-05-motion-formulas" &&
                        topic.Id != "math-06-dec-ops" &&
                        topic.Id != "math-05-div-remainder" &&
                        topic.Id != "math-05-divisibility" &&
                        topic.Id != "math-05-primes-gcd-lcm" &&
                        topic.Id != "math-05-equations" &&
                        topic.Id != "math-05-fractions-basic" &&
                        topic.Id != "math-05-powers" &&
                        topic.Id != "math-06-dec-mult-div" &&
                        topic.Id != "math-06-percents-basic" &&
                        topic.Id != "math-06-percents-tasks" &&
                        topic.Id != "math-06-proportions" &&
                        topic.Id != "math-06-prop-dependence" &&
                        topic.Id != "math-06-circle-geometry" &&
                        topic.Id != "math-06-equations-brackets" &&
                        topic.Id != "alg-09-rational-expressions" &&
                        topic.Id != "alg-09-rational-equations" &&
                        topic.Id != "alg-09-quadratic-func" &&
                        topic.Id != "alg-09-quadratic-ineq" &&
                        topic.Id != "alg-09-interval-method" &&
                        topic.Id != "alg-09-progressions" &&
                        topic.Id != "alg-09-complex-word-problems" &&
                        topic.Id != "alg-10-trig-functions" &&
                        topic.Id != "alg-10-trig-formulas" &&
                        topic.Id != "alg-10-inverse-trig" &&
                        topic.Id != "alg-10-trig-eq" &&
                        topic.Id != "alg-10-derivative-meaning" &&
                        topic.Id != "alg-10-diff-rules" &&
                        topic.Id != "geom-10-stereometry-axioms" &&
                        topic.Id != "geom-10-skew-lines" &&
                        topic.Id != "geom-10-parallel-line-plane" &&
                        topic.Id != "geom-10-parallel-planes" &&
                        topic.Id != "geom-10-perp-line-plane" &&
                        topic.Id != "geom-10-space-angles" &&
                        topic.Id != "geom-10-space-distances" &&
                        topic.Id != "geom-10-cross-sections" &&
                        topic.Id != "alg-11-exponential-func" &&
                        topic.Id != "alg-11-exponential-eq" &&
                        topic.Id != "alg-11-exponential-ineq" &&
                        topic.Id != "alg-11-log-calc" &&
                        topic.Id != "alg-11-log-eq" &&
                        topic.Id != "alg-11-log-ineq" &&
                        topic.Id != "alg-11-irrational-eq" &&
                        topic.Id != "alg-11-parameters" &&
                        topic.Id != "geom-11-polyhedra" &&
                        topic.Id != "geom-11-volumes-surfaces" &&
                        topic.Id != "geom-11-body-combinations" &&
                        topic.Id != "alg-11-power-function" &&
                        topic.Id != "geom-11-pyramid" &&
                        topic.Id != "geom-11-cone" &&
                        topic.Id != "geom-11-sphere-ball" &&
                        topic.Id != "geom-11-regular-polyhedra"
                        && topic.Id != "alg-09-rational-expressions"
&& topic.Id != "alg-09-rational-equations"
&& topic.Id != "alg-08-rational-fractions"
&& topic.Id != "geom-07-right-triangle-30"
&& topic.Id != "geom-08-pythagoras"
                        && topic.Id != "geom-07-circle"
&& topic.Id != "geom-08-circle-tangent"
&& topic.Id != "geom-09-inscribed-circumscribed-circles"
&& topic.Id != "geom-09-circles-quadrilaterals"
&& topic.Id != "alg-10-irrational-equations" &&
                        topic.Id != "geom-07-triangle-congruence")
                    {
                        continue;
                    }

                    // Фиксируем тему только после прохождения фильтра.
                    if (!testedTopicIds.Add(topic.Id))
                    {
                        duplicateTopicRowsSkipped++;
                        duplicateTopicIds.Add(topic.Id);
                        continue;
                    }

                    foreach (var diff in difficulties)
                    {
                        // Пять проверок для каждой комбинации темы и сложности.
                        for (int i = 0; i < 5; i++)
                        {
                            totalTested++;

                            try
                            {
                                var model = MathTemplateEngine.Generate(
                                    topic.Id,
                                    diff);

                                if (model == null ||
                                    model.StructuredSolution == null)
                                {
                                    invalidSolutions++;
                                    failuresLog.Add(
                                        $"[NullSolution] Тема: {topic.Id} ({diff})");

                                    continue;
                                }

                                var sol = model.StructuredSolution;

                                if (sol.Steps == null || sol.Steps.Count == 0)
                                {
                                    missingSteps++;
                                    failuresLog.Add(
                                        $"[MissingSteps] Тема: {topic.Id} ({diff})");

                                    continue;
                                }

                                // Проверка структурированного решения.
                                var validation = SolutionValidator.Validate(
                                    model.QuestionLatex,
                                    sol,
                                    model.AnswerLatex);

                                if (!validation.IsValid)
                                {
                                    invalidSolutions++;
                                    failuresLog.Add(
                                        $"[ValidationFailed] Тема: {topic.Id} ({diff}) -> " +
                                        string.Join("; ", validation.Issues));

                                    continue;
                                }

                                // Проверка совпадения ответа решения
                                // с независимо переданным ожидаемым ответом.
                                if (!MathAnswerComparer.AreEquivalent(
                                    sol.FinalAnswerLatex,
                                    model.AnswerLatex))
                                {
                                    wrongAnswers++;
                                    failuresLog.Add(
                                        $"[WrongAnswer] Тема: {topic.Id} ({diff}) | " +
                                        $"Решение: {sol.FinalAnswerLatex} != " +
                                        $"Ожидание: {model.AnswerLatex}");

                                    continue;
                                }

                                validSolutions++;
                            }
                            catch (Exception ex)
                            {
                                invalidSolutions++;
                                failuresLog.Add(
                                    $"[Exception] Тема: {topic.Id} ({diff}) -> {ex.Message}");
                            }
                        }
                    }
                }

                // Список фактически проверенных тем для диагностического отчёта.
                var sortedTestedTopicIds = testedTopicIds
                    .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                // Запись отчёта в App_Data.
                string dir = HostingEnvironment.MapPath("~/App_Data");

                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    string reportPath = Path.Combine(
                        dir,
                        "SolutionRegressionReport.txt");

                    var reportLines = new List<string>
                    {
                        "=== SOLUTION REGRESSION TEST REPORT ===",
                        $"Дата: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC",

                        $"Всего проверено задач: {totalTested}",
                        $"Валидных решений (PASS): {validSolutions}",
                        $"Невалидных / Ошибки: {invalidSolutions}",
                        $"Без шагов: {missingSteps}",
                        $"Неверных ответов: {wrongAnswers}",

                        $"Уникальных тем фактически проверено: {testedTopicIds.Count}",
                        $"Пропущено повторных записей тем: {duplicateTopicRowsSkipped}",
                        "ID тем с дубликатами: " +
                            (duplicateTopicIds.Count == 0
                                ? "нет"
                                : string.Join(", ", duplicateTopicIds.OrderBy(x => x))),
                        "Фактически проверенные ID тем: " +
                            (sortedTestedTopicIds.Length == 0
                                ? "нет"
                                : string.Join(", ", sortedTestedTopicIds)),

                        $"ID тем в диагностическом списке: {requiredTopicIds.Length}",
                        $"ID тем из диагностического списка, отсутствующих в каталоге: {missingTopicIds.Length}",
                        "Отсутствующие ID каталога: " +
                            (missingTopicIds.Length == 0
                                ? "нет"
                                : string.Join(", ", missingTopicIds)),

                        "РЕЗУЛЬТАТ: " +
                            (invalidSolutions == 0 &&
                             wrongAnswers == 0 &&
                             missingSteps == 0
                                ? "PASS"
                                : "FAIL"),

                        "",
                        "=== LOG / FAILURES ==="
                    };

                    if (failuresLog.Any())
                    {
                        reportLines.AddRange(failuresLog);
                    }
                    else
                    {
                        reportLines.Add(
                            "Нет ошибок. Все решения прошли регрессионный контроль.");
                    }

                    File.WriteAllLines(reportPath, reportLines);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine(
                        "[SolutionRegressionTest] Не найден каталог App_Data для записи отчёта.");
                }

                // Дублируем ключевую диагностику в Debug.
                System.Diagnostics.Debug.WriteLine(
                    $"[SolutionRegressionTest] Проверено задач: {totalTested}; " +
                    $"успешно: {validSolutions}; ошибок: {invalidSolutions}; " +
                    $"без шагов: {missingSteps}; неверных ответов: {wrongAnswers}.");

                System.Diagnostics.Debug.WriteLine(
                    "[SolutionRegressionTest] Фактически проверенные темы: " +
                    string.Join(", ", sortedTestedTopicIds));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "[SolutionRegressionTest] Критическая ошибка: " + ex);
            }
        }
    }
}