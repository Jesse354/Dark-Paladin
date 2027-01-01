using System;
using UnityEngine;
using ClankerStudios.DarkPaladin.Core;
using ClankerStudios.DarkPaladin.CameraSystem;
using ClankerStudios.DarkPaladin.Combat;
using ClankerStudios.DarkPaladin.Player;

public static class LogicTests
{
    private static int _failed;
    private static int _passed;

    public static int Main()
    {
        TestSpeedRamp();
        TestCoyoteAndBuffer();
        TestPitchClamp();
        TestLockOnSelection();
        TestSizeBudget();
        TestDodgeGate();
        TestLocomotionScale();
        TestFaceDirection();
        TestCombatMotionAccumulation();
        TestLookSwitch();
        TestDashDistance();

        Console.WriteLine("Passed: " + _passed + "  Failed: " + _failed);
        return _failed == 0 ? 0 : 1;
    }

    private static void Check(bool condition, string name)
    {
        if (condition) { _passed++; Console.WriteLine("PASS " + name); }
        else { _failed++; Console.WriteLine("FAIL " + name); }
    }

    private static bool Near(float a, float b) { return Math.Abs(a - b) < 0.001f; }

    private static void TestSpeedRamp()
    {
        Check(Near(LocomotionMath.TargetSpeed(0f, false, 2f, 4f, 6f, 0.5f), 0f), "speed idle is zero");
        Check(Near(LocomotionMath.TargetSpeed(0.5f, false, 2f, 4f, 6f, 0.5f), 2f), "speed at walk threshold is walk");
        Check(Near(LocomotionMath.TargetSpeed(1f, false, 2f, 4f, 6f, 0.5f), 4f), "speed full stick is run");
        Check(Near(LocomotionMath.TargetSpeed(1f, true, 2f, 4f, 6f, 0.5f), 6f), "speed full stick sprint is sprint");
        float mid = LocomotionMath.TargetSpeed(0.75f, false, 2f, 4f, 6f, 0.5f);
        Check(mid > 2f && mid < 4f, "speed between walk and run ramps");
        float accel = LocomotionMath.ApproachSpeed(0f, 4f, 10f, 20f, 0.1f);
        Check(Near(accel, 1f), "acceleration advances by rate * dt");
        float decel = LocomotionMath.ApproachSpeed(4f, 0f, 10f, 20f, 0.1f);
        Check(Near(decel, 2f), "deceleration uses decel rate");
        Check(Near(LocomotionMath.ApproachSpeed(1f, 4f, 10f, 20f, 0f), 1f), "zero dt does not change speed");
    }

    private static void TestCoyoteAndBuffer()
    {
        JumpTiming t = new JumpTiming();
        t.Reset();
        t.Tick(true, false, 0.12f, 0.12f, 0.016f);
        t.Tick(true, true, 0.12f, 0.12f, 0.016f);
        Check(t.TryConsumeJump(true, true), "jump while grounded");
        Check(!t.TryConsumeJump(true, true), "jump buffer consumed once");

        t.Reset();
        t.Tick(true, false, 0.12f, 0.12f, 0.016f);
        t.Tick(false, false, 0.12f, 0.12f, 0.05f); // walked off
        t.Tick(false, true, 0.12f, 0.12f, 0.01f);
        Check(t.TryConsumeJump(false, true), "coyote jump shortly after leaving ground");

        t.Reset();
        t.Tick(true, false, 0.12f, 0.12f, 0.016f);
        t.Tick(false, false, 0.12f, 0.12f, 0.02f);
        t.Tick(false, false, 0.12f, 0.12f, 0.20f);
        t.Tick(false, true, 0.12f, 0.12f, 0.01f);
        Check(!t.TryConsumeJump(false, true), "no coyote jump after window expires");

        t.Reset();
        t.Tick(false, true, 0.12f, 0.12f, 0.016f); // press in air
        t.Tick(true, false, 0.12f, 0.12f, 0.05f); // land within buffer
        Check(t.TryConsumeJump(true, true), "buffered jump fires on landing");

        t.Reset();
        t.Tick(false, true, 0.12f, 0.12f, 0.016f);
        t.Tick(false, false, 0.12f, 0.12f, 0.20f);
        t.Tick(true, false, 0.12f, 0.12f, 0.016f);
        Check(!t.TryConsumeJump(true, true), "expired buffer does not jump on landing");

        t.Reset();
        t.Tick(true, true, 0.12f, 0.12f, 0.016f);
        Check(!t.TryConsumeJump(true, false), "disabled jump never fires");

        t.Reset();
        t.Tick(true, false, 0.12f, 0.12f, 0.016f);
        t.NotifyJumped();
        t.Tick(false, true, 0.12f, 0.12f, 0.02f);
        Check(!t.TryConsumeJump(false, true), "jumping does not grant coyote time");
    }

    private static void TestPitchClamp()
    {
        Check(Near(CameraMath.ClampPitch(80f, -35f, 65f), 65f), "pitch clamps to max");
        Check(Near(CameraMath.ClampPitch(-80f, -35f, 65f), -35f), "pitch clamps to min");
        Check(Near(CameraMath.ClampPitch(10f, -35f, 65f), 10f), "pitch inside range unchanged");
        Check(Near(CameraMath.ClampPitch(80f, 65f, -35f), 65f), "pitch clamp tolerates swapped limits");
        float pulled = CameraMath.SmoothCollisionDistance(4f, 4f, 1.5f, 6f, 0.016f);
        Check(Near(pulled, 1.5f), "camera snaps inward on collision");
        float eased = CameraMath.SmoothCollisionDistance(1.5f, 4f, 4f, 6f, 0.1f);
        Check(eased > 1.5f && eased < 4f, "camera eases back out");
    }

    private static void TestLockOnSelection()
    {
        Vector3 camPos = Vector3.zero;
        Vector3 fwd = Vector3.forward;
        float[] scores = new float[4];
        scores[0] = LockOnMath.Score(camPos, fwd, new Vector3(0f, 0f, 10f), 25f, 60f);
        scores[1] = LockOnMath.Score(camPos, fwd, new Vector3(0f, 0f, 5f), 25f, 60f);
        scores[2] = LockOnMath.Score(camPos, fwd, new Vector3(0f, 0f, -5f), 25f, 60f); // behind
        scores[3] = LockOnMath.Score(camPos, fwd, new Vector3(0f, 0f, 40f), 25f, 60f); // too far
        Check(scores[2] < 0f, "target behind camera is not in view");
        Check(scores[3] < 0f, "target beyond range is not eligible");
        Check(LockOnMath.SelectBest(scores, 4, -1) == 1, "nearest in-view target selected");
        Check(LockOnMath.SelectBest(scores, 4, 1) == 0, "excluded current target is skipped");
        Check(LockOnMath.SelectBest(null, 0, -1) == -1, "null scores select nothing");

        float[] signed = new float[] { 0f, 2f, 5f, -3f };
        bool[] eligible = new bool[] { true, true, true, true };
        Check(LockOnMath.SelectSwitch(signed, eligible, 4, 0, 1) == 1, "switch right picks nearest to the right");
        Check(LockOnMath.SelectSwitch(signed, eligible, 4, 0, -1) == 3, "switch left picks nearest to the left");
        bool[] onlyRight = new bool[] { true, true, true, false };
        Check(LockOnMath.SelectSwitch(signed, onlyRight, 4, 0, -1) == 2, "switch wraps when no target on that side");
    }

    private static void TestSizeBudget()
    {
        Check(SizeBudget.Evaluate(0, SizeBudget.ZipLimitBytes, 0.9f) == BudgetStatus.Ok, "empty zip is ok");
        long warn = (long)(SizeBudget.ZipLimitBytes * 0.9);
        Check(SizeBudget.Evaluate(warn, SizeBudget.ZipLimitBytes, 0.9f) == BudgetStatus.Warning, "zip at 90% warns");
        Check(SizeBudget.Evaluate((long)(SizeBudget.ZipLimitBytes * 0.89), SizeBudget.ZipLimitBytes, 0.9f) == BudgetStatus.Ok, "zip at 89% is ok");
        Check(SizeBudget.Evaluate(SizeBudget.ZipLimitBytes, SizeBudget.ZipLimitBytes, 0.9f) == BudgetStatus.Warning, "zip exactly at limit warns");
        Check(SizeBudget.Evaluate(SizeBudget.ZipLimitBytes + 1, SizeBudget.ZipLimitBytes, 0.9f) == BudgetStatus.OverLimit, "zip over limit");
        Check(SizeBudget.Evaluate(SizeBudget.UnpackedLimitBytes + 1, SizeBudget.UnpackedLimitBytes, 0.9f) == BudgetStatus.OverLimit, "unpacked over limit");
        Check(SizeBudget.ProposedBudgetTotalMB() == 500, "proposed category budget totals 500 MB");
        Check(SizeBudget.ZipLimitBytes == 512000000L, "zip limit is decimal 512 MB");
    }

    private static void TestDodgeGate()
    {
        Check(CombatMotorMath.PassesDodgeGate(null), "null dodge gate allows dodge");
        Check(CombatMotorMath.PassesDodgeGate(delegate { return true; }), "true dodge gate allows dodge");
        Check(!CombatMotorMath.PassesDodgeGate(delegate { return false; }), "false dodge gate blocks dodge");
    }

    private static void TestLocomotionScale()
    {
        Check(Near(CombatMotorMath.ClampLocomotionScale(0.4f), 0.4f), "scale inside range unchanged");
        Check(Near(CombatMotorMath.ClampLocomotionScale(-2f), 0f), "negative scale clamps to 0");
        Check(Near(CombatMotorMath.ClampLocomotionScale(3f), 1f), "scale above 1 clamps to 1");
        Check(Near(CombatMotorMath.ClampLocomotionScale(float.NaN), 0f), "NaN scale becomes 0");
    }

    private static void TestFaceDirection()
    {
        float yaw;
        Check(!CombatMotorMath.TryStepYaw(0f, Vector3.zero, 90f, out yaw), "zero direction does not turn");
        Check(!CombatMotorMath.TryStepYaw(0f, Vector3.up, 90f, out yaw), "vertical direction does not turn");
        Check(CombatMotorMath.TryStepYaw(0f, Vector3.right, 30f, out yaw) && Near(yaw, 30f), "turn is limited by max degrees");
        Check(CombatMotorMath.TryStepYaw(0f, Vector3.right, 180f, out yaw) && Near(yaw, 90f), "turn reaches target within limit");
        Check(CombatMotorMath.TryStepYaw(0f, Vector3.left, 20f, out yaw) && Near(yaw, -20f), "turn left is limited");
        Check(CombatMotorMath.TryStepYaw(0f, Vector3.right, -10f, out yaw) && Near(yaw, 0f), "negative max degrees does not turn");
    }

    private static void TestCombatMotionAccumulation()
    {
        Vector3 sum = Vector3.zero;
        sum = CombatMotorMath.Accumulate(sum, new Vector3(1f, 0f, 0f));
        sum = CombatMotorMath.Accumulate(sum, new Vector3(0f, 0f, 2f));
        Check(Near(sum.x, 1f) && Near(sum.z, 2f), "combat deltas accumulate");
        Vector3 ignored = CombatMotorMath.Accumulate(sum, new Vector3(float.NaN, 0f, 0f));
        Check(Near(ignored.x, 1f) && Near(ignored.z, 2f), "non-finite combat delta is ignored");
    }

    private static void TestLookSwitch()
    {
        Vector3 cam = Vector3.zero, fwd = Vector3.forward;
        // Near target off to the side vs. far target dead ahead: look switch prefers the one ahead.
        float near = LockOnMath.LookScore(cam, fwd, new Vector3(4f, 0f, 4f), 25f, 60f);
        float far = LockOnMath.LookScore(cam, fwd, new Vector3(0.5f, 0f, 20f), 25f, 60f);
        float behind = LockOnMath.LookScore(cam, fwd, new Vector3(0f, 0f, -5f), 25f, 60f);
        float tooFar = LockOnMath.LookScore(cam, fwd, new Vector3(0f, 0f, 30f), 25f, 60f);
        Check(far >= 0f && near >= 0f && far < near, "look switch prefers target nearest camera center over nearest distance");
        Check(behind < 0f, "look switch ignores target behind camera");
        Check(tooFar < 0f, "look switch ignores target out of range");
        float[] scores = { 0f, near, far };
        Check(LockOnMath.SelectBest(scores, 3, 0) == 2, "look switch skips current target");
        float[] only = { 0f, -1f };
        Check(LockOnMath.SelectBest(only, 2, 0) == -1, "look switch keeps lock when no other target qualifies");
    }

    private static void TestDashDistance()
    {
        // Mirrors ThirdPersonController: speed eases linearly from 100% to 50% over the dash.
        float speed = 16f, duration = 0.25f, dist = 0f;
        int steps = 240; float dt = duration / steps;
        for (int i = 0; i < steps; i++) { float k = (i + 0.5f) / steps; dist += speed * (1f - 0.5f * k) * dt; }
        Check(Math.Abs(dist - 3.0f) < 0.01f, "dash covers about 3.0 m (" + dist.ToString("F3") + ")");
    }
}
