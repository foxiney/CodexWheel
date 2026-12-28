using System;

// Stateful, pure wheel arithmetic. No timer, registry access or window calls.
internal sealed class WheelSteps
{
    private const int UnitsPerNotch = 120;
    private const int MaxStepsPerMessage = 4;
    private const uint InjectedFlags = 1 | 2; // LLMHF_INJECTED and LLMHF_LOWER_IL_INJECTED
    private readonly int threshold;
    private readonly bool reverse;
    private readonly uint gap;
    private int remainder;
    private uint last;

    internal WheelSteps(int notches = 1, bool reverse = false)
    {
        if (notches < 1 || notches > 3) throw new ArgumentOutOfRangeException("notches");
        threshold = UnitsPerNotch * notches;
        this.reverse = reverse;
        gap = notches == 1 ? 450u : 800u;
    }

    internal static int Delta(uint data)
    {
        return unchecked((short)(data >> 16));
    }

    internal static bool Eligible(bool ctrl, bool otherModifier, bool sameWindow, uint flags)
    {
        return ctrl && !otherModifier && sameWindow && (flags & InjectedFlags) == 0;
    }

    internal void Reset() { remainder = 0; }

    internal int Take(int delta, uint time)
    {
        // Unsigned subtraction also handles the 32-bit message clock wrapping.
        if (unchecked(time - last) > gap || Math.Sign(delta) != Math.Sign(remainder)) Reset();
        last = time;
        int limit = MaxStepsPerMessage * threshold;
        remainder += Math.Max(-limit, Math.Min(delta, limit));
        int count = remainder / threshold;
        remainder %= threshold;
        return reverse ? -count : count;
    }
}
