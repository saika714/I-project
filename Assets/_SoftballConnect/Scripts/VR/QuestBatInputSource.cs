using SoftballConnect.Domain;
using System;

namespace SoftballConnect.VR
{
    // A render-frame tracking sample is interpolated across the application's fixed steps.
    public sealed class QuestBatInputSource : IBatInputSource
    {
        BatPose previous, target;
        float duration, elapsed;
        bool tracked, armed, started, seeded;
        public BatPose CurrentPose => target;

        public void Track(BatPose pose, bool valid, bool grip, float deltaTime)
        {
            previous = seeded ? target : pose;
            target = pose;
            duration = Math.Max(deltaTime, 0.0001f);
            elapsed = 0;
            if (!valid || !tracked) { previous = target; started = false; }
            tracked = valid;
            armed = valid && grip;
            if (!armed) started = false;
            seeded = true;
        }

        BatPose SamplePose() => BatPose.Lerp(previous, target, Math.Max(0, Math.Min(1, elapsed / Math.Max(duration, 0.0001f))));

        public BatInputFrame Sample(float deltaTime)
        {
            var before = SamplePose();
            elapsed += Math.Max(0, deltaTime);
            var pose = SamplePose();
            var velocity = deltaTime > 0 ? (pose.Tip - before.Tip) / deltaTime : new Vec3();
            var from = (before.Tip - before.Grip).Normalized;
            var to = (pose.Tip - pose.Grip).Normalized;
            var axis = Vec3.Cross(from, to);
            float angle = (float)Math.Atan2(axis.Magnitude, Vec3.Dot(from, to));
            var angular = deltaTime > 0 && axis.Magnitude > 0.00001f ? axis.Normalized * (angle / deltaTime) : new Vec3();
            bool trigger = tracked && armed && !started && velocity.Magnitude >= 0.6f;
            if (trigger) started = true;
            return new BatInputFrame(pose, velocity, angular, trigger, tracked && armed && started);
        }

        public void Reset()
        {
            previous = target;
            elapsed = duration;
            started = false;
        }
    }
}
