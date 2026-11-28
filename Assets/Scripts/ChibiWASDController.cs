using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(CharacterController))]
public class ChibiWASDController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3.0f;
    public float sprintSpeed = 5.5f;
    public float rotationSpeed = 12f;
    public float gravity = -19.62f;
    public float jumpHeight = 1.2f;

    [Header("Ground & Collider")]
    public bool autoFitCollider = true;
    public bool showGreenColliderOutline = true;
    public bool showControlsOnScreen = true;

    [Header("Camera Reference")]
    public Transform cameraTransform;

    [Header("Animation Clips (Auto-Loaded)")]
    public RuntimeAnimatorController animatorController;
    public AnimationClip idleClip;
    public AnimationClip walkClip;
    public AnimationClip runClip;
    public AnimationClip jumpClip;
    public AnimationClip waveClip;
    public AnimationClip headTiltClip;

    [Header("Newari Greeting & Voice")]
    public AudioSource voiceSource;
    public AudioClip[] greetingClips;
    [Range(0.8f, 1.5f)]
    public float chibiVoicePitch = 1.18f;

    [Header("Facial Expressions")]
    public SkinnedMeshRenderer faceMesh;
    public bool smiling = false;

    private CharacterController controller;
    private Animator animator;
    private Vector3 velocity;
    private bool isGrounded = true;
    private float floorY = 0f;

    // Animation state tracking
    private string currentStateName = "";
    private float actionTimer = 0f;
    private float jumpAnimTimer = 0f;

    // Greeting dialogue lines (Newari + English)
    private int greetingIndex = 0;
    private float speechBubbleTimer = 0f;
    private string activeSpeechNewari = "";
    private string activeSpeechEnglish = "";

    private readonly string[] newariLines = new string[]
    {
        "à¤œà¥à¤µà¤œà¤²à¤ªà¤¾! à¤¯à¤² à¤²à¤¾à¤¯à¥à¤•à¥‚à¤‡ à¤²à¤¸à¤•à¥à¤¸! (Jwojalapa!)",
        "à¤¥à¥à¤µ à¤šà¥à¤¯à¤¾à¤¸à¤¿à¤‚ à¤¦à¥‡à¤—à¤ƒ à¤–à¤ƒ â€” à¤šà¥à¤¯à¤¾à¤—à¥‚ à¤•à¥à¤‚ à¤¦à¥à¤—à¥ à¤¦à¥‡à¤—à¤ƒ!",
        "à¤¸à¥à¤­à¤¾à¤¯à¥! (Subhay!) à¤œà¤¿ à¤¨à¤¾à¤ª à¤šà¤¾à¤ƒà¤¹à¥à¤¯à¥‚à¤—à¥à¤²à¥€ à¤¯à¤•à¥à¤µ à¤¸à¥à¤­à¤¾à¤¯à¥!"
    };

    private readonly string[] englishLines = new string[]
    {
        "Greetings! Welcome to Yala (Patan) Durbar Square!",
        "This is Chyasingh Dega â€” the 1723 AD octagonal temple!",
        "Thank you so much for exploring our heritage with me!"
    };

    // BlendShape indices
    private int blinkIndex = -1;
    private int smileIndex = -1;
    private float blinkTimer = 3.0f;
    private float currentBlinkWeight = 0f;
    private float currentSmileWeight = 0f;

    void OnEnable()
    {
        controller = GetComponent<CharacterController>();
#if UNITY_EDITOR
        EditorAutoLoadClips();
#endif
        if (autoFitCollider)
        {
            FitColliderToMesh();
        }
        SetupBlendShapes();
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
#if UNITY_EDITOR
        EditorAutoLoadClips();
#endif
        SetupBlendShapes();
        SetupAudioSource();

        if (Application.isPlaying)
        {
            GameObject oldArch = GameObject.Find("Newari_Architecture");
            if (oldArch != null)
            {
                Destroy(oldArch);
            }

            Shader skyShader = Shader.Find("Skybox/AnimatedCloudsSkybox");
            if (skyShader != null && (RenderSettings.skybox == null || RenderSettings.skybox.shader != skyShader))
            {
                Material skyMat = new Material(skyShader);
                skyMat.name = "M_AnimatedCloudsSky_Runtime";
                RenderSettings.skybox = skyMat;
                DynamicGI.UpdateEnvironment();
            }

            // Ensure Mountain Top Environment (Cliffs, Himalayan Pine Trees & Sea of Clouds) is active
            if (FindAnyObjectByType<MountainEnvironmentBuilder>() == null)
            {
                GameObject mtn = new GameObject("Mountain_Environment_Builder");
                mtn.AddComponent<MountainEnvironmentBuilder>();
            }

            foreach (Transform child in transform)
            {
                if (child.localPosition.sqrMagnitude > 1.0f)
                {
                    child.localPosition = Vector3.zero;
                }
            }

            float groundY = 0f;
            GameObject pavement = GameObject.Find("Pavement");
            if (pavement != null)
            {
                if (!pavement.activeSelf) pavement.SetActive(true);
                groundY = pavement.transform.position.y;

                BoxCollider boxCol = pavement.GetComponent<BoxCollider>();
                if (boxCol == null)
                {
                    boxCol = pavement.AddComponent<BoxCollider>();
                    boxCol.center = new Vector3(0f, -0.5f, 0f);
                    boxCol.size = new Vector3(10f, 1.0f, 10f);
                }
            }

            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            if (renderers != null && renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

                float dy = groundY - b.min.y;
                bool wasEnabled = controller.enabled;
                controller.enabled = false;
                transform.position += new Vector3(0f, dy + 0.01f, 0f);
                controller.enabled = wasEnabled;
            }

            floorY = transform.position.y;

            if (autoFitCollider)
            {
                FitColliderToMesh();
            }

            if (Camera.main != null)
            {
                cameraTransform = Camera.main.transform;

                ThirdPersonOrbitCamera orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
                if (orbitCam == null)
                {
                    orbitCam = Camera.main.gameObject.AddComponent<ThirdPersonOrbitCamera>();
                }
                orbitCam.target = this.transform;
                orbitCam.targetOffset = new Vector3(0f, 0.85f, 0f);
                orbitCam.distance = 3.5f;
                orbitCam.yMinLimit = -50f;
            }

            InitAnimatorSystem();
            PlayAnim("idle", 0.1f);

            // Greet the player automatically on start!
            TriggerNewariGreeting();
        }
    }

    private void SetupAudioSource()
    {
        if (voiceSource == null)
        {
            voiceSource = GetComponent<AudioSource>();
            if (voiceSource == null && Application.isPlaying)
            {
                voiceSource = gameObject.AddComponent<AudioSource>();
            }
        }
        if (voiceSource != null)
        {
            voiceSource.playOnAwake = false;
            voiceSource.spatialBlend = 0.2f; // Mostly 2D so her voice is always clear
            voiceSource.pitch = chibiVoicePitch;
        }
    }

    public void TriggerNewariGreeting()
    {
        int idx = greetingIndex % newariLines.Length;
        activeSpeechNewari = newariLines[idx];
        activeSpeechEnglish = englishLines[idx];
        speechBubbleTimer = 5.0f;

        actionTimer = (waveClip != null) ? waveClip.length : 2.2f;
        PlayAnim("wave", 0.15f, true);

        if (voiceSource != null && greetingClips != null && greetingClips.Length > 0)
        {
            AudioClip clip = greetingClips[idx % greetingClips.Length];
            if (clip != null)
            {
                voiceSource.Stop();
                voiceSource.pitch = chibiVoicePitch;
                voiceSource.PlayOneShot(clip);
            }
        }

        greetingIndex++;
    }

#if UNITY_EDITOR
    [ContextMenu("Auto-Load Animation & Audio Clips")]
    public void EditorAutoLoadClips()
    {
        if (animatorController == null)
        {
            animatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Newari_Girl/Animations/ChibiGirl_Animator.controller");
        }
        if (idleClip == null) idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Newari_Girl/Animations/idle.anim");
        if (walkClip == null) walkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Newari_Girl/Animations/walk.anim");
        if (runClip == null) runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Newari_Girl/Animations/run.anim");
        if (jumpClip == null) jumpClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Newari_Girl/Animations/jump.anim");
        if (waveClip == null) waveClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Newari_Girl/Animations/wave.anim");
        if (headTiltClip == null) headTiltClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Newari_Girl/Animations/head_tilt.anim");

        if (greetingClips == null || greetingClips.Length != 3 || greetingClips[0] == null)
        {
            AudioClip c1 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Newari_Girl/Audio/greeting_1.wav");
            AudioClip c2 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Newari_Girl/Audio/greeting_2.wav");
            AudioClip c3 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Newari_Girl/Audio/greeting_3.wav");
            if (c1 != null)
            {
                greetingClips = new AudioClip[] { c1, c2, c3 };
            }
        }

        animator = GetComponent<Animator>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null && animatorController != null && animator.runtimeAnimatorController != animatorController)
        {
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
        }
    }
#endif

    private void InitAnimatorSystem()
    {
        animator = GetComponent<Animator>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null) animator = gameObject.AddComponent<Animator>();

        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (animatorController != null)
        {
            animator.runtimeAnimatorController = animatorController;
        }
    }

    private void PlayAnim(string stateName, float fadeTime = 0.15f, bool forceRestart = false)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (!forceRestart && currentStateName == stateName) return;

        currentStateName = stateName;
        if (forceRestart)
        {
            animator.CrossFadeInFixedTime(stateName, fadeTime, 0, 0f);
        }
        else
        {
            animator.CrossFadeInFixedTime(stateName, fadeTime);
        }
    }

    private void SetupBlendShapes()
    {
        if (faceMesh == null)
        {
            SkinnedMeshRenderer[] smrs = GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var smr in smrs)
            {
                if (smr.sharedMesh != null && smr.sharedMesh.blendShapeCount > 0)
                {
                    faceMesh = smr;
                    break;
                }
            }
        }

        if (faceMesh != null && faceMesh.sharedMesh != null)
        {
            blinkIndex = faceMesh.sharedMesh.GetBlendShapeIndex("Blink");
            smileIndex = faceMesh.sharedMesh.GetBlendShapeIndex("Smile");
        }
    }

    [ContextMenu("Auto-Fit Collider Now")]
    public void FitColliderToMesh()
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        if (controller == null) return;

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers == null || renderers.Length == 0) return;

        Bounds worldBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            worldBounds.Encapsulate(renderers[i].bounds);
        }

        Vector3 lossy = transform.lossyScale;
        float scaleY = Mathf.Max(0.001f, Mathf.Abs(lossy.y));
        float scaleXZ = Mathf.Max(0.001f, Mathf.Max(Mathf.Abs(lossy.x), Mathf.Abs(lossy.z)));

        controller.center = transform.InverseTransformPoint(worldBounds.center) + Vector3.up * (controller.skinWidth + 0.02f);
        controller.height = Mathf.Max(0.2f, worldBounds.size.y / scaleY);
        controller.radius = Mathf.Max(0.1f, Mathf.Min(worldBounds.extents.x, worldBounds.extents.z) / scaleXZ);
        controller.stepOffset = Mathf.Min(0.3f, controller.height * 0.25f);
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        // If the Heritage Lore Codex modal is open, pause movement so A/D switch lore tabs
        if (HeritageLoreManager.Instance != null && HeritageLoreManager.Instance.isCodexOpen)
        {
            velocity.y = 0f;
            PlayAnim("idle", 0.2f);
            UpdateFacialExpressions();
            return;
        }

        float h = 0f;
        float v = 0f;
        bool sprint = false;
        bool jump = false;
        bool wavePressed = false;
        bool tiltPressed = false;
        bool smileToggled = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) v += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) v -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) h += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) h -= 1f;
            sprint = Keyboard.current.leftShiftKey.isPressed;
            jump = Keyboard.current.spaceKey.wasPressedThisFrame;
            wavePressed = Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.gKey.wasPressedThisFrame;
            tiltPressed = Keyboard.current.qKey.wasPressedThisFrame || Keyboard.current.digit2Key.wasPressedThisFrame;
            smileToggled = Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.digit3Key.wasPressedThisFrame;
        }
#else
        h = Input.GetAxisRaw("Horizontal");
        v = Input.GetAxisRaw("Vertical");
        sprint = Input.GetKey(KeyCode.LeftShift);
        jump = Input.GetKeyDown(KeyCode.Space);
        wavePressed = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.G);
        tiltPressed = Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Alpha2);
        smileToggled = Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Alpha3);
#endif

        if (smileToggled)
        {
            smiling = !smiling;
        }

        if (wavePressed)
        {
            TriggerNewariGreeting();
        }
        else if (tiltPressed)
        {
            actionTimer = (headTiltClip != null) ? headTiltClip.length : 1.6f;
            PlayAnim("head_tilt", 0.15f, true);
        }

        if (speechBubbleTimer > 0f)
        {
            speechBubbleTimer -= Time.deltaTime;
        }

        Vector3 inputDir = new Vector3(h, 0f, v).normalized;
        bool isMoving = inputDir.magnitude >= 0.1f;

        Vector3 moveDelta = Vector3.zero;

        if (isMoving)
        {
            actionTimer = 0f;

            Vector3 camForward = cameraTransform ? cameraTransform.forward : Vector3.forward;
            Vector3 camRight = cameraTransform ? cameraTransform.right : Vector3.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 targetMoveDir = (camForward * inputDir.z + camRight * inputDir.x).normalized;

            Quaternion targetRotation = Quaternion.LookRotation(targetMoveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

            float speed = sprint ? sprintSpeed : walkSpeed;
            moveDelta = targetMoveDir * (speed * Time.deltaTime);
        }

        if (jump && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpAnimTimer = (jumpClip != null) ? Mathf.Min(jumpClip.length, 0.9f) : 0.75f;
            actionTimer = 0f;
            PlayAnim("jump", 0.1f, true);
            isGrounded = false;
        }

        if (!isGrounded || velocity.y > 0f || transform.position.y > floorY + 0.001f)
        {
            velocity.y += gravity * Time.deltaTime;
            float dy = velocity.y * Time.deltaTime;

            if (transform.position.y + dy <= floorY)
            {
                dy = floorY - transform.position.y;
                velocity.y = 0f;
                isGrounded = true;
            }
            moveDelta.y = dy;
        }
        else
        {
            velocity.y = 0f;
            isGrounded = true;
        }

        if (moveDelta.sqrMagnitude > 0.000001f)
        {
            controller.Move(moveDelta);
        }

        if (jumpAnimTimer > 0f)
        {
            jumpAnimTimer -= Time.deltaTime;
        }
        else if (actionTimer > 0f)
        {
            actionTimer -= Time.deltaTime;
        }
        else
        {
            if (isMoving)
            {
                PlayAnim(sprint ? "run" : "walk", 0.15f);
            }
            else
            {
                PlayAnim("idle", 0.2f);
            }
        }

        UpdateFacialExpressions();
    }

    private void UpdateFacialExpressions()
    {
        if (faceMesh == null) return;

        if (blinkIndex >= 0)
        {
            blinkTimer -= Time.deltaTime;
            if (blinkTimer <= 0f)
            {
                float phase = -blinkTimer / 0.18f;
                if (phase < 0.5f)
                {
                    currentBlinkWeight = Mathf.Lerp(0f, 100f, phase * 2f);
                }
                else if (phase < 1.0f)
                {
                    currentBlinkWeight = Mathf.Lerp(100f, 0f, (phase - 0.5f) * 2f);
                }
                else
                {
                    currentBlinkWeight = 0f;
                    blinkTimer = Random.Range(2.5f, 5.0f);
                }
            }
            faceMesh.SetBlendShapeWeight(blinkIndex, currentBlinkWeight);
        }

        if (smileIndex >= 0)
        {
            bool shouldSmile = smiling || (actionTimer > 0f) || (jumpAnimTimer > 0f) || (speechBubbleTimer > 0f);
            float targetSmile = shouldSmile ? 100f : 0f;
            currentSmileWeight = Mathf.MoveTowards(currentSmileWeight, targetSmile, 300f * Time.deltaTime);
            faceMesh.SetBlendShapeWeight(smileIndex, currentSmileWeight);
        }
    }

    void OnGUI()
    {
        if (!Application.isPlaying) return;

        if (showControlsOnScreen)
        {
            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.fontSize = 13;
            style.alignment = TextAnchor.MiddleLeft;
            style.normal.textColor = Color.white;
            style.padding = new RectOffset(10, 10, 8, 8);

            string smileState = smiling ? "ON" : "OFF";
            string info = "Chibi Controls:\n" +
                          "- W, A, S, D : Walk   |   Left Shift : Run\n" +
                          "- Space : Jump        |   Scroll / (+ / -) : Zoom In & Out\n" +
                          "- Right-Click + Move  : Orbit 360° / Look Up at Sky\n" +
                          "- E / F : Inspect Lore / Greet in Newari\n" +
                          "- Q : Cute Head Tilt  |   F : Toggle Smile [" + smileState + "]";

            GUI.Box(new Rect(15, 15, 430, 115), info, style);
        }

        // Draw Floating Speech Bubble above ChibiGirl's head when speaking Newari!
        if (speechBubbleTimer > 0f && Camera.main != null)
        {
            Vector3 headWorldPos = transform.position + Vector3.up * 1.35f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(headWorldPos);

            if (screenPos.z > 0f)
            {
                float guiY = Screen.height - screenPos.y;
                float boxWidth = 380f;
                float boxHeight = 64f;
                Rect bubbleRect = new Rect(screenPos.x - boxWidth * 0.5f, guiY - boxHeight - 15f, boxWidth, boxHeight);

                GUIStyle bubbleStyle = new GUIStyle(GUI.skin.box);
                bubbleStyle.fontSize = 14;
                bubbleStyle.fontStyle = FontStyle.Bold;
                bubbleStyle.alignment = TextAnchor.MiddleCenter;
                bubbleStyle.wordWrap = true;
                bubbleStyle.normal.textColor = new Color(1f, 0.95f, 0.75f);
                bubbleStyle.padding = new RectOffset(10, 10, 8, 8);

                string speechText = activeSpeechNewari + "\n" + activeSpeechEnglish;
                GUI.Box(bubbleRect, speechText, bubbleStyle);
            }
        }
    }

    void OnDrawGizmos()
    {
        if (!showGreenColliderOutline) return;
        if (controller == null) controller = GetComponent<CharacterController>();
        if (controller == null) return;

        Gizmos.color = Color.green;
        Vector3 worldCenter = transform.TransformPoint(controller.center);
        Vector3 lossy = transform.lossyScale;
        float r = controller.radius * Mathf.Max(Mathf.Abs(lossy.x), Mathf.Abs(lossy.z));
        float h = controller.height * Mathf.Abs(lossy.y);

        Gizmos.DrawWireCube(worldCenter, new Vector3(r * 2f, h, r * 2f));
        Gizmos.DrawWireSphere(worldCenter + Vector3.up * Mathf.Max(0f, h * 0.5f - r), r);
        Gizmos.DrawWireSphere(worldCenter - Vector3.up * Mathf.Max(0f, h * 0.5f - r), r);
    }
}