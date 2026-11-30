using System.Collections.Generic;
using SoftballConnect.Application;
using SoftballConnect.Content;
using SoftballConnect.Domain;
using SoftballConnect.Presentation;
using UnityEngine;
using UnityEngine.XR;

namespace SoftballConnect.VR
{
    public sealed class QuestGameBootstrap : MonoBehaviour
    {
        public GameConfig Config;
        [Tooltip("Controller-local direction from grip towards the virtual bat tip.")]
        public Vector3 BatDirection = Vector3.forward;
        public Vector3 GripOffset = Vector3.zero;
        public GameSessionController Session { get; private set; }
        public bool Ready => floorReady && head.Tracked && handTracked && focused && worn;
        public bool Calibrated { get; private set; }
        public bool Japanese { get; private set; }
        public string Status { get; private set; }
        public bool GripHeld { get; private set; }
        public Camera PlayerCamera => stadium.ViewRig.PlayerCamera;
        public Vector3 PanelPosition => PlayerCamera.transform.position + PanelRotation * new Vector3(0, -0.05f, 2);
        public Quaternion PanelRotation => Quaternion.Euler(0, PlayerCamera.transform.eulerAngles.y, 0);
        public bool MenuVisible => !started || Session.Paused || Session.State == GameState.Feedback || Session.State == GameState.RoundResult;
        readonly QuestHeadPoseSource head = new QuestHeadPoseSource();
        readonly QuestBatInputSource bat = new QuestBatInputSource();
        readonly List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
        readonly HashSet<XRInputSubsystem> observedSubsystems = new HashSet<XRInputSubsystem>();
        SimulationSettings settings;
        StadiumView stadium;
        QuestWorldMenu menu;
        bool handTracked, floorReady, focused = true, worn = true, started;
        bool lastA, lastB, lastTrigger, initialized;
        float accumulator, floorPoll;
        const float Step = 1f / 120;

        void Start()
        {
            if (Config == null || Config.Visuals == null) throw new System.InvalidOperationException("Quest game requires GameConfig and Visuals.");
            settings = Config.CreateSettings();
            settings.Validate();
            CreateGame(GameMode.Practice);
            menu = new GameObject("VR Menu").AddComponent<QuestWorldMenu>();
            menu.transform.SetParent(transform, false);
            menu.Initialize(this);
            initialized = true;
        }

        void CreateGame(GameMode mode)
        {
            if (stadium != null) { stadium.gameObject.SetActive(false); Destroy(stadium.gameObject); }
            bat.Reset();
            Session = new GameSessionController(settings, bat, mode);
            Session.SetPaused(true);
            stadium = new GameObject("VR Stadium").AddComponent<StadiumView>();
            stadium.transform.SetParent(transform, false);
            stadium.Initialize(Config, Session);
            stadium.ViewRig.SetHeadPoseSource(head);
            var desktop = stadium.ViewRig.GetComponent<SoftballConnect.Input.DesktopHeadPoseSource>();
            if (desktop != null) desktop.enabled = false;
            started = Calibrated = false;
            accumulator = 0;
        }

        void OnEnable() { UnityEngine.Application.onBeforeRender += BeforeRender; }
        void OnDisable()
        {
            UnityEngine.Application.onBeforeRender -= BeforeRender;
            foreach (var subsystem in observedSubsystems) subsystem.trackingOriginUpdated -= TrackingOriginChanged;
            observedSubsystems.Clear();
        }
        void TrackingOriginChanged(XRInputSubsystem subsystem) { Pause(); Calibrated = false; }
        void BeforeRender() { if (initialized && stadium != null && stadium.ViewRig != null) stadium.ViewRig.Present(0); }
        void OnApplicationFocus(bool value) { focused = value; if (!value) Pause(); }
        void OnApplicationPause(bool value) { if (value) Pause(); }
        public void Pause() { Session?.SetPaused(true); accumulator = 0; bat.Reset(); }

        void Update()
        {
            if (!initialized || stadium == null || stadium.ViewRig == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            stadium.ViewRig.Present(dt);
            var hmd = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            worn = !hmd.TryGetFeatureValue(CommonUsages.userPresence, out bool present) || present;
            floorPoll -= dt;
            if (floorPoll <= 0)
            {
                floorPoll = 1;
                floorReady = false;
                SubsystemManager.GetSubsystems(subsystems);
                foreach (var subsystem in subsystems)
                {
                    if (!subsystem.running) continue;
                    if (observedSubsystems.Add(subsystem)) subsystem.trackingOriginUpdated += TrackingOriginChanged;
                    if (subsystem.GetTrackingOriginMode() != TrackingOriginModeFlags.Floor)
                        subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
                    floorReady |= subsystem.GetTrackingOriginMode() == TrackingOriginModeFlags.Floor;
                }
            }
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            handTracked = right.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked;
            handTracked &= right.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position);
            handTracked &= right.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation);
            bool grip = Button(right, CommonUsages.gripButton);
            GripHeld = handTracked && grip;
            bool a = Button(right, CommonUsages.primaryButton);
            bool b = Button(right, CommonUsages.secondaryButton);
            bool trigger = Button(right, CommonUsages.triggerButton);
            var origin = stadium.ViewRig.Origin;
            Vector3 worldGrip = origin.TransformPoint(position + rotation * GripOffset);
            Vector3 worldTip = worldGrip + origin.rotation * rotation * BatDirection.normalized * settings.BatLength;
            var pose = new BatPose(ToDomain(worldGrip), ToDomain(worldTip));
            bat.Track(pose, Ready, grip && started && !Session.Paused && Session.State == GameState.BallInFlight, dt);
            if (!Ready)
            {
                Pause();
                Status = !focused || !worn ? "Headset inactive" : !head.Tracked ? "Waiting for headset tracking" :
                    !floorReady ? "Waiting for floor tracking" : "Waiting for right controller";
            }
            else Status = !Calibrated ? "Look towards the pitcher, then select ALIGN" : Session.Paused ? "Paused - select START / RESUME" : "Hold right GRIP and swing";
            if (b && !lastB) { Pause(); menu.Place(); }
            if (MenuVisible && ((trigger && !lastTrigger) || (a && !lastA))) menu.Select(a && !lastA);
            Session.RunRequested = Ready && !Session.Paused && Session.State == GameState.BaseRunning && a;
            lastA = a; lastB = b; lastTrigger = trigger;
            if (!Session.Paused)
            {
                accumulator += dt;
                while (accumulator >= Step)
                {
                    var before = Session.State;
                    Session.Tick(Step);
                    if (before == GameState.PitchWindup && Session.State == GameState.BallInFlight)
                        Session.SynchronizeInputPose();
                    accumulator -= Step;
                }
            }
            stadium.Present(dt);
            if (handTracked) stadium.PresentTrackedBat(pose);
            menu.Present();
        }

        static bool Button(InputDevice device, InputFeatureUsage<bool> usage) => device.TryGetFeatureValue(usage, out bool value) && value;
        static Vec3 ToDomain(Vector3 v) => new Vec3(v.x, v.y, v.z);
        public void Align()
        {
            if (!Ready) return;
            Pause();
            var pose = head.SampleHeadPose(0);
            var origin = stadium.ViewRig.Origin;
            origin.rotation = Quaternion.Euler(0, -pose.rotation.eulerAngles.y, 0);
            Vector3 offset = origin.rotation * new Vector3(pose.position.x, 0, pose.position.z);
            origin.position = new Vector3(Config.PlayerView.EyePosition.x, 0, Config.PlayerView.EyePosition.z) - offset;
            Calibrated = true;
            bat.Reset();
            menu.Place();
        }
        public void Resume()
        {
            if (!Ready || !Calibrated) return;
            started = true;
            Session.SynchronizeInputPose();
            Session.SetPaused(false);
        }
        public void Next()
        {
            if (!Ready || !Calibrated) return;
            Session.SetPaused(false);
            if (Session.State == GameState.RoundResult) Session.Restart();
            else Session.Next();
            Resume();
        }
        public void Restart() { Session.Restart(); Pause(); }
        public void ChangeMode() { CreateGame(Session.Mode == GameMode.Practice ? GameMode.Match : GameMode.Practice); menu.Place(); }
        public void CyclePitch() { Session.CyclePracticePitch(); }
        public void ToggleLanguage() { Japanese = !Japanese; }
        public void PrimaryAction()
        {
            if (!Ready) return;
            if (!Calibrated) { Align(); return; }
            if (Session.State == GameState.Feedback || Session.State == GameState.RoundResult) Next();
            else Resume();
        }
        public void CycleBatDirection()
        {
            if (!MenuVisible) return;
            Pause();
            BatDirection = Vector3.Dot(BatDirection.normalized, Vector3.forward) > 0.9f ? Vector3.back :
                Vector3.Dot(BatDirection.normalized, Vector3.back) > 0.9f ? Vector3.up : Vector3.forward;
            bat.Reset();
        }
    }
}
