using System;
using System.Text.RegularExpressions;

namespace TutorAiSystem.Services
{
    /// <summary>Topic-aware policy for strict equation processing and difficulty.</summary>
    public static class MathCoreTopicPolicy
    {
        public const string BasicLinearEquations = "math-05-equations";
        public const string LinearEquationsWithBrackets = "math-06-equations-brackets";
        public const string LinearEquations = "alg-07-linear-eq";
        public const string QuadraticEquations = "alg-08-quad-eq";

        public static bool IsStrictEquationTopic(string topicId) { return IsLinearTopic(topicId) || IsQuadraticTopic(topicId); }
        public static bool IsLinearTopic(string topicId)
        {
            return EqualsId(topicId, BasicLinearEquations) || EqualsId(topicId, LinearEquationsWithBrackets) || EqualsId(topicId, LinearEquations);
        }
        public static bool IsQuadraticTopic(string topicId) { return EqualsId(topicId, QuadraticEquations); }
        public static bool RequiresBrackets(string topicId) { return EqualsId(topicId, LinearEquationsWithBrackets); }

        public static bool MatchesTopic(string topicId, MathCoreResult result)
        {
            if (result == null || !result.IsPublishable) return false;
            if (IsLinearTopic(topicId)) return result.PolynomialDegree == 1;
            if (IsQuadraticTopic(topicId)) return result.PolynomialDegree == 2;
            return false;
        }

        public static bool IsSupportedQuestionForm(string question)
        {
            string q = (question ?? "").ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(q)) return false;
            string[] excluded = { "найдите значение", "значение выражения", "выражени", "пусть ", "сумму корней", "произведение корней", "параметр", "текстов", "ответ:", "решение:", "корень равен", "корни равны" };
            foreach (string marker in excluded) if (q.Contains(marker)) return false;
            if (q.Contains("решите уравнение") || q.Contains("решить уравнение") ||
                q.Contains("найдите корни") || q.Contains("найти корни") ||
                q.Contains("найдите корень") || q.Contains("найти корень") ||
                q.Contains("решение уравнения")) return true;
            string mathOnly = Regex.Replace(q, @"\\[A-Za-z]+", " ");
            return !Regex.IsMatch(mathOnly, @"[А-Яа-яЁё]") && mathOnly.Contains("=");
        }

        public static bool MatchesQuestion(string topicId, string question, MathCoreResult result)
        {
            return IsSupportedQuestionForm(question) && MatchesTopic(topicId, result);
        }

        private static string NormalizeForComplexity(string question)
        {
            string q = (question ?? "").Replace(@"\(", "").Replace(@"\)", "")
                .Replace(@"\[", "").Replace(@"\]", "").Replace(@"\left", "").Replace(@"\right", "");
            q = Regex.Replace(q, @"\(\s*x\s*[+-]\s*0(?:[.,]0+)?\s*\)", "x", RegexOptions.IgnoreCase);
            q = Regex.Replace(q, @"\(\s*0(?:[.,]0+)?\s*\+\s*x\s*\)", "x", RegexOptions.IgnoreCase);
            q = Regex.Replace(q, @"\(\s*x\s*\)", "x", RegexOptions.IgnoreCase);
            return q;
        }

        public static int CalculateComplexityScore(string topicId, string question)
        {
            string q = NormalizeForComplexity(question);
            bool requiredBrackets = RequiresBrackets(topicId);
            bool hasBrackets = q.Contains("(") || q.Contains(")");
            bool hasFraction = q.Contains(@"\frac") || q.Contains(@"\dfrac") || Regex.IsMatch(q, @"\d\s*/\s*\d");
            bool hasDecimal = Regex.IsMatch(q, @"\d[.,]\d");
            int relation = q.IndexOf('=');
            string left = relation > 0 ? q.Substring(0, relation) : "";
            string right = relation >= 0 && relation < q.Length - 1 ? q.Substring(relation + 1) : "";
            left = Regex.Replace(left, @"\\[A-Za-z]+", "");
            right = Regex.Replace(right, @"\\[A-Za-z]+", "");
            bool variableBothSides = relation > 0 && relation < q.Length - 1 &&
                Regex.IsMatch(left, @"[A-Za-z]") && Regex.IsMatch(right, @"[A-Za-z]");
            int score = 0;
            if (hasBrackets && !requiredBrackets) score++;
            if (Regex.IsMatch(q, @"\([^()]*\([^()]*\)")) score++;
            if (hasFraction) score += 2;
            if (hasDecimal) score++;
            if (variableBothSides) score++;
            return score;
        }

        public static bool MatchesDifficulty(string question, string difficulty) { return MatchesDifficulty(null, question, difficulty); }
        public static bool MatchesDifficulty(string topicId, string question, string difficulty)
        {
            string level = (difficulty ?? "").Trim().ToLowerInvariant();
            if (level.Length == 0) return true;
            string normalizedQuestion = NormalizeForComplexity(question);
            if (RequiresBrackets(topicId) && !normalizedQuestion.Contains("(") && !normalizedQuestion.Contains(")")) return false;
            int score = CalculateComplexityScore(topicId, normalizedQuestion);
            if (level.Contains("баз") || level.Contains("easy")) return score == 0;
            if (level.Contains("сред") || level.Contains("medium")) return score >= 1 && score <= 2;
            if (level.Contains("слож") || level.Contains("hard")) return score >= 3;
            return true;
        }

        public static bool MatchesTask(string topicId, string question, string difficulty, MathCoreResult result)
        {
            return MatchesQuestion(topicId, question, result) && MatchesDifficulty(topicId, question, difficulty);
        }
        private static bool EqualsId(string left, string right)
        {
            return string.Equals((left ?? "").Trim(), right, StringComparison.OrdinalIgnoreCase);
        }
    }
}