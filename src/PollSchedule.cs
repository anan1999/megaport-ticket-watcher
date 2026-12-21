using System;

internal sealed class PollSchedule {
    internal static readonly int[] Choices = { 5, 10, 15, 30, 60 };
    internal int Seconds { get; private set; }
    internal DateTime Started { get; private set; }
    internal DateTime Due { get; private set; }
    int failures;

    internal PollSchedule(int seconds) { Change(seconds); }

    internal void Change(int seconds) {
        Seconds = Array.IndexOf(Choices, seconds) < 0 ? 60 : seconds;
        if (failures == 0 && Started != DateTime.MinValue)
            Due = Started.AddSeconds(Seconds);
    }

    internal void Begin(DateTime now) {
        Started = now;
        Due = now.AddSeconds(Seconds);
    }

    internal void Success() { failures = 0; Due = Started.AddSeconds(Seconds); }

    internal static bool IsLimited(int status, string report) {
        return status == 429 || status == 403 || report == "limited";
    }

    internal int BackOff(DateTime now) {
        failures = Math.Min(failures + 1, 4);
        int delay = Math.Min(60 << (failures - 1), 480);
        Due = now.AddSeconds(delay);
        return delay;
    }
}
