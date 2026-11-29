using System;
using SoftballConnect.Domain;
using SoftballConnect.Application;
using SoftballConnect.VR;

static class Program
{
    static int passed;
    static BatPose Pose(float x) => new BatPose(new Vec3(x, 1, 0), new Vec3(x, 2, 0));
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name);
        passed++;
    }
    static void Main()
    {
        var bat = new QuestBatInputSource();
        bat.Track(Pose(0), true, true, 1f / 60);
        Check(!bat.Sample(1f / 120).SwingTriggered, "Tracking acquisition does not create a swing");
        bat.Track(Pose(0.1f), true, true, 1f / 60);
        var first = bat.Sample(1f / 120);
        var second = bat.Sample(1f / 120);
        Check(first.SwingTriggered && first.IsSwingActive && !second.SwingTriggered && second.IsSwingActive,
            "One swing trigger per grip, active across fixed steps");
        Check(Math.Abs(first.LinearVelocity.X - 6) < 0.001f && Math.Abs(second.LinearVelocity.X - 6) < 0.001f,
            "Render motion is interpolated at consistent fixed-step speed");
        bat.Track(Pose(0.2f), true, false, 1f / 60);
        var released = bat.Sample(1f / 120);
        Check(!released.SwingTriggered && !released.IsSwingActive, "Releasing grip disables contacts");
        bat.Track(Pose(3), false, true, 1f / 60);
        Check(!bat.Sample(1f / 120).IsSwingActive, "Lost tracking disables contacts");
        bat.Track(Pose(10), true, true, 1f / 60);
        var restored = bat.Sample(1f / 120);
        Check(!restored.SwingTriggered && restored.LinearVelocity.SqrMagnitude == 0,
            "Restoring tracking at a distant position creates no velocity spike");
        bat.Track(Pose(11), true, true, 1f / 60);
        bat.Reset();
        var reset = bat.Sample(1f / 120);
        Check(!reset.SwingTriggered && reset.LinearVelocity.SqrMagnitude == 0, "Reset removes pending motion");
        // Prepare/windup do not consume input samples; old rendered poses must not accumulate.
        bat.Track(Pose(12), true, false, 1f / 60);
        bat.Track(Pose(13), true, false, 1f / 60);
        bat.Track(Pose(13.1f), true, true, 1f / 60);
        var windup = bat.Sample(1f / 120);
        Check(Math.Abs(windup.LinearVelocity.X - 6) < 0.01f,
            "Unconsumed windup frames do not accumulate a false high-speed swing");
        var session = new GameSessionController(new SimulationSettings(), bat);
        session.SetPaused(true);
        bat.Track(Pose(20), true, false, 1f / 60);
        session.SynchronizeInputPose();
        Check(session.BatPose.Grip.X == 20 && session.State == GameState.Prepare && session.Paused,
            "Pose synchronization rebases collision geometry without advancing game state");
        var domain = new GameSessionController(new SimulationSettings(), new DesktopSwingModel(new SimulationSettings()));
        for (int ball = 0; ball < 5; ball++)
        {
            int steps = 0;
            while (domain.State != GameState.Feedback && steps++ < 3000) domain.Tick(1f / 120);
            if (domain.State != GameState.Feedback) throw new Exception("Round did not reach feedback");
            domain.Next();
        }
        Check(domain.State == GameState.RoundResult && domain.Resolved == 5, "Existing five-ball game loop still completes");
        domain.Restart();
        Check(domain.State == GameState.Prepare && domain.Resolved == 0, "Existing round restart still resets game state");
        Console.WriteLine(passed + " checks passed");
    }
}
