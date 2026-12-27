using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace TutorAiSystem.Services
{
    public enum MathIntakeStatus
    {
        Accepted,
        EmptyInput,
        AmbiguousRelations,
        UnsupportedSystemShape,
        NoMathExpression
    }

    public sealed class MathIntakeResult
    {
        public MathIntakeStatus Status { get; set; }
        public string OriginalText { get; set; }
        public string Diagnostic { get; set; }
        public bool IsAccepted { get { return Status == MathIntakeStatus.Accepted; } }
    }

    /// <summary>
    /// Conservative intake gate. It does not solve mathematics: it prevents the legacy
    /// text extractor from silently choosing one relation when a prompt contains several.
    /// Unknown or ambiguous input is rejected instead of guessed.
    /// </summary>
    public static class MathTaskIntakeGuard
    {
        private static readonly Regex RelationRegex = new Regex(
            @"(?<![<>!])(?:<=|>=|=|<|>)(?![=])",
            RegexOptions.Compiled);

        public static MathIntakeResult Inspect(string text)
        {
            var result = new MathIntakeResult { OriginalText = text };

            if (string.IsNullOrWhiteSpace(text))
            {
                result.Status = MathIntakeStatus.EmptyInput;
                result.Diagnostic = "Пустое условие.";
                return result;
            }

            // A system is accepted only by the dedicated system parser already present
            // in CasEngineService. Do not let the generic extractor flatten it.
            bool hasCases = text.Contains(@"\begin{cases}") ||
                            text.Contains(@"\cases{") ||
                            text.Contains(@"\begin{aligned}");
            if (hasCases)
            {
                result.Status = MathIntakeStatus.UnsupportedSystemShape;
                result.Diagnostic = "Система должна быть обработана специализированным маршрутом.";
                return result;
            }

            var relations = RelationRegex.Matches(text);
            if (relations.Count > 1)
            {
                result.Status = MathIntakeStatus.AmbiguousRelations;
                result.Diagnostic = "В условии найдено несколько знаков сравнения. Автоматический выбор первого выражения запрещён.";
                return result;
            }

            bool hasMathSignal = text.Any(c =>
                char.IsDigit(c) || c == '+' || c == '-' || c == '*' ||
                c == '/' || c == '^' || c == '=' || c == '<' || c == '>' ||
                c == '\\' || c == '(' || c == ')');

            if (!hasMathSignal)
            {
                result.Status = MathIntakeStatus.NoMathExpression;
                result.Diagnostic = "Не обнаружено распознаваемого математического выражения.";
                return result;
            }

            result.Status = MathIntakeStatus.Accepted;
            result.Diagnostic = "Условие прошло предварительную проверку неоднозначности.";
            return result;
        }
    }
}