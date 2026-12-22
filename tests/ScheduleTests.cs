using System;

class ScheduleTests {
    static void Check(bool pass) { if(!pass) throw new Exception("Unexpected polling schedule"); }
    static void Main() {
        DateTime now=new DateTime(2026,12,21,10,0,0);
        var poll=new PollSchedule(5);
        Check(poll.Due<=now);
        poll.Begin(now);
        poll.Success();
        Check(poll.Due==now.AddSeconds(5));
        poll.Change(30);
        Check(poll.Due==now.AddSeconds(30));
        poll.Change(1);
        Check(poll.Seconds==60);
        foreach(int delay in new[]{60,120,240,480,480}) {
            poll.Begin(now);
            Check(poll.BackOff(now)==delay);
            now=poll.Due;
        }
        poll.Begin(now);
        Check(PollSchedule.IsLimited(403,""));
        Check(PollSchedule.IsLimited(429,""));
        Check(PollSchedule.IsLimited(200,"limited"));
        Check(!PollSchedule.IsLimited(200,"0,0,0,0"));
        Check(poll.BackOff(now)==480);
        poll.Change(10);
        Check(poll.Due==now.AddSeconds(480));
        poll.Begin(poll.Due);
        poll.Success();
        Check(poll.Due==poll.Started.AddSeconds(10));
        Check(poll.BackOff(poll.Due)==60);
        Console.WriteLine("17 schedule checks OK");
        var recovery=new PollSchedule(15);
        recovery.Begin(now);
        Check(!recovery.TimedOut(now.AddSeconds(39)));
        Check(recovery.TimedOut(now.AddSeconds(40)));
        Check(recovery.BackOff(now.AddSeconds(40))==60);
        Check(recovery.Due==now.AddSeconds(100));
        recovery.Change(30);
        Check(recovery.Due==now.AddSeconds(100));
        recovery.RepairSoon(now.AddSeconds(45));
        Check(recovery.Due==now.AddSeconds(45));
        recovery.Begin(recovery.Due);
        recovery.BackOff(recovery.Started);
        recovery.RepairSoon(recovery.Started.AddSeconds(1));
        Check(recovery.Due==recovery.Started.AddSeconds(30));
        recovery.Begin(recovery.Due);recovery.Success();
        Check(recovery.BackOff(recovery.Started)==60);
        Console.WriteLine("8 recovery schedule checks OK");
        var filter=new ReleaseFilter();
        Check(filter.Next("1,0,0,0")=="1,0,0,0");
        Check(filter.Next("1,0,0,0")=="0,0,0,0");
        Check(filter.Next("unknown")=="unknown");
        Check(filter.Next("?,0,0,0")=="?,0,0,0");
        Check(filter.Next("1,0,0,0")=="0,0,0,0");
        Check(filter.Next("1,+,0,0")=="0,+,0,0");
        Check(filter.Next("2,+,0,0")=="2,0,0,0");
        Check(filter.Next("1,+,0,0")=="0,0,0,0");
        Check(filter.Next("0,0,0,0")=="0,0,0,0");
        Check(filter.Next("1,0,0,0")=="1,0,0,0");
        Check(filter.Next("0,x,0,0")=="unknown");
        Check(filter.Next("1,0,0,0")=="0,0,0,0");
        Check(filter.Next("0,0,1,2")=="0,0,1,2");
        Check(filter.Next("1,0,1,2")=="1,0,0,0");
        Console.WriteLine("14 repeat notification checks OK");
    }
}
