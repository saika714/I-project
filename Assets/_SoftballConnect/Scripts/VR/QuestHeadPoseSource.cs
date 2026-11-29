using SoftballConnect.Input;
using UnityEngine;
using UnityEngine.XR;

namespace SoftballConnect.VR
{
    public sealed class QuestHeadPoseSource : IHeadPoseSource
    {
        Pose lastPose = new Pose(new Vector3(0, 1.65f, 0), Quaternion.identity);
        public bool Tracked { get; private set; }
        public Pose SampleHeadPose(float deltaTime)
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            Tracked = head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked;
            if (Tracked && head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position) &&
                head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
                lastPose = new Pose(position, rotation);
            else Tracked = false;
            return lastPose;
        }
    }
}
