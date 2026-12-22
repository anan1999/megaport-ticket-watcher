using System;

// Only suppress the ticket types already seen in an earlier round.
// An unknown result must never re-arm a previous notification.
internal sealed class ReleaseFilter {
    readonly string[] previous = new string[4];

    internal string Next(string report) {
        string[] rows=report.Split(',');
        if (rows.Length!=previous.Length) return "unknown";
        for (int i=0;i<rows.Length;i++) {
            int value;
            if (rows[i]!="0" && rows[i]!="?" && rows[i]!="+" &&
                (!Int32.TryParse(rows[i],out value) || value<1 || value>999999 || value.ToString()!=rows[i]))
                return "unknown";
        }
        for(int i=0;i<rows.Length;i++){
            if (rows[i]=="0") { previous[i]=null; continue; }
            if (rows[i]=="?") continue;
            int oldCount, newCount;
            bool increased=Int32.TryParse(previous[i],out oldCount) &&
                Int32.TryParse(rows[i],out newCount) && newCount>oldCount;
            bool repeat=previous[i]!=null && !increased;
            if(rows[i]!="+" || previous[i]==null) previous[i]=rows[i];
            if(repeat) rows[i]="0";
        }
        return String.Join(",",rows);
    }
}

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

    internal bool TimedOut(DateTime now) {
        return Started!=DateTime.MinValue && (now-Started).TotalSeconds>=40;
    }

    internal void RepairSoon(DateTime now) {
        // Never start two requests closer together than the configured interval.
        DateTime earliest=Started.AddSeconds(Seconds);
        Due=earliest>now?earliest:now;
    }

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
