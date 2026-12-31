using System.Collections.Generic;
using TutorAiSystem.Controllers;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// Regression contract for the migrated linear/quadratic equation family.
    /// No external AI or legacy CAS is used by these tests.
    /// </summary>
    public static class MathCorePipelineRegressionTest
    {
        public static IList<string> Run()
        {
            var failures = new List<string>();

            AssertSolved("Решите уравнение $2x-6=0$.", 1, "linear integer coefficients", failures);
            AssertSolved("2(x-3)=0", 1, "linear brackets and implicit multiplication", failures);
            AssertSolved(@"\left(2x+4\right)=0", 1, "LaTeX left-right delimiters", failures);
            AssertSolved("3x+2=x+8", 1, "variable terms on both sides", failures);
            AssertSolved(@"\frac{1}{2}x-\frac{3}{4}=0", 1, "LaTeX rational coefficients", failures);
            AssertSolved("0,5x+1,5=0", 1, "decimal rational coefficients", failures);
            AssertSolved("Решите уравнение $2×x+4=0$.", 1, "Unicode multiplication sign", failures);
            AssertSolved("Решите уравнение $2(x+1)=3(x-1).", 1, "terminal punctuation after equation", failures);
            AssertSolved("Решите уравнение $5x=2(x+9).", 1, "terminal punctuation after bracket equation", failures);
            AssertSolved("Решите уравнение $3(x-4)=2x.", 1, "terminal punctuation after right-hand variable term", failures);
            AssertSolved("Решите уравнение $2(x+1)=3.5.", 1, "terminal punctuation after decimal", failures);
            AssertSolved("Решите уравнение $x÷2+1=0$.", 1, "Unicode division sign", failures);
            AssertSolved("y/3+2=0", 1, "non-x single variable", failures);

            AssertSolved("x^2-5x+6=0", 2, "quadratic with two rational roots", failures);
            AssertSolved("Решите уравнение $x²-5x+6=0$.", 2, "Unicode squared exponent", failures);
            AssertSolved("x^2+2x+3=x+1", 2, "quadratic with variables on both sides", failures);
            AssertSolved("2x^2-3x-2=0", 2, "non-monic quadratic", failures);
            AssertSolved(@"\frac{1}{2}x^2-\frac{5}{2}x+3=0", 2, "quadratic rational coefficients", failures);
            AssertSolved("(x+1)(x-1)=0", 2, "quadratic from product of brackets", failures);
            AssertSolved("x^2+2x+1=0", 2, "repeated quadratic root", failures);
            AssertSolved("x^2-2=0", 2, "exact irrational roots", failures);

            var noRoots = MathCorePipeline.ProcessExactEquation("x^2+1=0");
            Assert(noRoots.IsPublishable && noRoots.PolynomialDegree == 2 &&
                   noRoots.Answer == @"\varnothing",
                "A quadratic with negative discriminant must be explicitly solved over the reals.", failures);

            var identity = MathCorePipeline.ProcessExactEquation("x-x=0");
            Assert(identity.IsPublishable && identity.Answer.Contains(@"\mathbb{R}"),
                "An identity must return all real values of the variable.", failures);

            var constantContradiction = MathCorePipeline.ProcessExactEquation("x-x+1=0");
            Assert(constantContradiction.IsPublishable && constantContradiction.Answer == @"\varnothing",
                "A contradiction must return the empty set.", failures);

            AssertUnsupported("x^3-1=0", "degree above two", failures);
            AssertUnsupported("x^10=1", "multi-digit exponent above two", failures);
            AssertUnsupported("x^0=1", "zero power with a variable domain restriction", failures);
            AssertUnsupported("0^0=1", "zero to the zero power", failures);
            AssertUnsupported("1/x=2", "variable denominator", failures);
            AssertUnsupported("x+y=3", "multiple variables", failures);
            AssertUnsupported("x^2<4", "inequality", failures);
            AssertUnsupported("x!=2", "not-equal relation", failures);
            AssertUnsupported("x=2 и y=3", "multiple relations", failures);
            AssertUnsupported("2x=4=8", "multiple equalities", failures);
            AssertUnsupported("0=0", "constant-only relation without a variable", failures);

            var strictUnsupported = MathCorePipeline.ProcessExactEquation("x^3=1");
            Assert(strictUnsupported.Status == MathCoreStatus.UnsupportedTask &&
                   strictUnsupported.VerificationStatus == MathVerificationStatus.NotRun &&
                   !strictUnsupported.IsPublishable,
                "Strict equation processing must reject unsupported input without a legacy CAS fallback.", failures);

            var linearTopic = MathCorePipeline.ProcessExactEquation("2x-4=0");
            var quadraticTopic = MathCorePipeline.ProcessExactEquation("x^2-4=0");
            Assert(MathCoreTopicPolicy.MatchesTopic(MathCoreTopicPolicy.LinearEquations, linearTopic),
                "A degree-one equation must match the linear curriculum topic.", failures);
            Assert(!MathCoreTopicPolicy.MatchesTopic(MathCoreTopicPolicy.LinearEquations, quadraticTopic),
                "A quadratic equation must not pass the linear curriculum topic gate.", failures);
            Assert(MathCoreTopicPolicy.MatchesTopic(MathCoreTopicPolicy.QuadraticEquations, quadraticTopic),
                "A degree-two equation must match the quadratic curriculum topic.", failures);
            Assert(!MathCoreTopicPolicy.MatchesTopic(MathCoreTopicPolicy.QuadraticEquations, linearTopic),
                "A linear equation must not pass the quadratic curriculum topic gate.", failures);
            Assert(MathCoreTopicPolicy.MatchesQuestion(MathCoreTopicPolicy.LinearEquations,
                    "Решите уравнение $2x-4=0$.", linearTopic),
                "A Russian solve-equation prompt must pass the strict topic form gate.", failures);
            Assert(MathCoreTopicPolicy.MatchesQuestion(MathCoreTopicPolicy.QuadraticEquations,
                    "x^2-4=0", quadraticTopic),
                "A standalone imported equation must pass the strict topic form gate.", failures);
            Assert(!MathCoreTopicPolicy.MatchesQuestion(MathCoreTopicPolicy.QuadraticEquations,
                    "Пусть x_1 и x_2 — корни уравнения x^2-4=0. Найдите значение выражения.",
                    quadraticTopic),
                "A Vieta-expression question must not be answered as a root-solving task.", failures);
            Assert(!MathCoreTopicPolicy.MatchesQuestion(MathCoreTopicPolicy.QuadraticEquations,
                    "Решите уравнение $x^2-4=0$. Ответ: 2 и -2.",
                    quadraticTopic),
                "A generated task must not leak a model-supplied answer in its condition.", failures);
            Assert(MathCoreTopicPolicy.MatchesTopic(MathCoreTopicPolicy.BasicLinearEquations, linearTopic) &&
                   MathCoreTopicPolicy.MatchesTopic(MathCoreTopicPolicy.LinearEquationsWithBrackets, linearTopic),
                "The migrated exact solver must cover the foundational linear-equation catalog entries.", failures);
            Assert(MathCoreTopicPolicy.MatchesDifficulty("Решите уравнение $2x-6=0$.", "Базовый"),
                "Basic difficulty must accept a simple integer equation.", failures);
            Assert(MathCoreTopicPolicy.MatchesDifficulty(@"Решите уравнение $\frac{1}{2}x+3=0$.", "Средний"),
                "Medium difficulty must accept a rational-coefficient equation.", failures);
            Assert(MathCoreTopicPolicy.MatchesDifficulty("alg-07-linear-eq", "Решите уравнение $3(x+0)=15$.", "Базовый"),
                "Parentheses that only add zero must not inflate basic difficulty.", failures);
            Assert(!MathCoreTopicPolicy.MatchesDifficulty("math-06-equations-brackets", "Решите уравнение $3(x+0)=15$.", "Базовый"),
                "A zero-only bracket pair must not satisfy a bracket-required topic.", failures);

            var hardLinearTemplate = MathTemplateEngine.Generate(MathCoreTopicPolicy.LinearEquations, "Сложный");
            var hardLinearResult = MathCorePipeline.ProcessExactEquation(hardLinearTemplate.QuestionLatex);
            Assert(MathCoreTopicPolicy.MatchesTask(MathCoreTopicPolicy.LinearEquations,
                    hardLinearTemplate.QuestionLatex, "Сложный", hardLinearResult),
                "The local hard linear template must pass the exact-core difficulty gate.", failures);

            Assert(MathCoreTopicPolicy.MatchesDifficulty(@"Решите уравнение $\frac{1}{2}(x+3)=x-1$.", "Сложный"),
                "Hard difficulty must require and accept multiple structural features.", failures);
            Assert(!MathCoreTopicPolicy.MatchesDifficulty("Решите уравнение $2x-6=0$.", "Сложный"),
                "A simple equation must not pass the hard-difficulty gate.", failures);
            Assert(MathCoreTopicPolicy.MatchesDifficulty(@"Решите уравнение $\(2x-6=0\)$.", "Базовый"),
                "LaTeX delimiters must not be counted as mathematical complexity.", failures);
            Assert(MathCoreTopicPolicy.IsSupportedQuestionForm("Найдите корень уравнения $3x-9=0$."),
                "The supported question form must accept find-the-root phrasing.", failures);
            Assert(!MathCoreTopicPolicy.MatchesDifficulty(@"Решите уравнение $\frac{1}{2}(x+3)=x-1$.", "Средний"),
                "A high-complexity fractional equation must not be accepted as medium.", failures);
            var parsedLatexJson = RobustJsonParser.ParseArray<string>(@"[""\\frac{1}{2}x=1"", ""x\\times 2=4""]");
            Assert(parsedLatexJson.Count == 2 && parsedLatexJson[0].Contains(@"\frac") && parsedLatexJson[1].Contains(@"\times"),
                "JSON parsing must preserve LaTeX backslashes before direct deserialization.", failures);

            var bracketLinear = MathCorePipeline.ProcessExactEquation("2(x-3)=0");
            Assert(MathCoreTopicPolicy.MatchesTask(MathCoreTopicPolicy.LinearEquationsWithBrackets,
                    "Решите уравнение $2(x-3)=0$.", "Базовый", bracketLinear),
                "The bracket-focused linear topic must allow a basic equation with a simple bracket pair.", failures);
            Assert(!MathCoreTopicPolicy.MatchesTask(MathCoreTopicPolicy.LinearEquationsWithBrackets,
                    "Решите уравнение $2x-6=0$.", "Базовый", linearTopic),
                "The bracket-focused topic must reject equations without brackets.", failures);

            Assert(
                ExactLinearEquationFallbackGenerator.GetStructuralFingerprint("Решите уравнение $3(x+4)=15$.") ==
                ExactLinearEquationFallbackGenerator.GetStructuralFingerprint("Решите уравнение $8(x+9)=40$."),
                "Numeric substitutions must retain the same structural fingerprint.", failures);
            Assert(
                ExactLinearEquationFallbackGenerator.GetStructuralFingerprint("Решите уравнение $3(x+4)=15$.") !=
                ExactLinearEquationFallbackGenerator.GetStructuralFingerprint("Решите уравнение $3(x-4)=15$."),
                "Different operator arrangements must have different structural fingerprints.", failures);
            Assert(
                ExactLinearEquationFallbackGenerator.GetStructuralFingerprint("Решите уравнение $3(x+0)=15$.") ==
                ExactLinearEquationFallbackGenerator.GetStructuralFingerprint("Решите уравнение $3x=15$."),
                "Adding zero inside parentheses must not create a new structural fingerprint.", failures);

            foreach (string topicId in new[]
            {
                MathCoreTopicPolicy.LinearEquationsWithBrackets,
                MathCoreTopicPolicy.LinearEquations
            })
            {
                foreach (string level in new[] { "Базовый", "Средний", "Сложный" })
                {
                    var generated = ExactLinearEquationFallbackGenerator.Generate(topicId, level, 10, 12345);
                    var shapes = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                    foreach (string question in generated)
                    {
                        shapes.Add(ExactLinearEquationFallbackGenerator.GetStructuralFingerprint(question));
                        var solved = MathCorePipeline.ProcessExactEquation(question);
                        Assert(MathCoreTopicPolicy.MatchesTask(topicId, question, level, solved),
                            "Fallback generator must produce a mathematically solved task in the requested " + level + " quota for " + topicId + ".", failures);
                    }
                    Assert(generated.Count >= 8,
                        "Fallback generator must provide enough candidates for a 10-task quota at " + level + " for " + topicId + ".", failures);
                    Assert(shapes.Count >= 4,
                        "Fallback generator must create at least four distinct equation structures at " + level + " for " + topicId + ".", failures);
                }
            }

            // Regression: arithmetic/rounding/powers templates are not CAS equations.
            // Sending these topics through CAS used to reject valid local tasks and force AI calls.
            Assert(!AiController.IsCasApplicableTopic("math-05-nat-ops"),
                "Natural-number arithmetic must not be routed through the equation-only CAS verifier.", failures);
            Assert(!AiController.IsCasApplicableTopic("math-05-rounding"),
                "Rounding must not be routed through the equation-only CAS verifier.", failures);
            Assert(!AiController.IsCasApplicableTopic("math-05-powers"),
                "Powers must not be routed through the equation-only CAS verifier.", failures);
            Assert(AiController.IsCasApplicableTopic("alg-09-quadratic-ineq"),
                "Quadratic inequality topics must retain the supported CAS verification route.", failures);

            foreach (string topicId in new[] { "math-05-nat-ops", "math-05-rounding", "math-05-powers" })
            {
                Assert(MathTemplateEngine.SupportsTopic(topicId),
                    "A registered core arithmetic topic must have a deterministic local generator: " + topicId, failures);
                foreach (string level in new[] { "Базовый", "Средний", "Сложный" })
                {
                    try
                    {
                        var model = MathTemplateEngine.Generate(topicId, level);
                        Assert(model != null && !string.IsNullOrWhiteSpace(model.QuestionLatex) &&
                               !string.IsNullOrWhiteSpace(model.AnswerLatex) &&
                               model.StructuredSolution != null,
                            "Local template must return a complete task for " + topicId + " / " + level + ".", failures);
                        if (model != null)
                            Assert(string.Equals(model.Difficulty, level, System.StringComparison.OrdinalIgnoreCase),
                                "Local template must preserve the requested difficulty for " + topicId + " / " + level + ".", failures);
                        if (model != null && model.StructuredSolution != null)
                            Assert(SolutionValidator.Validate(model.QuestionLatex, model.StructuredSolution, model.AnswerLatex).IsValid,
                                "Local template structured solution must pass validation for " + topicId + " / " + level + ".", failures);
                    }
                    catch (System.Exception ex)
                    {
                        failures.Add("Local template generation threw for " + topicId + " / " + level + ": " + ex.GetType().Name);
                    }
                }
            }

            var ambiguous = MathCorePipeline.ProcessCandidate("Решите x = 2 и y = 3");
            Assert(!ambiguous.IsPublishable,
                "The transitional pipeline must not publish ambiguous input.", failures);

            return failures;
        }

        private static void AssertSolved(string question, int expectedDegree, string label, IList<string> failures)
        {
            var result = MathCorePipeline.ProcessExactEquation(question);
            Assert(result.IsPublishable, "Failed: " + label + ". Diagnostic: " + result.Diagnostic, failures);
            Assert(result.PolynomialDegree == expectedDegree,
                "Wrong polynomial degree for " + label + ".", failures);
            Assert(result.StructuredSolution != null && result.StructuredSolution.Steps != null &&
                   result.StructuredSolution.Steps.Count >= 2,
                "A structured derivation is required for " + label + ".", failures);
            Assert(SolutionValidator.Validate(question, result.StructuredSolution, result.Answer).IsValid,
                "Structured solution contract failed for " + label + ".", failures);
        }

        private static void AssertUnsupported(string question, string label, IList<string> failures)
        {
            var result = MathCorePipeline.ProcessExactEquation(question);
            Assert(!result.IsPublishable && result.Status == MathCoreStatus.UnsupportedTask,
                "Unsupported input must be rejected: " + label + ". Diagnostic: " + result.Diagnostic, failures);
        }

        private static void Assert(bool condition, string message, IList<string> failures)
        {
            if (!condition) failures.Add(message);
        }
    }
}