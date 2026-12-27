using System;
using System.Collections.Generic;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// Small opt-in regression suite for the conservative intake gate.
    /// Deliberately not invoked from Global.asax or application startup.
    /// </summary>
    public static class MathTaskIntakeGuardRegressionTest
    {
        public static IList<string> Run()
        {
            var failures = new List<string>();
            Assert(MathTaskIntakeGuard.Inspect(null).Status == MathIntakeStatus.EmptyInput,
                "Empty input must be rejected.", failures);
            Assert(MathTaskIntakeGuard.Inspect("Решите уравнение x^2 - 5*x + 6 = 0").IsAccepted,
                "A single equation must pass intake.", failures);
            Assert(MathTaskIntakeGuard.Inspect("Решите x = 2 и y = 3").Status == MathIntakeStatus.AmbiguousRelations,
                "Multiple relations must not be silently reduced to the first one.", failures);
            Assert(MathTaskIntakeGuard.Inspect(@"\begin{cases}x+y=5\\x-y=1\end{cases}").Status == MathIntakeStatus.UnsupportedSystemShape,
                "Systems must be routed through their dedicated parser.", failures);
            Assert(MathTaskIntakeGuard.Inspect("Найдите значение выражения 2*(3+4)").IsAccepted,
                "A relation-free arithmetic expression must pass intake.", failures);
            return failures;
        }

        private static void Assert(bool condition, string message, IList<string> failures)
        {
            if (!condition)
                failures.Add(message);
        }
    }
}