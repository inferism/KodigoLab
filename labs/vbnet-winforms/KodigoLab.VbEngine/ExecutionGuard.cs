using System;
using System.Threading;

namespace KodigoLab.VbEngine;

public sealed class ExecutionLimitException(int maxSteps)
    : Exception($"Execution stopped after {maxSteps:N0} loop iterations (possible infinite loop).");

public static class ExecutionGuard
{
    private sealed class Counter
    {
        public int Steps;
        public int MaxSteps = 50_000;
    }

    private static readonly AsyncLocal<Counter?> Current = new();

    public static void Reset(int maxSteps = 50_000)
    {
        Current.Value = new Counter { Steps = 0, MaxSteps = maxSteps };
    }

    public static void Tick()
    {
        var counter = Current.Value;
        if (counter is null) return;
        if (++counter.Steps > counter.MaxSteps)
        {
            throw new ExecutionLimitException(counter.MaxSteps);
        }
    }
}
