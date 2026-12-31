using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// Creates fresh, structurally varied linear-equation candidates when AI cannot fill a quota.
    /// All generated conditions are subsequently processed by the same exact solver and validators.
    /// </summary>
    public static class ExactLinearEquationFallbackGenerator
    {
        public static IList<string> Generate(string topicId, string difficulty, int count, int seed)
        {
            var output = new List<string>();
            var fingerprintCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (!MathCoreTopicPolicy.IsLinearTopic(topicId) || count <= 0) return output;

            // Deterministic seed makes regression failures reproducible.
            var random = new Random(seed);
            bool bracketsRequired = MathCoreTopicPolicy.RequiresBrackets(topicId);
            string level = (difficulty ?? "").ToLowerInvariant();
            bool hard = level.Contains("слож") || level.Contains("hard");
            bool medium = level.Contains("сред") || level.Contains("medium");
            int attempts = 0;

            while (output.Count < count && attempts++ < count * 100)
            {
                int family = (attempts - 1) % (hard ? 6 : medium ? 5 : 5);
                string equation = hard
                    ? BuildHardEquation(random, family)
                    : medium
                        ? BuildMediumEquation(random, family, bracketsRequired)
                        : BuildBasicEquation(random, family, bracketsRequired);

                string question = "Решите уравнение $" + equation + "$.";
                string fingerprint = GetStructuralFingerprint(question);
                if (string.IsNullOrEmpty(fingerprint)) continue;
                int sameShape = fingerprintCounts.TryGetValue(fingerprint, out int used) ? used : 0;
                if (sameShape >= 2) continue;
                if (MathCoreTopicPolicy.MatchesDifficulty(topicId, question, difficulty))
                {
                    output.Add(question);
                    fingerprintCounts[fingerprint] = sameShape + 1;
                }
            }

            return output;
        }

        /// <summary>Normalizes numeric values while preserving the equation's structural form.</summary>
        public static string GetStructuralFingerprint(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string value = text.ToLowerInvariant();
            int firstMath = value.IndexOf('$');
            int lastMath = value.LastIndexOf('$');
            if (firstMath >= 0 && lastMath > firstMath)
                value = value.Substring(firstMath + 1, lastMath - firstMath - 1);

            value = value.Replace(@"\left", "").Replace(@"\right", "");
            value = Regex.Replace(value, @"\(\s*x\s*[+-]\s*0(?:[.,]0+)?\s*\)", "x", RegexOptions.IgnoreCase);
            value = Regex.Replace(value, @"\(\s*0(?:[.,]0+)?\s*\+\s*x\s*\)", "x", RegexOptions.IgnoreCase);
            value = Regex.Replace(value, @"\(\s*x\s*\)", "x", RegexOptions.IgnoreCase);
            value = Regex.Replace(value, @"\\d?frac\s*\{[^{}]*\}\s*\{[^{}]*\}", "FRAC");
            value = Regex.Replace(value, @"\d+(?:[.,]\d+)?", "N");
            value = Regex.Replace(value, @"\s+", "");
            return value.Trim();
        }

        private static string BuildBasicEquation(Random random, int family, bool bracketsRequired)
        {
            int a = random.Next(2, 10);
            int p = random.Next(1, 10);
            int x = random.Next(-9, 10);
            int target = a * (x + p);
            if (!bracketsRequired)
            {
                int b = random.Next(-12, 13);
                int rhs = a * x + b;
                int negativeConstant = a * x - p;
                switch (family)
                {
                    case 0: return a + "x" + Signed(b) + "=" + rhs;
                    case 1: return rhs + "=" + a + "x" + Signed(b);
                    case 2: return a + "x-" + p + "=" + negativeConstant;
                    case 3: return negativeConstant + "=" + a + "x-" + p;
                    default: return a + "x=" + (a * x);
                }
            }

            int extra = random.Next(1, 8);
            switch (family)
            {
                case 0: return a + "(x+" + p + ")=" + target;
                case 1: return a + "(x-" + p + ")=" + (a * (x - p));
                case 2: return a + "(" + p + "-x)=" + (a * (p - x));
                case 3: return a + "(x+" + p + ")+" + extra + "=" + (target + extra);
                default: return a + "(x-" + p + ")-" + extra + "=" + (a * (x - p) - extra);
            }
        }

        private static string BuildMediumEquation(Random random, int family, bool bracketsRequired)
        {
            int a = random.Next(3, 10);
            int b = random.Next(1, 9);
            if (a == b) b = b == 8 ? 1 : b + 1;
            int p = random.Next(1, 9);
            int q = random.Next(1, 9);
            int x = random.Next(-8, 9);
            int constant = a * (x + p) - b * x;

            switch (family)
            {
                case 0: return a + "(x+" + p + ")=" + b + "x" + Signed(constant);
                case 1: return a + "(x-" + p + ")=" + b + "x" + Signed(a * (x - p) - b * x);
                case 2: return a + "(x+" + p + ")=" + b + "(x+" + q + ")";
                case 3: return a + "(x+" + p + ")-" + q + "=" + b + "x" + Signed(constant - q);
                default:
                    if (bracketsRequired)
                        return a + "(" + p + "-x)=" + b + "x" + Signed(a * (p - x) - b * x);
                    return a + "x+" + p + "=" + b + "x" + Signed((a - b) * x + p);
            }
        }

        private static string BuildHardEquation(Random random, int family)
        {
            int a = random.Next(2, 8);
            int b = random.Next(2, 8);
            int c = random.Next(2, 8);
            int d = random.Next(2, 8);
            int p = random.Next(1, 8);
            int q = random.Next(1, 8);
            int x = random.Next(-7, 8);
            // Keep the x-coefficients different so the equation has one solution.
            if (a * d == c * b) c = c == 7 ? 2 : c + 1;

            string leftCoefficient = Fraction(a, b);
            string rightCoefficient = Fraction(c, d);
            string constant = Fraction(a * d * (x + p) - c * b * x, b * d);

            switch (family)
            {
                case 0:
                    return leftCoefficient + "(x+" + p + ")=" + rightCoefficient + "x" + SignedFraction(constant);
                case 1:
                    return leftCoefficient + "(x-" + p + ")+" + Fraction(random.Next(1, 5), random.Next(2, 7)) +
                           "=" + rightCoefficient + "x" + SignedFraction(Fraction(a * d * (x - p) - c * b * x, b * d));
                case 2:
                    return leftCoefficient + "(x+" + p + ")=" + rightCoefficient + "(x+" + q + ")" +
                           SignedFraction(Fraction(a * d * (x + p) - c * b * (x + q), b * d));
                case 3:
                    return leftCoefficient + "(x+" + p + ")-" + Fraction(1, random.Next(2, 7)) +
                           "=" + rightCoefficient + "x" + SignedFraction(constant);
                case 4:
                    return leftCoefficient + "x+" + Fraction(random.Next(1, 8), random.Next(2, 7)) +
                           "=" + rightCoefficient + "(x-" + q + ")";
                default:
                    return leftCoefficient + "(x-" + p + ")=" + rightCoefficient + "(x+" + q + ")-" +
                           Fraction(random.Next(1, 8), random.Next(2, 7));
            }
        }

        private static string Fraction(int numerator, int denominator)
        {
            if (denominator == 0) denominator = 2;
            int gcd = Gcd(Math.Abs(numerator), Math.Abs(denominator));
            numerator /= gcd;
            denominator /= gcd;
            if (denominator < 0) { numerator = -numerator; denominator = -denominator; }
            return denominator == 1 ? numerator.ToString() : @"\frac{" + numerator + "}{" + denominator + "}";
        }

        private static string Signed(int value) { return value < 0 ? value.ToString() : "+" + value; }
        private static string SignedFraction(string value)
        {
            if (string.IsNullOrEmpty(value)) return "+0";
            return value.StartsWith("-") ? value : "+" + value;
        }

        private static int Gcd(int a, int b)
        {
            while (b != 0) { int t = a % b; a = b; b = t; }
            return Math.Max(1, a);
        }
    }
}