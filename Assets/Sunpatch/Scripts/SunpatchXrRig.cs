using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRCommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevice = UnityEngine.XR.InputDevice;

namespace Sunpatch
{
    /// <summary>
    /// Minimal XR rig: places the head camera and both hands from the XR input devices
    /// that the PICO plug-in exposes. With no headset (Unity Editor), it falls back to
    /// mouse look, WASD and the left mouse button so the app can still be tried out.
    /// </summary>
    public class SunpatchXrRig : MonoBehaviour
    {
        public Camera HeadCamera { get; private set; }
        public Transform Head { get; private set; }
        public Transform LeftHand { get; private set; }
        public Transform RightHand { get; private set; }
        public bool HasXrHead { get; private set; }

        public readonly ControllerState Left = new ControllerState();
        public readonly ControllerState Right = new ControllerState();

        float _yaw;
        float _pitch;
        const float DesktopEyeHeight = 1.6f;
        readonly List<XRInputSubsystem> _subsystems = new List<XRInputSubsystem>();
        bool _originSet;

        public class ControllerState
        {
            public bool Tracked;
            public bool Trigger;
            public bool TriggerDown;
            public bool TriggerUp;
            public bool Primary;
            public bool PrimaryDown;
            public bool Secondary;
            public bool SecondaryDown;
            public bool Grip;
            public bool GripDown;
            public Vector2 Stick;

            internal void Set(bool trigger, bool primary, bool secondary, bool grip, Vector2 stick)
            {
                TriggerDown = trigger && !Trigger;
                TriggerUp = !trigger && Trigger;
                PrimaryDown = primary && !Primary;
                SecondaryDown = secondary && !Secondary;
                GripDown = grip && !Grip;
                Trigger = trigger;
                Primary = primary;
                Secondary = secondary;
                Grip = grip;
                Stick = stick;
            }
        }

        public void Build()
        {
            var headGo = new GameObject("Head");
            headGo.transform.SetParent(transform, false);
            Head = headGo.transform;
            HeadCamera = headGo.AddComponent<Camera>();
            HeadCamera.tag = "MainCamera";
            HeadCamera.nearClipPlane = 0.02f;
            HeadCamera.farClipPlane = 100f;
            // Transparent black so the PICO passthrough shows behind our content.
            HeadCamera.clearFlags = CameraClearFlags.SolidColor;
            HeadCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            headGo.AddComponent<AudioListener>();

            LeftHand = MakeHand("LeftHand", new Color(0.35f, 0.75f, 1f));
            RightHand = MakeHand("RightHand", new Color(1f, 0.6f, 0.25f));
            Head.localPosition = new Vector3(0f, DesktopEyeHeight, 0f);
        }

        Transform MakeHand(string handName, Color color)
        {
            var hand = new GameObject(handName).transform;
            hand.SetParent(transform, false);
            var model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(model.GetComponent<Collider>());
            model.name = "Model";
            model.transform.SetParent(hand, false);
            model.transform.localScale = new Vector3(0.03f, 0.03f, 0.1f);
            model.GetComponent<Renderer>().sharedMaterial = SunpatchMaterials.Solid(color);
            return hand;
        }

        void Update()
        {
            if (!_originSet) TrySetFloorOrigin();

            XRInputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            HasXrHead = head.isValid && XRSettings.isDeviceActive;

            if (HasXrHead)
            {
                ApplyPose(head, Head);
                UpdateController(XRNode.LeftHand, LeftHand, Left);
                UpdateController(XRNode.RightHand, RightHand, Right);
            }
            else
            {
                UpdateDesktop();
            }
        }

        void TrySetFloorOrigin()
        {
            SubsystemManager.GetSubsystems(_subsystems);
            foreach (var s in _subsystems)
            {
                if (s.running && s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
                {
                    _originSet = true;
                }
            }
        }

        static void ApplyPose(XRInputDevice device, Transform target)
        {
            if (device.TryGetFeatureValue(XRCommonUsages.devicePosition, out Vector3 p))
                target.localPosition = p;
            if (device.TryGetFeatureValue(XRCommonUsages.deviceRotation, out Quaternion r))
                target.localRotation = r;
        }

        static void UpdateController(XRNode node, Transform hand, ControllerState state)
        {
            XRInputDevice device = InputDevices.GetDeviceAtXRNode(node);
            state.Tracked = device.isValid;
            hand.gameObject.SetActive(device.isValid);
            if (!device.isValid)
            {
                state.Set(false, false, false, false, Vector2.zero);
                return;
            }

            ApplyPose(device, hand);
            device.TryGetFeatureValue(XRCommonUsages.triggerButton, out bool trigger);
            device.TryGetFeatureValue(XRCommonUsages.primaryButton, out bool primary);
            device.TryGetFeatureValue(XRCommonUsages.secondaryButton, out bool secondary);
            device.TryGetFeatureValue(XRCommonUsages.gripButton, out bool grip);
            device.TryGetFeatureValue(XRCommonUsages.primary2DAxis, out Vector2 stick);
            state.Set(trigger, primary, secondary, grip, stick);
        }

        void UpdateDesktop()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (mouse == null || keyboard == null) return;

            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue() * 0.15f;
                _yaw += delta.x;
                _pitch = Mathf.Clamp(_pitch - delta.y, -80f, 80f);
            }
            Head.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);

            Vector3 move = Vector3.zero;
            if (keyboard.wKey.isPressed) move += Vector3.forward;
            if (keyboard.sKey.isPressed) move += Vector3.back;
            if (keyboard.aKey.isPressed) move += Vector3.left;
            if (keyboard.dKey.isPressed) move += Vector3.right;
            Vector3 flat = Quaternion.Euler(0f, _yaw, 0f) * move;
            Head.localPosition += flat * (1.5f * Time.deltaTime);

            // The right "hand" sits on the camera and follows the mouse cursor ray.
            RightHand.gameObject.SetActive(true);
            LeftHand.gameObject.SetActive(false);
            // The controller model would sit right in front of the lens here, so hide it.
            Transform model = RightHand.Find("Model");
            if (model != null && model.gameObject.activeSelf) model.gameObject.SetActive(false);
            Ray ray = HeadCamera.ScreenPointToRay(mouse.position.ReadValue());
            RightHand.position = ray.origin + ray.direction * 0.05f;
            RightHand.rotation = Quaternion.LookRotation(ray.direction, Head.up);

            Vector2 stick = Vector2.zero;
            if (keyboard.upArrowKey.isPressed) stick.y += 1f;
            if (keyboard.downArrowKey.isPressed) stick.y -= 1f;
            if (keyboard.leftArrowKey.isPressed) stick.x -= 1f;
            if (keyboard.rightArrowKey.isPressed) stick.x += 1f;

            Right.Tracked = true;
            Right.Set(mouse.leftButton.isPressed, keyboard.spaceKey.isPressed, keyboard.eKey.isPressed,
                keyboard.gKey.isPressed, stick);
            Vector2 leftStick = Vector2.zero;
            if (keyboard.iKey.isPressed) leftStick.y += 1f;
            if (keyboard.kKey.isPressed) leftStick.y -= 1f;
            if (keyboard.jKey.isPressed) leftStick.x -= 1f;
            if (keyboard.lKey.isPressed) leftStick.x += 1f;
            Left.Tracked = false;
            Left.Set(false, keyboard.hKey.isPressed, keyboard.cKey.isPressed, false, leftStick);
        }
    }
}
