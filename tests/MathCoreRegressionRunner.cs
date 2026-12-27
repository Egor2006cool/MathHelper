using System;
using System.Collections.Generic;
using TutorAiSystem.Services;

internal static class MathCoreRegressionRunner
{
    private static int Main()
    {
        IList<string> failures = MathCorePipelineRegressionTest.Run();
        if (failures == null || failures.Count == 0)
        {
            Console.WriteLine("Math core regression tests: PASS");
            return 0;
        }

        Console.WriteLine("Math core regression tests: FAIL");
        foreach (string failure in failures)
            Console.WriteLine(" - " + failure);
        return 1;
    }
}
