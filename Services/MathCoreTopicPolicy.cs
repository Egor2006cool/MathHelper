using System;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// Explicit allow-list for the first migrated curriculum family:
    /// one-variable linear and quadratic equations.
    /// </summary>
    public static class MathCoreTopicPolicy
    {
        public const string BasicLinearEquations = "math-05-equations";
        public const string LinearEquationsWithBrackets = "math-06-equations-brackets";
        public const string LinearEquations = "alg-07-linear-eq";
        public const string QuadraticEquations = "alg-08-quad-eq";

        public static bool IsStrictEquationTopic(string topicId)
        {
            return IsLinearTopic(topicId) || IsQuadraticTopic(topicId);
        }

        public static bool IsLinearTopic(string topicId)
        {
            return EqualsId(topicId, BasicLinearEquations) ||
                   EqualsId(topicId, LinearEquationsWithBrackets) ||
                   EqualsId(topicId, LinearEquations);
        }

        public static bool IsQuadraticTopic(string topicId)
        {
            return EqualsId(topicId, QuadraticEquations);
        }

        public static bool RequiresBrackets(string topicId)
        {
            return EqualsId(topicId, LinearEquationsWithBrackets);
        }

        public static bool MatchesTopic(string topicId, MathCoreResult result)
        {
            if (result == null || !result.IsPublishable) return false;
            if (IsLinearTopic(topicId)) return result.PolynomialDegree == 1;
            if (IsQuadraticTopic(topicId)) return result.PolynomialDegree == 2;
            return false;
        }

        /// <summary>
        /// Prevents a root-solving engine from silently answering a different
        /// quadratic task, such as a Vieta expression or a word problem.
        /// </summary>
        public static bool IsSupportedQuestionForm(string question)
        {
            string q = (question ?? "").ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(q)) return false;

            string[] excluded =
            {
                "найдите значение", "значение выражения", "выражени", "пусть ",
                "сумму корней", "произведение корней", "параметр", "текстов",
                "ответ:", "решение:", "корень равен", "корни равны"
            };
            foreach (string marker in excluded)
                if (q.Contains(marker)) return false;

            if (q.Contains("решите уравнение") || q.Contains("решить уравнение") ||
                q.Contains("найдите корни") || q.Contains("решение уравнения"))
                return true;

            // Imported tasks may contain only a mathematical equation, without prose.
            string mathOnly = System.Text.RegularExpressions.Regex.Replace(q, @"\\[A-Za-z]+", " ");
            return !System.Text.RegularExpressions.Regex.IsMatch(mathOnly, @"[А-Яа-яЁё]") &&
                   mathOnly.Contains("=");
        }

        public static bool MatchesQuestion(string topicId, string question, MathCoreResult result)
        {
            return IsSupportedQuestionForm(question) && MatchesTopic(topicId, result);
        }

        public static bool MatchesDifficulty(string question, string difficulty)
        {
            return MatchesDifficulty(null, question, difficulty);
        }

        public static bool MatchesDifficulty(string topicId, string question, string difficulty)
        {
            string level = (difficulty ?? "").Trim().ToLowerInvariant();
            if (level.Length == 0) return true;

            string q = question ?? "";
            bool hasBrackets = q.Contains("(") || q.Contains(")") ||
                               q.Contains(@"\left") || q.Contains(@"\right");
            bool hasFraction = q.Contains(@"\frac") || q.Contains(@"\dfrac") ||
                               System.Text.RegularExpressions.Regex.IsMatch(q, @"\d\s*/\s*\d");
            bool hasDecimal = System.Text.RegularExpressions.Regex.IsMatch(q, @"\d[.,]\d");

            int relation = q.IndexOf('=');
            string leftSide = relation > 0 ? q.Substring(0, relation) : "";
            string rightSide = relation >= 0 && relation < q.Length - 1 ? q.Substring(relation + 1) : "";
            leftSide = System.Text.RegularExpressions.Regex.Replace(leftSide, @"\\[A-Za-z]+", "");
            rightSide = System.Text.RegularExpressions.Regex.Replace(rightSide, @"\\[A-Za-z]+", "");
            bool variableOnBothSides = relation > 0 && relation < q.Length - 1 &&
                System.Text.RegularExpressions.Regex.IsMatch(leftSide, @"[A-Za-z]") &&
                System.Text.RegularExpressions.Regex.IsMatch(rightSide, @"[A-Za-z]");

            bool bracketsRequiredByTopic = RequiresBrackets(topicId);
            if (bracketsRequiredByTopic && !hasBrackets) return false;

            int complexityFeatures = (hasBrackets && !bracketsRequiredByTopic ? 1 : 0) +
                                     (hasFraction ? 1 : 0) +
                                     (hasDecimal ? 1 : 0) +
                                     (variableOnBothSides ? 1 : 0);

            if (level.Contains("баз") || level.Contains("easy"))
                return complexityFeatures == 0;
            if (level.Contains("сред") || level.Contains("medium"))
                return complexityFeatures >= 1;
            if (level.Contains("слож") || level.Contains("hard"))
                return complexityFeatures >= 2;

            return true;
        }

        public static bool MatchesTask(string topicId, string question, string difficulty, MathCoreResult result)
        {
            return MatchesQuestion(topicId, question, result) &&
                   MatchesDifficulty(topicId, question, difficulty);
        }

        private static bool EqualsId(string left, string right)
        {
            return string.Equals((left ?? "").Trim(), right, StringComparison.OrdinalIgnoreCase);
        }
    }
}