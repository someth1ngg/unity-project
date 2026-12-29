using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace PCVRController
{
    /// <summary>
    /// 电脑端 VR 手柄模拟 rig。
    /// 不修改原场景环境：运行时接管原 Main Camera，生成左右 VR 手柄模型与红色交互射线。
    /// 支持 WASD 行走、鼠标转向、鼠标左/右键触发对应手柄的射线交互。
    /// </summary>
    [DisallowMultipleComponent]
    public class PCVRControllerRig : MonoBehaviour
    {
        [Header("手柄模型")]
        [Tooltip("VR 模板自带的 UniversalController.fbx；留空则使用简易几何手柄")]
        public GameObject controllerModelPrefab;

        [Header("红色交互射线")]
        public Color rayColor = new Color(1f, 0.08f, 0.08f, 1f);
        public Color rayHitColor = new Color(1f, 0f, 0f, 1f);
        public float rayWidth = 0.008f;
        public float rayLength = 8f;
        public float reticleSize = 0.045f;

        [Header("移动与视角")]
        public float moveSpeed = 3.5f;
        public float runMultiplier = 2f;
        public float mouseSensitivity = 0.13f;
        public float eyeHeight = 1.65f;
        public float gravity = -18f;
        public float jumpSpeed = 5f;
        public bool lockCursorOnStart = true;
        public bool showHelpOverlay = false;
        public bool autoDisableWhenVRActive = true;

        private Camera rigCamera;
        private CharacterController characterController;
        private Hand leftHand;
        private Hand rightHand;
        private Material rayMaterial;
        private Material reticleMaterial;

        private float yaw;
        private float pitch;
        private float verticalVelocity;
        private bool grounded;
        private bool flyMode;
        private bool cursorWasLocked;
        private float bobPhase;
        private string lastHitName = "无";
        private bool initialized;

        private sealed class Hand
        {
            public string name;
            public Transform root;
            public Transform model;
            public LineRenderer line;
            public Transform reticle;
            public Vector3 baseLocalPos;
            public Quaternion baseLocalRot;
            public bool hasHit;
            public Collider hitCollider;
            public float triggerPulse;
            public bool wasTriggerDown;
            public PCVRGrabbable grabbed;
        }

        private void Awake()
        {
            BuildRig();
        }

        private void Start()
        {
            if (lockCursorOnStart)
                LockCursor();
        }

        private void OnDestroy()
        {
            if (rayMaterial != null) Destroy(rayMaterial);
            if (reticleMaterial != null) Destroy(reticleMaterial);
        }

        private void BuildRig()
        {
            if (initialized) return;
            initialized = true;

            // 1. 继承原场景主相机的位置/朝向/参数，保证开局画面与原场景一致
            Camera originalCamera = Camera.main;
            Vector3 startPos = new Vector3(0f, 0.2f, 0f);
            Quaternion startRot = Quaternion.Euler(-12f, 0f, 0f);
            float fov = 60f;
            float nearClip = 0.05f;
            float farClip = 1000f;
            Color bg = new Color(0.192f, 0.302f, 0.475f, 0f);
            CameraClearFlags clearFlags = CameraClearFlags.Skybox;

            if (originalCamera != null && !originalCamera.transform.IsChildOf(transform))
            {
                // 俯视展示相机（高于 6m）不适合作为第一人称出生点，改用场景 XROrigin 位置或原点
                if (originalCamera.transform.position.y > 6f)
                {
                    startPos = FindXROriginPosition();
                    yaw = 0f;
                    pitch = -6f;
                }
                else
                {
                    startPos = originalCamera.transform.position - Vector3.up * eyeHeight;
                    Vector3 e = originalCamera.transform.eulerAngles;
                    yaw = e.y;
                    pitch = NormalizeAngle(e.x);
                }
                startRot = Quaternion.Euler(0f, yaw, 0f);
                fov = originalCamera.fieldOfView;
                nearClip = originalCamera.nearClipPlane;
                farClip = originalCamera.farClipPlane;
                bg = originalCamera.backgroundColor;
                clearFlags = originalCamera.clearFlags;

                originalCamera.enabled = false;
                AudioListener originalListener = originalCamera.GetComponent<AudioListener>();
                if (originalListener != null) originalListener.enabled = false;
            }
            else
            {
                yaw = 0f;
                pitch = -6f;
            }

            // 贴地：避免从空中出生或埋进地形
            RaycastHit groundHit;
            if (Physics.Raycast(startPos + Vector3.up * 8f, Vector3.down, out groundHit, 30f, ~0, QueryTriggerInteraction.Ignore))
                startPos = new Vector3(startPos.x, groundHit.point.y + 0.05f, startPos.z);

            transform.position = startPos;
            transform.rotation = startRot;

            // 2. 角色移动碰撞体
            characterController = GetComponent<CharacterController>();
            if (characterController == null)
                characterController = gameObject.AddComponent<CharacterController>();
            characterController.center = new Vector3(0f, eyeHeight * 0.5f, 0f);
            characterController.height = eyeHeight;
            characterController.radius = 0.28f;
            characterController.stepOffset = 0.4f;
            characterController.slopeLimit = 45f;

            // 3. 相机挂在 rig 下，眼高位置
            GameObject cameraObj = new GameObject("VR Camera");
            cameraObj.transform.SetParent(transform, false);
            cameraObj.transform.localPosition = new Vector3(0f, eyeHeight, 0f);
            cameraObj.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            rigCamera = cameraObj.AddComponent<Camera>();
            rigCamera.tag = "MainCamera";
            rigCamera.fieldOfView = fov;
            rigCamera.nearClipPlane = nearClip;
            rigCamera.farClipPlane = farClip;
            rigCamera.clearFlags = clearFlags;
            rigCamera.backgroundColor = bg;
            cameraObj.AddComponent<AudioListener>();

            // 4. 材质（Unlit，保证红线在 URP / Built-in 下均可见）
            rayMaterial = CreateUnlitMaterial(rayColor);
            reticleMaterial = CreateUnlitMaterial(rayHitColor);

            // 5. 左右 VR 手柄 + 红色射线
            leftHand = CreateHand("Left VR Controller",
                new Vector3(-0.23f, -0.20f, 0.48f),
                Quaternion.Euler(12f, -22f, -28f), false);
            rightHand = CreateHand("Right VR Controller",
                new Vector3(0.23f, -0.20f, 0.48f),
                Quaternion.Euler(12f, 22f, 28f), true);

            UpdateCameraRotation();
        }

        private static float NormalizeAngle(float angle)
        {
            if (angle > 180f) angle -= 360f;
            if (angle < -180f) angle += 360f;
            return angle;
        }

        private static Material CreateUnlitMaterial(Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader);
            if (mat.HasProperty("_Color")) mat.color = color;
            return mat;
        }

        private Hand CreateHand(string handName, Vector3 localPos, Quaternion localRot, bool isRight)
        {
            GameObject handObj = new GameObject(handName);
            handObj.transform.SetParent(rigCamera.transform, false);
            handObj.transform.localPosition = localPos;
            handObj.transform.localRotation = localRot;

            Hand hand = new Hand
            {
                name = handName,
                root = handObj.transform,
                baseLocalPos = localPos,
                baseLocalRot = localRot
            };

            // 手柄模型
            if (controllerModelPrefab != null)
            {
                GameObject model = Instantiate(controllerModelPrefab, handObj.transform, false);
                model.name = "Controller Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                model.transform.localScale = Vector3.one;
                hand.model = model.transform;
            }
            else
            {
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(fallback.GetComponent<Collider>());
                fallback.name = "Controller Model (Fallback)";
                fallback.transform.SetParent(handObj.transform, false);
                fallback.transform.localPosition = new Vector3(0f, 0f, 0.05f);
                fallback.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                fallback.transform.localScale = new Vector3(0.045f, 0.09f, 0.045f);
                if (fallback.TryGetComponent<Renderer>(out Renderer r))
                    r.sharedMaterial = reticleMaterial;
                hand.model = fallback.transform;
            }

            // 红色交互射线
            GameObject rayObj = new GameObject("VR Interaction Ray (Red)");
            rayObj.transform.SetParent(handObj.transform, false);
            LineRenderer line = rayObj.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.startWidth = rayWidth;
            line.endWidth = rayWidth * 0.6f;
            line.startColor = rayColor;
            line.endColor = rayColor;
            line.material = rayMaterial;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.lightProbeUsage = LightProbeUsage.Off;
            line.SetPosition(0, new Vector3(0f, 0f, 0.08f));
            line.SetPosition(1, new Vector3(0f, 0f, rayLength));
            hand.line = line;

            // 射线命中点红色光标
            GameObject reticle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(reticle.GetComponent<Collider>());
            reticle.name = "VR Ray Reticle";
            reticle.transform.SetParent(transform, false);
            reticle.transform.localScale = Vector3.one * reticleSize;
            if (reticle.TryGetComponent<Renderer>(out Renderer rr))
                rr.sharedMaterial = reticleMaterial;
            reticle.SetActive(false);
            hand.reticle = reticle.transform;

            return hand;
        }

        private void Update()
        {
            if (autoDisableWhenVRActive && IsRealVRActive())
            {
                enabled = false;
                return;
            }

            // 开场引导或暂停菜单（timeScale=0）时释放鼠标，避免锁定/移动与 UI 滑条冲突
            if (Time.timeScale <= 0f)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                return;
            }

            HandleCursor();

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            // 视角：鼠标移动（锁定鼠标时）或方向键
            Vector2 mouseDelta = mouse.delta.ReadValue();
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                yaw += mouseDelta.x * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - mouseDelta.y * mouseSensitivity, -85f, 85f);
            }
            if (kb.leftArrowKey.isPressed) yaw -= 90f * Time.deltaTime;
            if (kb.rightArrowKey.isPressed) yaw += 90f * Time.deltaTime;
            if (kb.upArrowKey.isPressed) pitch = Mathf.Clamp(pitch + 60f * Time.deltaTime, -85f, 85f);
            if (kb.downArrowKey.isPressed) pitch = Mathf.Clamp(pitch - 60f * Time.deltaTime, -85f, 85f);

            if (kb.fKey.wasPressedThisFrame) flyMode = !flyMode;

            // 行走：WASD + 方向键（方向键同时可转向，为避免冲突，方向键上下用于前后移动）
            float forwardInput = 0f;
            float rightInput = 0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) forwardInput += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) forwardInput -= 1f;
            if (kb.dKey.isPressed) rightInput += 1f;
            if (kb.aKey.isPressed) rightInput -= 1f;

            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 moveDir = (forward * forwardInput + right * rightInput).normalized;
            float speed = moveSpeed * ((kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) ? runMultiplier : 1f);

            if (flyMode)
            {
                float upInput = 0f;
                if (kb.eKey.isPressed || kb.spaceKey.isPressed) upInput += 1f;
                if (kb.qKey.isPressed || kb.cKey.isPressed) upInput -= 1f;
                Vector3 flyMotion = (moveDir * speed + Vector3.up * upInput * speed) * Time.deltaTime;
                characterController.Move(flyMotion);
                verticalVelocity = 0f;
            }
            else
            {
                if (kb.spaceKey.wasPressedThisFrame && characterController.isGrounded)
                    verticalVelocity = jumpSpeed;
                verticalVelocity += gravity * Time.deltaTime;
                Vector3 motion = moveDir * speed * Time.deltaTime + Vector3.up * verticalVelocity * Time.deltaTime;
                characterController.Move(motion);
            }

            bool moving = moveDir.sqrMagnitude > 0.01f;
            if (moving) bobPhase += Time.deltaTime * 9f;
            else bobPhase += Time.deltaTime * 1.5f;

            UpdateCameraRotation();
            UpdateHandPose(leftHand, mouse.leftButton.wasPressedThisFrame, mouse.leftButton.isPressed,
                mouse.leftButton.wasReleasedThisFrame, moving);
            UpdateHandPose(rightHand, mouse.rightButton.wasPressedThisFrame, mouse.rightButton.isPressed,
                mouse.rightButton.wasReleasedThisFrame, moving);
        }

        private void HandleCursor()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (Cursor.lockState != CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)
            {
                LockCursor();
            }
            cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
        }

        private void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static Vector3 FindXROriginPosition()
        {
            System.Type xrOriginType = System.Type.GetType(
                "UnityEngine.XR.Interaction.Toolkit.XROrigin, Unity.XR.Interaction.Toolkit", false);
            if (xrOriginType != null)
            {
                UnityEngine.Object obj = UnityEngine.Object.FindObjectOfType(xrOriginType);
                if (obj != null) return ((Component)obj).transform.position;
            }
            return new Vector3(0f, 0.2f, 0f);
        }

        private bool IsRealVRActive()
        {
#if ENABLE_VR
            try { return UnityEngine.XR.XRSettings.isDeviceActive; }
            catch { return false; }
#else
            return false;
#endif
        }

        private void UpdateCameraRotation()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            rigCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void UpdateHandPose(Hand hand, bool triggerDown, bool triggerHeld, bool triggerReleased, bool moving)
        {
            if (hand == null || hand.root == null) return;
            float amplitude = moving ? 1f : 0.25f;
            Vector3 bob = new Vector3(
                Mathf.Cos(bobPhase) * 0.008f * amplitude,
                Mathf.Abs(Mathf.Sin(bobPhase)) * 0.012f * amplitude,
                0f);
            hand.root.localPosition = hand.baseLocalPos + bob;
            hand.triggerPulse = Mathf.MoveTowards(hand.triggerPulse, triggerHeld ? 1f : 0f, Time.deltaTime * 8f);
            hand.root.localRotation = hand.baseLocalRot * Quaternion.Euler(hand.triggerPulse * 10f, 0f, 0f);

            Vector3 localTip = new Vector3(0f, 0f, 0.08f);

            // 已抓着石头：缩短射线，松开鼠标即按手柄速度抛出
            if (hand.grabbed != null)
            {
                if (triggerReleased || !hand.grabbed.IsGrabbed)
                {
                    hand.grabbed.Release();
                    hand.grabbed = null;
                    lastHitName = "已扔出石头";
                    Debug.Log("[PCVRControllerRig] " + hand.name + " 松手，扔出石头");
                }
                else
                {
                    hand.line.startWidth = rayWidth * 1.4f;
                    hand.line.endWidth = rayWidth * 0.8f;
                    hand.line.startColor = rayHitColor;
                    hand.line.endColor = rayHitColor;
                    hand.line.SetPosition(0, localTip);
                    hand.line.SetPosition(1, new Vector3(0f, 0f, 0.22f));
                    hand.reticle.gameObject.SetActive(false);
                    hand.wasTriggerDown = triggerDown;
                    return;
                }
            }

            Vector3 origin = hand.root.TransformPoint(localTip);
            Vector3 direction = hand.root.forward;

            RaycastHit[] hits = Physics.RaycastAll(origin, direction, rayLength, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit best = default;
            float bestDist = float.MaxValue;
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null || col == characterController) continue;
                if (col.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < bestDist)
                {
                    best = hits[i];
                    bestDist = hits[i].distance;
                    found = true;
                }
            }

            hand.hasHit = found;
            hand.hitCollider = found ? best.collider : null;

            Vector3 endWorld = found ? best.point : origin + direction * rayLength;
            hand.line.startWidth = rayWidth * (1f + hand.triggerPulse * 0.8f);
            hand.line.endWidth = rayWidth * 0.6f * (1f + hand.triggerPulse * 0.8f);
            hand.line.startColor = rayColor;
            hand.line.endColor = found ? rayHitColor : rayColor;
            hand.line.SetPosition(0, localTip);
            hand.line.SetPosition(1, hand.root.InverseTransformPoint(endWorld));

            if (found)
            {
                hand.reticle.gameObject.SetActive(true);
                hand.reticle.position = best.point + best.normal * 0.02f;
                float pulse = 1f + hand.triggerPulse * 0.9f;
                hand.reticle.localScale = Vector3.one * reticleSize * pulse;
                lastHitName = best.collider.name;
            }
            else
            {
                hand.reticle.gameObject.SetActive(false);
            }

            if (triggerDown && found && hand.hitCollider != null)
            {
                hand.triggerPulse = 1f;
                PCVRGrabbable grab = hand.hitCollider.GetComponentInParent<PCVRGrabbable>();
                if (grab != null && !grab.IsGrabbed)
                {
                    grab.Grab(hand.root);
                    hand.grabbed = grab;
                    lastHitName = hand.hitCollider.name + "（已抓起，松开鼠标扔出）";
                    hand.line.startColor = rayHitColor;
                    hand.line.endColor = rayHitColor;
                    hand.line.SetPosition(0, localTip);
                    hand.line.SetPosition(1, hand.root.InverseTransformPoint(best.point));
                    hand.reticle.gameObject.SetActive(false);
                    Debug.Log("[PCVRControllerRig] " + hand.name + " 抓起：" + hand.hitCollider.name);
                    hand.wasTriggerDown = triggerDown;
                    return;
                }
                hand.hitCollider.gameObject.SendMessage("OnVRSelect", gameObject, SendMessageOptions.DontRequireReceiver);
                Debug.Log("[PCVRControllerRig] " + hand.name + " 射线命中并触发：" + hand.hitCollider.name);
            }

            hand.wasTriggerDown = triggerDown;
        }

        private void OnGUI()
        {
            if (!showHelpOverlay) return;

            GUIStyle box = new GUIStyle(GUI.skin.box);
            box.alignment = TextAnchor.UpperLeft;
            box.fontSize = 14;
            box.normal.textColor = new Color(1f, 1f, 1f, 1f);
            box.padding = new RectOffset(12, 12, 10, 10);

            string status = cursorWasLocked ? "鼠标已锁定（Esc 释放）" : "鼠标已释放（点击画面重新锁定）";
            string fly = flyMode ? "开启" : "关闭";
            string text =
                "<b>电脑端 VR 手柄模拟</b>\n" +
                "WASD 行走 · 鼠标转向 · 左Shift 加速 · 空格跳跃\n" +
                "Q/E 下降/上升 · F 飞行模式(" + fly + ")\n" +
                "按住鼠标左键 = 左手、右键 = 右手红色射线，瞄准石头抓起，松开即扔出\n" +
                "Esc 释放鼠标 · " + status + "\n" +
                "当前射线命中：" + lastHitName;

            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.Box(new Rect(14, 14, 520, 126), "", box);
            GUI.color = Color.white;
            GUI.Label(new Rect(24, 20, 500, 116), text, new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = new GUIStyleState { textColor = Color.white },
                richText = true,
                wordWrap = true
            });
        }
    }
}
