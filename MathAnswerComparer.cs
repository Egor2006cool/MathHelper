using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace TutorAiSystem.Services
{
    public static class MathAnswerComparer
    {
        public static bool AreEquivalent(string ans1, string ans2)
        {
            if (string.IsNullOrWhiteSpace(ans1) && string.IsNullOrWhiteSpace(ans2)) return true;
            if (string.IsNullOrWhiteSpace(ans1) || string.IsNullOrWhiteSpace(ans2)) return false;

            string clean1 = CleanAnswer(ans1);
            string clean2 = CleanAnswer(ans2);

            // 1. Прямое совпадение после базовой очистки
            if (string.Equals(clean1, clean2, StringComparison.OrdinalIgnoreCase))
                return true;

            // 2. Проверка числовой эквивалентности (2/3 == 0.6667, 1/2 == 0.5, \sqrt{4} == 2)
            if (TryEvaluateNumeric(clean1, out double val1) && TryEvaluateNumeric(clean2, out double val2))
            {
                if (Math.Abs(val1 - val2) < 1e-4)
                    return true;
            }

            // 3. Проверка числовых промежутков и интервалов (например, "[2; 5)" и "[2, 5)")
            if (AreIntervalsEquivalent(clean1, clean2))
                return true;

            // 4. Проверка списков корней (например, "2; -3" и "-3, 2")
            if (AreRootSetsEquivalent(clean1, clean2))
                return true;

            return false;
        }

        public static string CleanAnswer(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";

            string s = raw.Trim();

            // 1. Снимаем LaTeX обертки скобок и разметку шрифтов
            s = Regex.Replace(s, @"\\[()[\]]", "");
            s = s.Replace("$", "");
            s = Regex.Replace(s, @"\\(left|right|text|mathrm|mathbf)\b", "");

            // 2. Преобразуем \sqrt и \frac ДО того, как будут стерты фигурные скобки {}
            s = Regex.Replace(s, @"\\sqrt\{([^{}]+)\}", "sqrt($1)");
            s = Regex.Replace(s, @"\\frac\{([^{}]+)\}\{([^{}]+)\}", "($1)/($2)");
            s = Regex.Replace(s, @"\\frac\s*(\d+|\w)\s*(\d+|\w)", "($1)/($2)");
            s = Regex.Replace(s, @"\\frac", "");

            // 3. Теперь удаляем оставшиеся одиночные фигурные скобки
            s = Regex.Replace(s, @"[{}]", " ");

            // 4. Убираем префиксы вида "Ответ:", а также имена переменных у всех корней ("x_1 = 2; x_2 = 3" -> "2; 3")
            s = Regex.Replace(s, @"^(?:ответ|answer)\s*[:\-–—]?\s*", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\b[a-zA-Zа-яА-Я](?:_[0-9a-zA-Z]+)?\s*(=|\\in|принадлежит)\s*", "", RegexOptions.IgnoreCase);

            // 5. Заменяем русскую десятичную запятую на точку между цифрами
            s = Regex.Replace(s, @"(\d+),(\d+)", "$1.$2");

            // 6. Стандартизируем знаки
            s = s.Replace("−", "-").Replace("–", "-");
            s = s.Replace("·", "*").Replace("\\cdot", "*").Replace("\\times", "*");
            s = s.Replace(":", "/").Replace("\\div", "/");
            s = s.Replace("\\pi", "3.14159265");

            // 7. Нормализуем умножение между числом и переменной (48 * x^7 -> 48x^7)
            s = Regex.Replace(s, @"(\d+)\s*\*\s*([a-zA-Z])", "$1$2");

            // 8. Убираем пробелы внутри степеней x ^ 7 -> x^7
            s = Regex.Replace(s, @"\^\s*", "^");

            // 9. Убираем дублирующиеся пробелы
            s = Regex.Replace(s, @"\s+", " ").Trim();

            return s;
        }

        private static bool AreRootSetsEquivalent(string s1, string s2)
        {
            var splitChars = new[] { ';', ',', ' ' };
            var rawParts1 = s1.Split(splitChars, StringSplitOptions.RemoveEmptyEntries)
                              .Select(p => p.Trim())
                              .Where(p => !string.IsNullOrWhiteSpace(p))
                              .ToList();

            var rawParts2 = s2.Split(splitChars, StringSplitOptions.RemoveEmptyEntries)
                              .Select(p => p.Trim())
                              .Where(p => !string.IsNullOrWhiteSpace(p))
                              .ToList();

            // Автоматически раскрываем корни вида ±A в два корня: A и -A
            var parts1 = ExpandPlusMinusRoots(rawParts1);
            var parts2 = ExpandPlusMinusRoots(rawParts2);

            if (parts1.Count <= 1 && parts2.Count <= 1) return false;
            if (parts1.Count != parts2.Count) return false;

            // Пробуем сопоставить каждый корень из первого набора с корнем из второго
            var matched = new bool[parts2.Count];
            foreach (var p1 in parts1)
            {
                bool found = false;
                for (int j = 0; j < parts2.Count; j++)
                {
                    if (!matched[j] && AreEquivalent(p1, parts2[j]))
                    {
                        matched[j] = true;
                        found = true;
                        break;
                    }
                }
                if (!found) return false;
            }

            return matched.All(m => m);
        }

        private static bool TryEvaluateNumeric(string expr, out double result)
        {
            result = 0;
            if (string.IsNullOrWhiteSpace(expr)) return false;

            string s = expr.Replace(" ", "");

            // Обычное вещественное число
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
                return true;

            // Стандартный вид числа: A * 10^B или A*10^(B)
            var sciMatch = Regex.Match(s, @"^([+-]?\d+(?:\.\d+)?)\*?10\^?\(?([+-]?\d+)\)?$");
            if (sciMatch.Success &&
                double.TryParse(sciMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double mVal) &&
                int.TryParse(sciMatch.Groups[2].Value, out int expVal))
            {
                result = mVal * Math.Pow(10, expVal);
                return true;
            }

            // Корень вида sqrt(A)
            var sqrtMatch = Regex.Match(s, @"^(?:\\?sqrt)\(?([+-]?\d+(?:\.\d+)?)\)?$");
            if (sqrtMatch.Success)
            {
                if (double.TryParse(sqrtMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double rad))
                {
                    if (rad >= 0)
                    {
                        result = Math.Sqrt(rad);
                        return true;
                    }
                }
            }

            // Произведение числа и корня: A*sqrt(B) или Asqrt(B) (например, 2*sqrt(3) или 2sqrt(3))
            var multSqrtMatch = Regex.Match(s, @"^([+-]?\d+(?:\.\d+)?)\*?(?:\\?sqrt)\(?([+-]?\d+(?:\.\d+)?)\)?$");
            if (multSqrtMatch.Success)
            {
                if (double.TryParse(multSqrtMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double coeff) &&
                    double.TryParse(multSqrtMatch.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double rad))
                {
                    if (rad >= 0)
                    {
                        result = coeff * Math.Sqrt(rad);
                        return true;
                    }
                }
            }

            // Обратный порядок множителей: sqrt(B)*A (например, AngouriMath выдает \sqrt{5} * 5)
            var sqrtMultMatch = Regex.Match(s, @"^(?:\\?sqrt)\(?([+-]?\d+(?:\.\d+)?)\)?\*([+-]?\d+(?:\.\d+)?)$");
            if (sqrtMultMatch.Success)
            {
                if (double.TryParse(sqrtMultMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double rad) &&
                    double.TryParse(sqrtMultMatch.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double coeff))
                {
                    if (rad >= 0)
                    {
                        result = coeff * Math.Sqrt(rad);
                        return true;
                    }
                }
            }

            // Выражение в скобках с коэффициентом: C*(...) или C(...)
            var parenMatch = Regex.Match(s, @"^([+-]?\d+(?:\.\d+)?)\*?\(([^()]+)\)$");
            if (parenMatch.Success &&
                double.TryParse(parenMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double factor) &&
                TryEvaluateNumeric(parenMatch.Groups[2].Value, out double innerVal))
            {
                result = factor * innerVal;
                return true;
            }

            // Суммы и разности выражений с радикалами: Term1 + Term2 или Term1 - Term2 (например, \sqrt{2} + 1 или 1 + \sqrt{2})
            for (int i = 1; i < s.Length - 1; i++)
            {
                if ((s[i] == '+' || s[i] == '-') && s[i - 1] != '(' && s[i - 1] != '*' && s[i - 1] != '/' && s[i - 1] != '^')
                {
                    string leftPart = s.Substring(0, i);
                    string rightPart = s.Substring(i + 1);
                    if (TryEvaluateNumeric(leftPart, out double vLeft) && TryEvaluateNumeric(rightPart, out double vRight))
                    {
                        result = (s[i] == '+') ? vLeft + vRight : vLeft - vRight;
                        return true;
                    }
                }
            }

            // Дробь вида A/B, где числитель и знаменатель могут быть числами или корнями (sqrt(2)/2, 1/sqrt(2), 3/4)
            var slashIdx = s.IndexOf('/');
            if (slashIdx > 0 && slashIdx < s.Length - 1 && s.IndexOf('/', slashIdx + 1) == -1)
            {
                string numStr = s.Substring(0, slashIdx).Trim('(', ')');
                string denStr = s.Substring(slashIdx + 1).Trim('(', ')');

                if (TryEvaluateNumeric(numStr, out double numVal) && TryEvaluateNumeric(denStr, out double denVal))
                {
                    if (Math.Abs(denVal) > 1e-9)
                    {
                        result = numVal / denVal;
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool AreIntervalsEquivalent(string s1, string s2)
        {
            var pattern = @"^([\[\(])\s*([^;,]+)\s*[;,]\s*([^\]\)]+)\s*([\]\)])$";
            var m1 = Regex.Match(s1.Trim(), pattern);
            var m2 = Regex.Match(s2.Trim(), pattern);

            if (!m1.Success || !m2.Success) return false;

            // Проверяем строгость левой и правой границ: [ против [ или ( против (
            if (m1.Groups[1].Value != m2.Groups[1].Value) return false;
            if (m1.Groups[4].Value != m2.Groups[4].Value) return false;

            string left1 = m1.Groups[2].Value.Trim().Replace("infinity", "infty").Replace("бесконечность", "infty");
            string left2 = m2.Groups[2].Value.Trim().Replace("infinity", "infty").Replace("бесконечность", "infty");

            string right1 = m1.Groups[3].Value.Trim().Replace("infinity", "infty").Replace("бесконечность", "infty");
            string right2 = m2.Groups[3].Value.Trim().Replace("infinity", "infty").Replace("бесконечность", "infty");

            bool leftOk = string.Equals(left1, left2, StringComparison.OrdinalIgnoreCase) || AreEquivalent(left1, left2);
            bool rightOk = string.Equals(right1, right2, StringComparison.OrdinalIgnoreCase) || AreEquivalent(right1, right2);

            return leftOk && rightOk;
        }

        private static List<string> ExpandPlusMinusRoots(List<string> parts)
        {
            var result = new List<string>();
            foreach (var p in parts)
            {
                if (p.Contains("±") || p.StartsWith("+-") || p.StartsWith("-+"))
                {
                    string cleanVal = p.Replace("±", "").Replace("+-", "").Replace("-+", "").Trim();
                    if (!string.IsNullOrWhiteSpace(cleanVal))
                    {
                        result.Add(cleanVal);
                        result.Add("-" + cleanVal);
                    }
                }
                else
                {
                    result.Add(p);
                }
            }
            return result;
        }
    }
}