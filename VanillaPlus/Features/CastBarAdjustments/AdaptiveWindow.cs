using System;

namespace VanillaPlus.Features.CastBarAdjustments;

internal sealed class AdaptiveWindow {
    private readonly int[] samples = new int[7];
    private int count;
    private int slot;
    private int pending;
    private float previous;
    private float duration;
    private bool armed;

    public int Estimate { get; private set; } = 500;
    public bool Ready { get; private set; }

    public int Window(bool automatic, int manual) => automatic ? Estimate : manual;

    public void ResetCast() {
        previous = duration = pending = 0;
        armed = Ready = false;
    }

    public void Observe(float milliseconds, float percent, bool casting, bool interrupted) {
        if (milliseconds <= 0 || percent < 0 || percent > 100 || interrupted) {
            ResetCast();
            return;
        }

        if (duration != milliseconds || percent < previous) ResetCast();
        duration = milliseconds;
        previous = percent;
        if (casting) {
            armed = true;
            Ready = false;
            pending = 0;
            return;
        }

        if (armed) {
            armed = false;
            Ready = true;
            var remaining = (int)MathF.Round(milliseconds * (100 - percent) / 100);
            if (remaining is >= 100 and <= 1000 && percent > 0) pending = remaining;
        }

        if (percent < 99 || pending == 0) return;
        samples[slot] = pending;
        pending = 0;
        slot = (slot + 1) % samples.Length;
        count = Math.Min(count + 1, samples.Length);
        Span<int> sorted = stackalloc int[count];
        samples.AsSpan(0, count).CopyTo(sorted);
        sorted.Sort();
        Estimate = (sorted[(count - 1) / 2] + sorted[count / 2]) / 2;
    }
}
