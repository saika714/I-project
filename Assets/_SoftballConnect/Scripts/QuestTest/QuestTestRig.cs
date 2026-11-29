using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace SoftballConnect.QuestTest
{
    // Only used by QuestTest.unity; the desktop game keeps its own camera path.
    public sealed class QuestTestRig : MonoBehaviour
    {
        void Awake()
        {
            var camera = GetComponentInChildren<Camera>();
            var origin = gameObject.AddComponent<XROrigin>();
            origin.Camera = camera;
            origin.CameraFloorOffsetObject = camera.transform.parent.gameObject;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            camera.gameObject.SetActive(false);
            var driver = camera.gameObject.AddComponent<TrackedPoseDriver>();
            driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            driver.positionInput = new InputActionProperty(new InputAction(
                "Head Position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            driver.rotationInput = new InputActionProperty(new InputAction(
                "Head Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
            driver.trackingStateInput = new InputActionProperty(new InputAction(
                "Head Tracking State", InputActionType.Value, "<XRHMD>/trackingState", expectedControlType: "Integer"));
            camera.gameObject.SetActive(true);
            Debug.Log("QuestTest ready: floor origin, head tracking, forward marker at +Z. Controller input is not part of this scene.");
        }
    }
}
