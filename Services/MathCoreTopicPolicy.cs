using System;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// The first migrated curriculum family: one-variable linear and quadratic equations.
    /// Topic IDs are explicit so unrelated equation-like topics cannot silently enter this route.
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

        public static bool MatchesTopic(string topicId, MathCoreResult result)
        {
            if (result == null || !result.IsPublishable) return false;
            if (IsLinearTopic(topicId)) return result.PolynomialDegree == 1;
            if (IsQuadraticTopic(topicId)) return result.PolynomialDegree == 2;
            return false;
        }

        private static bool EqualsId(string left, string right)
        {
            return string.Equals((left ?? "").Trim(), right, StringComparison.OrdinalIgnoreCase);
        }
    }
}