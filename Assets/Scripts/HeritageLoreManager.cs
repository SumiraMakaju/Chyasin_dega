using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
#if UNITY_EDITOR
using UnityEditor;
#endif

public class HeritageLoreManager : MonoBehaviour
{
    public static HeritageLoreManager Instance { get; private set; }

    [System.Serializable]
    public class LoreEntry
    {
        public string id;
        public string title;
        public string devanagariTitle;
        public string categoryTag;
        public string subtitle;
        public string fastFacts;
        [TextArea(4, 10)]
        public string[] paragraphs;
        public Vector3 totemPosition;
        public Color themeColor = new Color(0.95f, 0.78f, 0.35f);
        public bool isDiscovered = false;
    }

    [Header("Lore Database")]
    public List<LoreEntry> loreEntries = new List<LoreEntry>();

    [Header("Gamification & State")]
    public int activeCardIndex = -1; // -1 = closed, 0..2 = specific single card showing
    public bool isCardOpen = false;
    public int totalDiscoveredCount = 0;
    public AudioClip discoveryChime;

    [Header("Proximity Settings")]
    public float interactionDistance = 2.8f;
    public Transform playerTransform;

    // Discovery Totem GameObjects
    private List<GameObject> spawnedTotems = new List<GameObject>();
    private List<Transform> spinningGems = new List<Transform>();
    private List<Light> totemLights = new List<Light>();
    private int nearestTopicIndex = -1;

    // Audio
    private AudioSource audioSource;

    // Toast Notification Banner
    private string toastMessage = "";
    private float toastTimer = 0f;

    // Procedural Temple-Run Style Textures
    private Texture2D stoneTabletTex;
    private Texture2D goldHeaderBannerTex;
    private Texture2D innerParchmentTex;
    private Texture2D goldBorderTex;
    private Texture2D goldBtnNormalTex;
    private Texture2D goldBtnHoverTex;
    private Texture2D gemBadgeTex;
    private Texture2D hudBgTex;
    private Texture2D promptBgTex;

    // GUI Styles
    private GUIStyle headerStyle;
    private GUIStyle subHeaderStyle;
    private GUIStyle bodyStyle;
    private GUIStyle factsStyle;
    private GUIStyle promptStyle;
    private GUIStyle toastStyle;
    private GUIStyle templeBtnStyle;
    private GUIStyle categoryTagStyle;
    private bool stylesInitialized = false;

    // Convenience property for controller
    public bool isCodexOpen => isCardOpen;

    void Awake()
    {
        Instance = this;
        InitDefaultLore();
    }

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;

        if (playerTransform == null)
        {
            GameObject chibi = GameObject.Find("ChibiGirl");
            if (chibi != null) playerTransform = chibi.transform;
        }

        if (discoveryChime == null)
        {
            discoveryChime = Resources.Load<AudioClip>("discovery_chime");
#if UNITY_EDITOR
            if (discoveryChime == null)
            {
                discoveryChime = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Newari_Girl/Audio/discovery_chime.wav");
            }
#endif
        }

        // Always apply optimized coordinates outside the monument plinth
        ApplyTotemCoordinates();
        SpawnDiscoveryTotems();
    }

    private void ApplyTotemCoordinates()
    {
        // Temple center is around (X: 0.39, Z: 1.92). Plinth extends ~4m.
        // We place the 3 totems ~6.5m away in 3 wide, clear directions outside the plinth:
        // 1. South / Front Lion Plaza: (0.4, 0, -4.6)
        // 2. West / Left Flank Plaza: (-5.8, 0, 1.9)
        // 3. East / Right Flank Plaza: (6.6, 0, 1.9)
        if (loreEntries != null && loreEntries.Count >= 3)
        {
            loreEntries[0].totemPosition = new Vector3(0.4f, 0f, -4.6f);
            loreEntries[1].totemPosition = new Vector3(-5.8f, 0f, 1.9f);
            loreEntries[2].totemPosition = new Vector3(6.6f, 0f, 1.9f);
        }
    }

    private void InitDefaultLore()
    {
        loreEntries = new List<LoreEntry>
        {
            // Topic 0: Chyasingh Dega Overview (South / Front Lion Entrance)
            new LoreEntry
            {
                id = "chyasin_dega_overview",
                title = "CHYASINGH DEGA",
                devanagariTitle = "च्यासिं देगः (च्यसिंद्य:)",
                categoryTag = "✦ SACRED OCTAGONAL SHRINE ✦",
                subtitle = "The Octagonal Krishna Temple of Patan Durbar Square",
                fastFacts = "• Consecrated: 1723 AD (Nepal Samvat 843) | Malla Dynasty\n• Royal Patron: Queen Riddhilaxmi (Widow of King Yoganarendra Malla)\n• Deity: Lord Krishna | Architectural Style: Octagonal Shikhar-Pavilion",
                paragraphs = new string[]
                {
                    "Standing majestically in Patan Durbar Square, Chyasingh Dega is an architectural anomaly among the predominantly rectangular temples of the Kathmandu Valley. In Nepal Bhasa (Newari), 'Chyasa' translates to eight and 'Lin' means corner or angle — literally giving it the name 'The Eight-Cornered Temple'.",
                    "Commissioned in 1723 AD by Queen Riddhilaxmi in loving memory of her late husband King Yoganarendra Malla, the shrine stands as an enduring symbol of devotion, resilience, and sacred Malla geometry.",
                    "Unlike enclosed traditional sanctums, Chyasingh Dega was deliberately constructed as an open pavilion (Chhatri style). This allowed pilgrims to perform sacred clockwise circumambulation (Pradakshina) while viewing Lord Krishna and Radha from all eight cardinal directions."
                },
                totemPosition = new Vector3(0.4f, 0f, -4.6f),
                themeColor = new Color(1.0f, 0.82f, 0.28f) // Radiant Golden Amber
            },

            // Topic 1: Temple Architecture & 3DGS Twin (West Flank)
            new LoreEntry
            {
                id = "architecture_and_3dgs",
                title = "TEMPLE ARCHITECTURE & 3DGS",
                devanagariTitle = "वास्तुशिल्प, इतिहास र डिजिटल रुप",
                categoryTag = "✦ RESILIENCE & DIGITAL PRESERVATION ✦",
                subtitle = "Three Centuries of Survival & Real-Time Gaussian Splatting",
                fastFacts = "• Base: Stepped octagonal grey limestone plinth (Dyo Chhen)\n• Columns: 8 stone & timber pillars supporting copper tiered roof\n• Digital Twin: 1,120+ calibrated views | 1,008,457 3D Gaussians",
                paragraphs = new string[]
                {
                    "Chyasingh Dega rests on a stepped octagonal limestone base. Two stone guardian lions and a kneeling Garuda watch over the southern staircase. Eight intricately carved stone columns support an ornate timber entablature and an octagonal shikhara spire crowned with a gilded kalasha finial.",
                    "The temple carries a legendary story of survival. Damaged in the 1934 earthquake, it tragically collapsed entirely to its plinth during the 2015 Gorkha earthquake. Between 2016 and 2020, master Newar stonecarvers (Silpakar guild) and the Kathmandu Valley Preservation Trust (KVPT) reconstructed the monument stone-by-stone using traditional lime-surkhi mortar and historic joint craft.",
                    "The model before you is an ultra-high fidelity 3D Gaussian Splatting (3DGS) digital twin created at Kathmandu University (KU). Trained from 1,120 high-res camera angles (handheld ground + rooftop views), over one million radiance splats render every chisel groove and weathered surface in real-time right here in Unity 6!"
                },
                totemPosition = new Vector3(-5.8f, 0f, 1.9f),
                themeColor = new Color(0.35f, 0.85f, 1.0f) // Celestial Cyan Blue
            },

            // Topic 2: Living Newari Culture & Haku Patasi (East Flank)
            new LoreEntry
            {
                id = "living_newari_heritage",
                title = "LIVING NEWARI HERITAGE",
                devanagariTitle = "नेवा: तजिलजि व हाकुपतासि",
                categoryTag = "✦ PATAN INDIGENOUS CULTURE ✦",
                subtitle = "Traditional Attire, Guild Craftsmanship & Guthi Customs",
                fastFacts = "• Attire: Iconic Haku Patasi (Black Cotton & Crimson Red Border)\n• Ancient City: Yala (City of Fine Arts / Lalitpur)\n• Social Structure: Guthi cooperatives & master artisan guilds",
                paragraphs = new string[]
                {
                    "Your Chibi companion wears the iconic Haku Patasi (हाकुपतासि), the traditional attire of Newar women. 'Haku' means black and 'Patasi' is the pleated sari. Handwoven from pure cotton, it features a bold crimson border (Tapa Lan), a wrap blouse (Bhōn Lāñ), and a protective waist sash (Jani) wrapped tightly for support during festivals and dances.",
                    "Patan (Yala) is celebrated as the historic heart of Newar craftsmanship. For centuries, Shakya and Tamrakar bronze casters, Silpakar woodcarvers, and Awale potters shaped the courtyards (Bahals), temples, and hitis (stone water spouts) of the Kathmandu Valley.",
                    "This vibrant heritage lives on through the Guthi system — ancestral socio-religious institutions that organize communal feasts (Bhoye), maintain sacred monuments, and ensure ancient craftsmanship is handed down unbroken through generations."
                },
                totemPosition = new Vector3(6.6f, 0f, 1.9f),
                themeColor = new Color(1.0f, 0.38f, 0.48f) // Crimson Rose Red
            }
        };
    }

    private void SpawnDiscoveryTotems()
    {
        foreach (var t in spawnedTotems)
        {
            if (t != null) Destroy(t);
        }
        spawnedTotems.Clear();
        spinningGems.Clear();
        totemLights.Clear();

        float groundY = 0f;
        GameObject pavement = GameObject.Find("Pavement");
        if (pavement != null) groundY = pavement.transform.position.y;

        for (int i = 0; i < loreEntries.Count; i++)
        {
            LoreEntry entry = loreEntries[i];
            Vector3 pos = entry.totemPosition;
            pos.y = groundY;

            GameObject totemRoot = new GameObject($"Heritage_Totem_{i + 1}_{entry.id}");
            totemRoot.transform.position = pos;

            // 1. Temple Run Style Tiered Stone Pedestal
            GameObject baseLower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseLower.name = "Stone_Pedestal_Lower";
            baseLower.transform.SetParent(totemRoot.transform, false);
            baseLower.transform.localPosition = new Vector3(0, 0.12f, 0);
            baseLower.transform.localScale = new Vector3(0.95f, 0.12f, 0.95f);

            GameObject baseUpper = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseUpper.name = "Stone_Pedestal_Upper";
            baseUpper.transform.SetParent(totemRoot.transform, false);
            baseUpper.transform.localPosition = new Vector3(0, 0.32f, 0);
            baseUpper.transform.localScale = new Vector3(0.70f, 0.12f, 0.70f);

            Material stoneMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            stoneMat.color = new Color(0.26f, 0.23f, 0.21f); // Aged Patan dark stone
            stoneMat.name = "M_TempleRunStone";
            baseLower.GetComponent<Renderer>().sharedMaterial = stoneMat;
            baseUpper.GetComponent<Renderer>().sharedMaterial = stoneMat;

            // 2. Floating Ancient Relic Gem / Crystal Cube
            GameObject gem = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gem.name = "Relic_Crystal";
            gem.transform.SetParent(totemRoot.transform, false);
            gem.transform.localPosition = new Vector3(0, 0.85f, 0);
            gem.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            gem.transform.localScale = new Vector3(0.38f, 0.38f, 0.38f);

            Collider gemCol = gem.GetComponent<Collider>();
            if (gemCol != null) Destroy(gemCol);

            Material gemMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            gemMat.color = entry.themeColor;
            if (gemMat.HasProperty("_EmissionColor"))
            {
                gemMat.EnableKeyword("_EMISSION");
                gemMat.SetColor("_EmissionColor", entry.themeColor * 2.2f);
            }
            gem.GetComponent<Renderer>().sharedMaterial = gemMat;

            // 3. Warm Atmospheric Light
            GameObject lightObj = new GameObject("Relic_PointLight");
            lightObj.transform.SetParent(totemRoot.transform, false);
            lightObj.transform.localPosition = new Vector3(0, 0.95f, 0);
            Light pLight = lightObj.AddComponent<Light>();
            pLight.type = LightType.Point;
            pLight.color = entry.themeColor;
            pLight.range = 3.6f;
            pLight.intensity = 2.4f;

            spawnedTotems.Add(totemRoot);
            spinningGems.Add(gem.transform);
            totemLights.Add(pLight);
        }
    }

    void Update()
    {
        if (playerTransform == null)
        {
            GameObject chibi = GameObject.Find("ChibiGirl");
            if (chibi != null) playerTransform = chibi.transform;
            if (playerTransform == null) return;
        }

        // Animate floating gems (spin and gentle bob)
        float bob = Mathf.Sin(Time.time * 2.8f) * 0.06f;
        for (int i = 0; i < spinningGems.Count; i++)
        {
            if (spinningGems[i] != null)
            {
                spinningGems[i].Rotate(Vector3.up, 70f * Time.deltaTime, Space.World);
                spinningGems[i].localPosition = new Vector3(0, 0.85f + bob, 0);
            }
        }

        if (toastTimer > 0f)
        {
            toastTimer -= Time.deltaTime;
        }

        // Proximity detection
        nearestTopicIndex = -1;
        float closestDistSq = interactionDistance * interactionDistance;
        Vector3 playerPos = playerTransform.position;

        for (int i = 0; i < loreEntries.Count; i++)
        {
            Vector3 totemPos = loreEntries[i].totemPosition;
            totemPos.y = playerPos.y;
            float distSq = (playerPos - totemPos).sqrMagnitude;
            if (distSq <= closestDistSq)
            {
                closestDistSq = distSq;
                nearestTopicIndex = i;
            }
        }

        // Keyboard controls
        bool interactPressed = false;
        bool closePressed = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            interactPressed = Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame;
            closePressed = Keyboard.current.escapeKey.wasPressedThisFrame;
        }
#else
        interactPressed = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space);
        closePressed = Input.GetKeyDown(KeyCode.Escape);
#endif

        if (isCardOpen)
        {
            if (closePressed || interactPressed)
            {
                CloseCard();
            }
        }
        else
        {
            if (interactPressed && nearestTopicIndex >= 0)
            {
                OpenSpecificCard(nearestTopicIndex);
            }
        }
    }

    public void OpenSpecificCard(int index)
    {
        if (index < 0 || index >= loreEntries.Count) return;

        activeCardIndex = index;
        isCardOpen = true;

        LoreEntry entry = loreEntries[index];

        if (!entry.isDiscovered)
        {
            entry.isDiscovered = true;
            totalDiscoveredCount++;

            if (discoveryChime != null && audioSource != null)
            {
                audioSource.PlayOneShot(discoveryChime, 0.95f);
            }

            ShowToast($"★ DISCOVERED: {entry.title}! ({totalDiscoveredCount}/3)");

            // Turn gem and light into radiant emerald green
            if (index < spinningGems.Count && spinningGems[index] != null)
            {
                Renderer r = spinningGems[index].GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null)
                {
                    Color greenColor = new Color(0.2f, 0.98f, 0.65f);
                    r.sharedMaterial.color = greenColor;
                    if (r.sharedMaterial.HasProperty("_EmissionColor"))
                    {
                        r.sharedMaterial.SetColor("_EmissionColor", greenColor * 2.5f);
                    }
                }
            }
            if (index < totemLights.Count && totemLights[index] != null)
            {
                totemLights[index].color = new Color(0.2f, 0.98f, 0.65f);
            }
        }
    }

    public void CloseCard()
    {
        isCardOpen = false;
        activeCardIndex = -1;
    }

    public void ShowToast(string message, float duration = 3.5f)
    {
        toastMessage = message;
        toastTimer = duration;
    }

    private void InitStyles()
    {
        if (stylesInitialized) return;

        // Procedural Temple Run Textures with 3D Bevels & Inscriptions
        stoneTabletTex = MakeBeveledTex(32, 32, new Color(0.13f, 0.11f, 0.10f, 0.97f), new Color(0.42f, 0.34f, 0.22f, 1f), 3);
        goldHeaderBannerTex = MakeBeveledTex(32, 32, new Color(0.58f, 0.42f, 0.12f, 1f), new Color(0.92f, 0.78f, 0.32f, 1f), 2);
        innerParchmentTex = MakeBeveledTex(32, 32, new Color(0.18f, 0.14f, 0.12f, 0.95f), new Color(0.32f, 0.26f, 0.18f, 1f), 1);
        goldBorderTex = MakeSolidTex(2, 2, new Color(0.95f, 0.78f, 0.32f, 1.0f));
        goldBtnNormalTex = MakeBeveledTex(32, 32, new Color(0.72f, 0.50f, 0.14f, 1f), new Color(1.0f, 0.88f, 0.42f, 1f), 3);
        goldBtnHoverTex = MakeBeveledTex(32, 32, new Color(0.88f, 0.62f, 0.18f, 1f), new Color(1.0f, 0.95f, 0.60f, 1f), 3);
        gemBadgeTex = MakeSolidTex(2, 2, new Color(0.88f, 0.20f, 0.25f, 1f));
        hudBgTex = MakeBeveledTex(32, 32, new Color(0.12f, 0.10f, 0.09f, 0.92f), new Color(0.55f, 0.42f, 0.18f, 1f), 2);
        promptBgTex = MakeBeveledTex(32, 32, new Color(0.50f, 0.35f, 0.10f, 0.95f), new Color(0.98f, 0.85f, 0.38f, 1f), 2);

        headerStyle = new GUIStyle
        {
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        headerStyle.normal.textColor = new Color(1.0f, 0.95f, 0.75f);

        categoryTagStyle = new GUIStyle
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        categoryTagStyle.normal.textColor = new Color(1.0f, 0.82f, 0.30f);

        subHeaderStyle = new GUIStyle
        {
            fontSize = 13,
            fontStyle = FontStyle.Italic,
            alignment = TextAnchor.MiddleCenter
        };
        subHeaderStyle.normal.textColor = new Color(0.90f, 0.82f, 0.70f);

        bodyStyle = new GUIStyle
        {
            fontSize = 13,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft
        };
        bodyStyle.normal.textColor = new Color(0.94f, 0.92f, 0.88f);

        factsStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 12,
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(14, 14, 10, 10)
        };
        factsStyle.normal.background = innerParchmentTex;
        factsStyle.normal.textColor = new Color(1.0f, 0.92f, 0.68f);

        promptStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        promptStyle.normal.background = promptBgTex;
        promptStyle.normal.textColor = new Color(1f, 0.98f, 0.70f);

        toastStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        toastStyle.normal.background = goldHeaderBannerTex;
        toastStyle.normal.textColor = new Color(1f, 0.98f, 0.80f);

        templeBtnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        templeBtnStyle.normal.background = goldBtnNormalTex;
        templeBtnStyle.normal.textColor = new Color(0.12f, 0.08f, 0.04f);
        templeBtnStyle.hover.background = goldBtnHoverTex;
        templeBtnStyle.hover.textColor = new Color(0.12f, 0.08f, 0.04f);

        stylesInitialized = true;
    }

    private Texture2D MakeSolidTex(int width, int height, Color col)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; ++i) pix[i] = col;
        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }

    private Texture2D MakeBeveledTex(int width, int height, Color fill, Color border, int borderWidth)
    {
        Color[] pix = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool isBorder = (x < borderWidth || x >= width - borderWidth || y < borderWidth || y >= height - borderWidth);
                if (isBorder)
                {
                    // Light highlight on top/left, dark shadow on bottom/right
                    if (y >= height - borderWidth || x < borderWidth)
                        pix[y * width + x] = border * 1.15f;
                    else
                        pix[y * width + x] = border * 0.75f;
                }
                else
                {
                    pix[y * width + x] = fill;
                }
            }
        }
        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }

    void OnDestroy()
    {
        if (stoneTabletTex != null) Destroy(stoneTabletTex);
        if (goldHeaderBannerTex != null) Destroy(goldHeaderBannerTex);
        if (innerParchmentTex != null) Destroy(innerParchmentTex);
        if (goldBorderTex != null) Destroy(goldBorderTex);
        if (goldBtnNormalTex != null) Destroy(goldBtnNormalTex);
        if (goldBtnHoverTex != null) Destroy(goldBtnHoverTex);
        if (gemBadgeTex != null) Destroy(gemBadgeTex);
        if (hudBgTex != null) Destroy(hudBgTex);
        if (promptBgTex != null) Destroy(promptBgTex);
    }

    void OnGUI()
    {
        InitStyles();

        // 1. Top-Right Temple Run Style Relic HUD
        DrawRelicHUD();

        // 2. Proximity Prompt when near a specific cube
        if (!isCardOpen && nearestTopicIndex >= 0 && nearestTopicIndex < loreEntries.Count)
        {
            DrawProximityPrompt(nearestTopicIndex);
        }

        // 3. Discovery Toast Banner
        if (toastTimer > 0f)
        {
            DrawToastNotification();
        }

        // 4. Standalone Temple Run Relic Card (ONLY that one specific card shows up!)
        if (isCardOpen && activeCardIndex >= 0 && activeCardIndex < loreEntries.Count)
        {
            DrawTempleRunCard(activeCardIndex);
        }
    }

    private void DrawRelicHUD()
    {
        float hudWidth = 240f;
        float hudHeight = 58f;
        Rect hudRect = new Rect(Screen.width - hudWidth - 20f, 18f, hudWidth, hudHeight);

        GUI.DrawTexture(hudRect, hudBgTex);
        DrawGoldBorder(hudRect, 2f);

        GUIStyle titleStyle = new GUIStyle
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft
        };
        titleStyle.normal.textColor = new Color(1.0f, 0.85f, 0.35f);

        GUIStyle counterStyle = new GUIStyle
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft
        };
        counterStyle.normal.textColor = Color.white;

        GUILayout.BeginArea(new Rect(hudRect.x + 14, hudRect.y + 8, hudWidth - 28, hudHeight - 16));
        GUILayout.Label("🏺 PATAN SHRINE RELICS", titleStyle);

        string badges = "";
        for (int i = 0; i < loreEntries.Count; i++)
        {
            badges += loreEntries[i].isDiscovered ? " ◆" : " ◇";
        }
        GUILayout.Label($"Discovered: {totalDiscoveredCount} / {loreEntries.Count}  {badges}", counterStyle);
        GUILayout.EndArea();
    }

    private void DrawProximityPrompt(int topicIdx)
    {
        LoreEntry entry = loreEntries[topicIdx];
        float promptW = 420f;
        float promptH = 54f;
        Rect promptRect = new Rect((Screen.width - promptW) * 0.5f, Screen.height - 115f, promptW, promptH);

        GUI.DrawTexture(promptRect, promptBgTex);
        DrawGoldBorder(promptRect, 2.5f);

        string action = entry.isDiscovered ? "READ AGAIN" : "DISCOVER NEW RELIC";
        string text = $"[ E or F ] {action}: {entry.title}";
        GUI.Label(promptRect, text, promptStyle);
    }

    private void DrawToastNotification()
    {
        float toastW = 480f;
        float toastH = 48f;
        Rect toastRect = new Rect((Screen.width - toastW) * 0.5f, 25f, toastW, toastH);

        GUI.DrawTexture(toastRect, goldHeaderBannerTex);
        DrawGoldBorder(toastRect, 2.5f);
        GUI.Label(toastRect, toastMessage, toastStyle);
    }

    // Displays ONLY the ONE specific card corresponding to the interacted cube
    private void DrawTempleRunCard(int index)
    {
        LoreEntry entry = loreEntries[index];

        // Dim background
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), MakeSolidTex(2, 2, new Color(0, 0, 0, 0.65f)));

        float cardW = Mathf.Min(680f, Screen.width - 40f);
        float cardH = Mathf.Min(560f, Screen.height - 50f);
        Rect cardRect = new Rect((Screen.width - cardW) * 0.5f, (Screen.height - cardH) * 0.5f, cardW, cardH);

        // 1. Carved Ancient Stone Tablet Frame
        GUI.DrawTexture(cardRect, stoneTabletTex);
        DrawGoldBorder(cardRect, 3.5f);

        // 2. Embossed Golden Header Ribbon
        float headerH = 75f;
        Rect headerRect = new Rect(cardRect.x + 10, cardRect.y + 10, cardW - 20, headerH);
        GUI.DrawTexture(headerRect, goldHeaderBannerTex);
        DrawGoldBorder(headerRect, 2f);

        GUILayout.BeginArea(new Rect(headerRect.x + 10, headerRect.y + 8, headerRect.width - 20, headerRect.height - 16));
        GUILayout.Label(entry.categoryTag, categoryTagStyle);
        GUILayout.Label(entry.devanagariTitle, headerStyle);
        GUILayout.EndArea();

        // 3. Subtitle & Content Inscription Area
        float contentTop = cardRect.y + headerH + 18f;
        float contentH = cardH - headerH - 85f;
        GUILayout.BeginArea(new Rect(cardRect.x + 24, contentTop, cardW - 48, contentH));

        GUILayout.Label(entry.subtitle, subHeaderStyle);
        GUILayout.Space(8);

        // Inscription Plaque with Fast Facts
        GUILayout.Label(entry.fastFacts, factsStyle);
        GUILayout.Space(10);

        // Lore Story Paragraphs
        foreach (string para in entry.paragraphs)
        {
            GUILayout.Label(para, bodyStyle);
            GUILayout.Space(6);
        }

        GUILayout.EndArea();

        // 4. Temple Run Chunky Golden 3D Action Button
        float btnW = 280f;
        float btnH = 46f;
        Rect btnRect = new Rect((Screen.width - btnW) * 0.5f, cardRect.y + cardH - btnH - 18f, btnW, btnH);

        if (GUI.Button(btnRect, "✓ CONTINUE EXPLORING (E)", templeBtnStyle))
        {
            CloseCard();
        }
    }

    private void DrawGoldBorder(Rect rect, float thickness)
    {
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), goldBorderTex);
        GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), goldBorderTex);
        GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), goldBorderTex);
        GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), goldBorderTex);
    }
}
