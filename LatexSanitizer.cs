using System;
using System.Text.RegularExpressions;

namespace TutorAiSystem.Services
{
    public static class LatexSanitizer
    {
        public static string Sanitize(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText)) return "";

            string text = rawText.Trim();

            // 1. Снимаем внешние кавычки и нумерацию генератора ("1. Задача...", "Задача...")
            text = Regex.Replace(text, @"^[""«'\s]+|[""»'\s]+$", "");
            text = Regex.Replace(text, @"^(?:№?\d+[\.)\]]\s*)+", "");
            text = text.Trim();

            // 2.1. Нормализация переносов строк в решениях.
            // Генераторы часто возвращают LaTeX-команду \newline,
            // но пользователю нужен настоящий перенос строки.
            text = Regex.Replace(text, @"\\newline\b", Environment.NewLine);
            text = Regex.Replace(text, @"\\linebreak\b", Environment.NewLine);

            // Повторные переносы не превращаем в огромные пустые области:
            // максимум два перевода строки подряд.
            text = Regex.Replace(
                text,
                @"(\r\n|\r|\n){3,}",
                Environment.NewLine + Environment.NewLine
            );

            // 2.2. Устранение поврежденных LaTeX-команд.
            // Защищаем интерфейс от мусора вида:
            // \frac-b\pmsqrtD2a
            // frac-bpmsqrtD2a
            // sqrtD
            // pm
            text = Regex.Replace(text, @"(?<!\\)frac", @"\frac");
            text = Regex.Replace(text, @"(?<!\\)sqrt", @"\sqrt");
            text = Regex.Replace(text, @"(?<!\\)pm", @"\pm");

            // Исправляем распространенные артефакты поврежденного \frac.
            text = Regex.Replace(
                text,
                @"\\frac\s*-\s*b\s*\\pm\s*\\sqrt\s*D\s*2a",
                @"\frac{-b \pm \sqrt{D}}{2a}"
            );

            // 2. Исправление поврежденных математических команд LLM
            text = Regex.Replace(text, @"\\mathrm\{tg\}|\\text\{tg\}|\\tg\b", @"\tan");
            text = Regex.Replace(text, @"\\mathrm\{ctg\}|\\text\{ctg\}|\\ctg\b", @"\cot");
            text = Regex.Replace(text, @"\\mathrm\{arctg\}|\\arctg\b", @"\arctan");
            text = Regex.Replace(text, @"\\mathrm\{arcctg\}|\\arcctg\b", @"\operatorname{arcctg}");

            // Устранение артефактов модели (например, 'ft(...)', опечаток в степенях)
            text = Regex.Replace(text, @"\bft\(", "(");

            // 3. Стандартизация умножения под школьную программу (точка вместо крестика и ликвидация артефактов imes)
            text = Regex.Replace(text, @"\\times\b", @"\cdot");
            text = Regex.Replace(text, @"(?<=\d|\))\s*imes\b", @" \cdot ");
            text = text.Replace(" · ", @" \cdot ").Replace(" * ", @" \cdot ");
            text = text.Replace(" : ", @" : ");

            // 4. Замена русских запятых в десятичных дробях внутри формул ($0,5x + 1,2$ -> $0.5x + 1.2$)
            text = Regex.Replace(text, @"\$[^$]+\$", match =>
            {
                return Regex.Replace(match.Value, @"(?<=\d),(?=\d)", ".");
            });

            return text.Trim();
        }

        public static string SanitizeSolution(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText))
                return "";

            string text = Sanitize(rawText);

            // LaTeX-переносы строк -> настоящие переносы строк.
            text = Regex.Replace(text, @"\\newline\b", Environment.NewLine);
            text = Regex.Replace(text, @"\\linebreak\b", Environment.NewLine);

            // Иногда модель возвращает две обратные косые черты перед newline.
            text = Regex.Replace(text, @"\\\\newline\b", Environment.NewLine);
            text = Regex.Replace(text, @"\\\\linebreak\b", Environment.NewLine);

            // Если генератор уже вернул обычные переносы — сохраняем их.
            text = text.Replace("\r\n", "\n").Replace("\r", "\n");

            // Максимум одна пустая строка между шагами.
            text = Regex.Replace(text, @"\n{3,}", "\n\n");

            return text.Trim();
        }

        public static string SanitizeAnswer(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText))
                return "";

            string text = Sanitize(rawText).Trim();

            // Ответ не должен отображаться как сырой LaTeX.
            text = text.Replace("$", "");

            // Дроби: \frac{a}{b} -> a/b
            for (int i = 0; i < 10 && text.Contains(@"\frac"); i++)
            {
                Match match = Regex.Match(
                    text,
                    @"\\frac\s*\{([^{}]+)\}\s*\{([^{}]+)\}"
                );

                if (!match.Success)
                    break;

                string numerator = match.Groups[1].Value;
                string denominator = match.Groups[2].Value;

                text = text.Replace(
                    match.Value,
                    $"({numerator})/({denominator})"
                );
            }

            // Корни: \sqrt{19} -> √19
            for (int i = 0; i < 10 && text.Contains(@"\sqrt"); i++)
            {
                Match match = Regex.Match(
                    text,
                    @"\\sqrt\s*\{([^{}]+)\}"
                );

                if (!match.Success)
                    break;

                text = text.Replace(
                    match.Value,
                    $"√{match.Groups[1].Value}"
                );
            }

            // Основные математические команды.
            text = text
                .Replace(@"\pm", "±")
                .Replace(@"\mp", "∓")
                .Replace(@"\cdot", "·")
                .Replace(@"\times", "·")
                .Replace(@"\leq", "≤")
                .Replace(@"\le", "≤")
                .Replace(@"\geq", "≥")
                .Replace(@"\ge", "≥")
                .Replace(@"\neq", "≠")
                .Replace(@"\infty", "∞")
                .Replace(@"\cup", "∪");

            // Убираем LaTeX-скобки отображения.
            text = text
                .Replace(@"\left", "")
                .Replace(@"\right", "");

            // Оставшиеся фигурные скобки в простом ответе уже не нужны.
            text = text
                .Replace("{", "")
                .Replace("}", "");

            // Приводим обычный дефис между математическими частями к знаку минуса.
            text = Regex.Replace(
                text,
                @"(?<=[0-9A-Za-zА-Яа-я)])\s*-\s*(?=[0-9A-Za-zА-Яа-я√])",
                " − "
            );

            // Плюс после числа делаем визуально аккуратным.
            text = Regex.Replace(
                text,
                @"(?<=[0-9A-Za-zА-Яа-я√)])\s*\+\s*(?=[0-9A-Za-zА-Яа-я√])",
                " + "
            );

            // Схлопываем лишние пробелы.
            text = Regex.Replace(text, @"[ \t]{2,}", " ").Trim();

            return text;
        }

        public static bool IsValid(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length < 15) return false;

            // 1. Проверка баланса математических знаков $
            int dollarCount = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '$' && (i == 0 || text[i - 1] != '\\'))
                    dollarCount++;
            }
            if (dollarCount % 2 != 0) return false;

            // 2. Проверка парности окружений \begin{...} и \end{...}
            int beginCount = Regex.Matches(text, @"\\begin\{[a-zA-Z*]+\}").Count;
            int endCount = Regex.Matches(text, @"\\end\{[a-zA-Z*]+\}").Count;
            if (beginCount != endCount) return false;

            // 3. Проверка парности масштабируемых скобок \left и \right
            int leftCount = Regex.Matches(text, @"\\left[\(\[\{\.\|]").Count;
            int rightCount = Regex.Matches(text, @"\\right[\)\]\}\.\|]").Count;
            if (leftCount != rightCount) return false;

            // 4. Проверка на фатальные обрывы фигурных скобок внутри формул
            int braceBalance = 0;
            bool insideMath = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '$' && (i == 0 || text[i - 1] != '\\'))
                {
                    insideMath = !insideMath;
                    continue;
                }

                if (insideMath)
                {
                    if (c == '{' && (i == 0 || text[i - 1] != '\\')) braceBalance++;
                    if (c == '}' && (i == 0 || text[i - 1] != '\\')) braceBalance--;
                    if (braceBalance < 0) return false;
                }
            }

            return braceBalance == 0;
        }
    }
}