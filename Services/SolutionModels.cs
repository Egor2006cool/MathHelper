using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace TutorAiSystem.Services
{
    public class SolutionStep
    {
        [JsonProperty("stepNumber")]
        public int StepNumber { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; } // Например: "Определение коэффициентов уравнения"

        [JsonProperty("formulaLatex")]
        public string FormulaLatex { get; set; } // Например: "D = b^2 - 4ac"

        [JsonProperty("computationLatex")]
        public string ComputationLatex { get; set; } // Например: "D = (-5)^2 - 4 * 2 * 2 = 9"

        [JsonProperty("explanation")]
        public string Explanation { get; set; } // Обоснование перехода

        [JsonProperty("isCritical")]
        public bool IsCritical { get; set; } = true;
    }

    public class StructuredSolution
    {
        [JsonProperty("templateId")]
        public string TemplateId { get; set; }

        [JsonProperty("methodName")]
        public string MethodName { get; set; }

        [JsonProperty("difficulty")]
        public string Difficulty { get; set; } = "Средний";

        [JsonProperty("steps")]
        public List<SolutionStep> Steps { get; set; } = new List<SolutionStep>();

        [JsonProperty("finalAnswerLatex")]
        public string FinalAnswerLatex { get; set; }

        [JsonProperty("finalAnswerPlain")]
        public string FinalAnswerPlain { get; set; }

        public void AddStep(string title, string formulaLatex, string computationLatex, string explanation = null, bool isCritical = true)
        {
            Steps.Add(new SolutionStep
            {
                StepNumber = Steps.Count + 1,
                Title = title,
                FormulaLatex = formulaLatex,
                ComputationLatex = computationLatex,
                Explanation = explanation,
                IsCritical = isCritical
            });
        }

        // Совместимость с текстовыми полями старых клиентов
        public string ToFormattedLatexString()
        {
            var sb = new StringBuilder();
            foreach (var step in Steps)
            {
                sb.Append($"{step.StepNumber}) {step.Title}:\\newline ");
                if (!string.IsNullOrWhiteSpace(step.FormulaLatex))
                    sb.Append($"${step.FormulaLatex}$\\newline ");
                if (!string.IsNullOrWhiteSpace(step.ComputationLatex))
                    sb.Append($"${step.ComputationLatex}$\\newline ");
                if (!string.IsNullOrWhiteSpace(step.Explanation))
                    sb.Append($"{step.Explanation}\\newline ");
                sb.Append("\\newline ");
            }

            sb.Append($"Ответ: ${FinalAnswerLatex}$");
            return sb.ToString().Trim();
        }

        public string ToJson() => JsonConvert.SerializeObject(this, Formatting.None);

        public static StructuredSolution FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonConvert.DeserializeObject<StructuredSolution>(json); }
            catch { return null; }
        }
    }
}