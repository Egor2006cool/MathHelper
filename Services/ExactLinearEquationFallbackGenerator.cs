using System;
using System.Collections.Generic;

namespace TutorAiSystem.Services
{
    /// <summary>Creates fresh linear-equation candidates if AI cannot fill a quota.</summary>
    public static class ExactLinearEquationFallbackGenerator
    {
        public static IList<string> Generate(string topicId, string difficulty, int count, int seed)
        {
            var output = new List<string>();
            if (!MathCoreTopicPolicy.IsLinearTopic(topicId) || count <= 0) return output;
            var random = new Random(unchecked(seed * 397 ^ Environment.TickCount));
            bool bracketsRequired = MathCoreTopicPolicy.RequiresBrackets(topicId);
            string level = (difficulty ?? "").ToLowerInvariant();
            bool hard = level.Contains("слож") || level.Contains("hard");
            bool medium = level.Contains("сред") || level.Contains("medium");
            int attempts = 0;
            while (output.Count < count && attempts++ < count * 40)
            {
                int x = random.Next(-9, 10);
                int a = random.Next(2, 10);
                int p = random.Next(1, 9);
                string equation;
                if (hard)
                {
                    int b = random.Next(2, 7);
                    int c = random.Next(2, 7);
                    int rightNumerator = a + 1;
                    if (a * c == rightNumerator * b) c = c == 6 ? 7 : c + 1;
                    long denominator = (long)b * c;
                    long constantNumerator = (long)a * c * (x + p) - (long)rightNumerator * b * x;
                    string constant = FormatRational(constantNumerator, denominator);
                    equation = @"\frac{" + a + "}{" + b + "}(x+" + p + ")=" +
                               @"\frac{" + rightNumerator + "}{" + c + "}x+" + constant;
                }
                else if (medium)
                {
                    int b = random.Next(1, 9);
                    if (b == a) b = b == 8 ? 1 : b + 1;
                    int constant = a * (x + p) - b * x;
                    equation = a + "(x+" + p + ")=" + b + "x" + (constant >= 0 ? "+" : "") + constant;
                }
                else if (bracketsRequired)
                {
                    equation = a + "(x+" + p + ")=" + (a * (x + p));
                }
                else
                {
                    int b = random.Next(-12, 13);
                    int value = a * x + b;
                    equation = a + "x" + (b >= 0 ? "+" : "") + b + "=" + value;
                }

                string question = "Решите уравнение $" + equation + "$.";
                if (!output.Contains(question) && MathCoreTopicPolicy.MatchesDifficulty(topicId, question, difficulty))
                    output.Add(question);
            }
            return output;
        }

        private static string FormatRational(long numerator, long denominator)
        {
            if (denominator < 0) { numerator = -numerator; denominator = -denominator; }
            long gcd = Gcd(Math.Abs(numerator), denominator);
            numerator /= gcd;
            denominator /= gcd;
            if (denominator == 1) return numerator.ToString();
            return @"\frac{" + numerator + "}{" + denominator + "}";
        }

        private static long Gcd(long a, long b)
        {
            while (b != 0) { long t = a % b; a = b; b = t; }
            return Math.Max(1, a);
        }
    }
}