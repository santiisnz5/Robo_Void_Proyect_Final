using System;
using RobotSurvivor.Prototype;
internal static class Program
{
    private static int passed, assertions;
    private static void Require(bool value, string message) { assertions++; if (!value) throw new Exception(message); }
    private static void Test(string name, Action action) { action(); passed++; Console.WriteLine("PASS " + name); }
    private static bool Throws<T>(Action action) where T : Exception { try { action(); return false; } catch (T) { return true; } }
    private static void PlayAll(double duration)
    {
        var c = new CampaignProgress(duration);
        for (int stage = 0; stage < 4; stage++)
        {
            Require(c.StageIndex == stage, "Wrong stage"); Require(!c.EnterPortal(), "Early portal");
            c.Tick(duration - 1); Require(!c.PortalReady && !c.Overloaded, "Premature overload"); c.Tick(1);
            if (stage == 3) { Require(c.NeedsBoss && !c.PortalReady, "Boss gate missing"); Require(c.MarkBossSpawned(), "Boss spawn"); Require(!c.MarkBossSpawned(), "Duplicate boss"); Require(c.MarkBossDefeated(), "Boss kill"); Require(!c.MarkBossDefeated(), "Duplicate kill"); }
            Require(c.PortalReady && c.EnterPortal(), "Locked portal");
        }
        Require(c.Finished && c.StageIndex == 3 && !c.EnterPortal(), "Victory is not final");
        Require(c.TotalSeconds == duration * 4, "Total time lost"); c.Tick(1); Require(c.TotalSeconds == duration * 4, "Finished clock still runs");
    }
    private static void Main()
    {
        Test("normal campaign: four times 600 seconds", () => PlayAll(600));
        Test("quick campaign: four times 60 seconds", () => PlayAll(60));
        Test("duration validation", () => { foreach (double n in new[] { 0, -1, double.NaN, double.PositiveInfinity }) Require(Throws<ArgumentOutOfRangeException>(() => new CampaignProgress(n)), "Invalid duration accepted"); });
        Test("delta validation", () => { var c = new CampaignProgress(600); foreach (double n in new[] { -1, double.NaN, double.PositiveInfinity }) Require(Throws<ArgumentOutOfRangeException>(() => c.Tick(n)), "Invalid time accepted"); });
        Test("zero delta cannot advance play", () => { var c = new CampaignProgress(60); for (int i = 0; i < 100; i++) c.Tick(0); Require(c.TotalSeconds == 0 && !c.PortalReady, "Zero tick advanced time"); });
        Test("overload increases pressure and stays bounded", () => { var c = new CampaignProgress(600); c.Tick(600); float delay = c.SpawnDelay, aggression = c.Aggression; c.Tick(100000); Require(c.SpawnDelay < delay && c.SpawnDelay >= .28f, "Spawn pressure"); Require(c.Aggression > aggression && c.Aggression <= 3 && c.Overtime == 100000, "Unbounded aggression"); });
        Test("normal stages never request a boss", () => { var c = new CampaignProgress(60); for (int i = 0; i < 3; i++) { c.Tick(60); Require(!c.NeedsBoss && !c.MarkBossSpawned() && !c.MarkBossDefeated(), "Boss in wrong sector"); Require(c.EnterPortal(), "Stage exit"); } });
        Test("phase reset preserves total time", () => { var c = new CampaignProgress(60); c.Tick(97); c.EnterPortal(); Require(c.StageSeconds == 0 && c.TotalSeconds == 97 && !c.Overloaded, "Phase reset"); });
        Test("kill reward exactly once", () => { var o = new ObjectiveTracker(0, true); o.Kills.Add(999); Require(o.Kills.Progress == o.Kills.Target && o.Kills.Claim(), "Reward absent"); for (int i = 0; i < 20; i++) { o.Kills.Add(100); Require(!o.Kills.Claim(), "Duplicate reward"); } });
        Test("three distinct devices required", () => { var o = new ObjectiveTracker(0, true); Require(!o.Activate(-1) && !o.Activate(3), "Invalid device"); for (int i = 0; i < 3; i++) { Require(o.Activate(i) && !o.Activate(i), "Duplicate device"); } Require(o.Devices.Progress == 3 && o.Devices.Claim() && !o.Devices.Claim(), "Device claim"); });
        Test("defense progress can pause and resume", () => { var o = new ObjectiveTracker(0, true); o.Defense.Add(3); o.Defense.Add(0); Require(o.Defense.Progress == 3 && !o.Defense.Claim(), "Early reward"); o.Defense.Add(5); Require(o.Defense.Claim() && !o.Defense.Claim(), "Defense reward"); });
        Test("new stage resets objectives", () => { var o = new ObjectiveTracker(3, true); o.Kills.Add(999); o.Kills.Claim(); o.Activate(0); var n = new ObjectiveTracker(0, true); Require(n.CompletedCount == 0 && !n.IsActivated(0) && n.Kills.Progress == 0, "Leaked objective progress"); });
        Test("all objective rewards counted once", () => { var o = new ObjectiveTracker(0, true); o.Kills.Add(999); o.Kills.Claim(); for (int i = 0; i < 3; i++) o.Activate(i); o.Devices.Claim(); o.Defense.Add(99); o.Defense.Claim(); Require(o.CompletedCount == 3, "Completion count"); });
        Test("100 XP produces four choices and four overflow", () => { var p = new ExperienceProgression(); p.Add(100); Require(p.Level == 5 && p.Experience == 4 && p.PendingChoices == 4, "XP overflow"); for (int i = 0; i < 4; i++) Require(p.ConsumeChoice(), "Missing choice"); Require(!p.ConsumeChoice(), "Extra choice"); });
        Test("XP reset discards level and pending choices", () => { var p = new ExperienceProgression(); p.Add(1000); p.Reset(); Require(p.Level == 1 && p.Experience == 0 && p.PendingChoices == 0 && p.Required == 12, "XP reset"); });
        Test("negative XP rejected", () => { var p = new ExperienceProgression(); Require(Throws<ArgumentOutOfRangeException>(() => p.Add(-1)), "Negative XP accepted"); });
        Test("XP conserved under 10,000 random awards", () => { var rng = new Random(12345); var p = new ExperienceProgression(); long added = 0; for (int i = 0; i < 10000; i++) { int xp = rng.Next(0, 100); added += xp; p.Add(xp); long n = p.Level - 1; Require(added == n * 12 + 4 * n * (n - 1) + p.Experience, "Lost XP"); Require(p.Experience >= 0 && p.Experience < p.Required, "Overflow exceeds threshold"); } });
        Test("100 varied campaigns keep portal and boss invariants", () => { var rng = new Random(19); for (int n = 0; n < 100; n++) { var c = new CampaignProgress(rng.Next(30, 601)); for (int stage = 0; stage < 4; stage++) { for (int step = 0; step < 30; step++) { c.Tick(rng.NextDouble() * c.Duration / 10); Require(!c.PortalReady || (c.Overloaded && (stage < 3 || c.BossDefeated)), "Early portal in fuzz test"); } if (!c.Overloaded) c.Tick(c.Duration); if (stage == 3) { Require(c.MarkBossSpawned(), "Fuzz boss missing"); c.MarkBossDefeated(); } Require(c.EnterPortal(), "Fuzz exit failed"); } Require(c.Finished, "Fuzz victory failed"); } });
        Console.WriteLine("RESULT: " + passed + " scenarios passed; " + assertions + " assertions. These checks exercise pure rules, not Unity physics, rendering or audio.");
    }
}
