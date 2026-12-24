using System;
using System.Text.RegularExpressions;

namespace TutorAiSystem.Services
{
    public static class LlmSolutionParser
    {
        public static StructuredSolution Parse(string rawSolution, string answer, string templateId = "custom-llm")
        {
            var structured = new StructuredSolution
            {
                TemplateId = templateId,
                MethodName = "Пошаговое решение",
                FinalAnswerLatex = LatexSanitizer.SanitizeAnswer(answer),
                FinalAnswerPlain = LatexSanitizer.SanitizeAnswer(answer)
            };

            if (string.IsNullOrWhiteSpace(rawSolution))
            {
                structured.AddStep("Ответ", null, $"Ответ: {answer}");
                return structured;
            }

            var rawSteps = Regex.Split(rawSolution, @"(?=(?:^|\n|\r\n)(?:\d+[\.\)]|Шаг\s*\d+[:\.]?)\s*)", RegexOptions.Multiline);

            int stepCounter = 1;
            foreach (var part in rawSteps)
            {
                string text = part.Trim();
                if (text.Length < 4) continue;

                string cleanText = Regex.Replace(text, @"^(?:\d+[\.\)]|Шаг\s*\d+[:\.]?)\s*", "").Trim();
                string title = $"Шаг {stepCounter}";
                string math = cleanText;

                int colonIdx = cleanText.IndexOf(':');
                if (colonIdx > 0 && colonIdx < 50)
                {
                    title = cleanText.Substring(0, colonIdx).Trim();
                    math = cleanText.Substring(colonIdx + 1).Trim();
                }

                structured.AddStep(title, null, math);
                stepCounter++;
            }

            if (structured.Steps.Count == 0)
            {
                structured.AddStep("Ход решения", null, rawSolution.Trim());
            }

            return structured;
        }
    }
}