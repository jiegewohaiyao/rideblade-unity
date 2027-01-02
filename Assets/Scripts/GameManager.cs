using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    const int ST_WORLD = 0, ST_BATTLE = 1;
    int state = ST_WORLD;

    // ===== 世界数据 =====
    int gold = 300, renown = 0, day = 1;
    int farmers = 4, infantry = 1, knights = 0;
    int weaponLv = 1, armorLv = 1, horseLv = 1;
    float dayTimer = 0f;
    float px = 1150f, pz = 900f;
    float worldYaw = 0f, worldAnim = 0f;
    string message = "摇杆移动 · 拖动屏幕转视角 · 靠近城镇可进入";
    float messageTimer = 8f;

    class Settlement { public string name; public float x, z; public int type; public int pool, cost; public int garrison; public bool owned; }
    class Party { public string name; public float x, z, dir, think, speed; public int strength, kind; public RiderView rv; }
    class Unit
    {
        public float x, z, yaw, hp, maxHp, speed, damage;
        public int team, kind;
        public bool mounted, shield, isPlayer, dead, counted, fleeing;
        public float atkCd, swing, anim, deadT;
        public RiderView view;
    }

    readonly List<Settlement> settlements = new List<Settlement>();
    readonly List<Party> parties = new List<Party>();
    readonly List<Unit> units = new List<Unit>();

    Transform worldRoot, battleRoot;
    RiderView playerRv;
    Party battleParty;
    Unit player;
    int battleStrength = 4, startA = 1, startB = 1;
    bool battleFinished = false, won = false;
    float endTimer = 0f;

    Camera cam;
    Light sun;

    // ===== 输入 =====
    float camYaw = 0f;
    float camPitch = 30f;
    float lastViewY;
    float joyX = 0f, joyY = 0f;
    int joyFinger = -1, viewFinger = -1;
    float lastViewX;

    // ===== UI =====
    float S = 1f, UW = 1280f;
    Texture2D white, disc, grass;
    readonly List<Btn> btns = new List<Btn>();
    struct Btn { public Rect r; public string text; public System.Action act; public bool active; }
    GUIStyle stLeft, stCenter, stRight, stSmall, stBig;
    bool uiReady = false;
    bool blocking = false;
    bool menuOpen = false;
    Settlement selected, nearSettlement;
    string menuMsg = "";
    int order = 0;
    int captives = 0, cargo = 0;
    int questState = 0, questKills = 0, questTarget = 3;
    float arrowCd = 0f;
    class Arrow { public float x, z, dx, dz, dist, dmg; public int team; public Transform view; }
    Settlement siegeTarget;
    readonly List<Arrow> arrows = new List<Arrow>();
    Texture2D texStone, texWood, texRoof;

    // ====================== 启动 ======================

    void Start()
    {
        Application.targetFrameRate = 60;
        QualitySettings.shadowDistance = 70f;
        QualitySettings.shadows = ShadowQuality.All;

        cam = Camera.main;
        if (cam == null)
        {
            GameObject cg = new GameObject("MainCamera");
            cg.tag = "MainCamera";
            cam = cg.AddComponent<Camera>();
            cg.AddComponent<AudioListener>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.68f, 0.92f);
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 900f;

        GameObject lg = new GameObject("Sun");
        sun = lg.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.15f;
        sun.color = new Color(1f, 0.96f, 0.88f);
        sun.shadows = LightShadows.Soft;
        lg.transform.rotation = Quaternion.Euler(48f, -30f, 0f);

        Material sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunSize", 0.045f);
        sky.SetFloat("_AtmosphereThickness", 1.15f);
        sky.SetFloat("_Exposure", 1.15f);
        sky.SetColor("_SkyTint", new Color(0.50f, 0.56f, 0.72f));
        sky.SetColor("_GroundColor", new Color(0.40f, 0.44f, 0.42f));
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.85f);
        RenderSettings.ambientEquatorColor = new Color(0.45f, 0.47f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.25f, 0.26f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0030f;
        RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.92f);
        cam.clearFlags = CameraClearFlags.Skybox;
        QualitySettings.antiAliasing = 4;

        MakeTextures();
        SetupData();
        BuildWorld();
        UpdateCam(0f);
        DynamicGI.UpdateEnvironment();
    }

    void MakeTextures()
    {
        white = new Texture2D(1, 1);
        white.SetPixel(0, 0, Color.white);
        white.Apply();

        disc = new Texture2D(64, 64);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dx = x - 31.5f, dy = y - 31.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((30f - d) / 2f);
                disc.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        disc.Apply();

        grass = new Texture2D(64, 64);
        System.Random r = new System.Random(7);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float n = (float)r.NextDouble();
                float n2 = (float)r.NextDouble();
                grass.SetPixel(x, y, new Color(0.27f + n * 0.10f, 0.45f + n * 0.13f, 0.21f + n2 * 0.06f));
            }
        }
        grass.Apply();
        grass.wrapMode = TextureWrapMode.Repeat;

        texStone = new Texture2D(64, 64);
        texWood = new Texture2D(64, 64);
        texRoof = new Texture2D(64, 64);
        System.Random rs = new System.Random(11);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float n = (float)rs.NextDouble() * 0.14f;
                bool brick = (y % 16 < 2) || ((x + (y / 16 % 2) * 16) % 32 < 2);
                float v = brick ? 0.44f : 0.72f + n;
                texStone.SetPixel(x, y, new Color(v, v, v * 0.97f));
                float wv = 0.62f + n + ((x % 7 == 0) ? -0.18f : 0f);
                texWood.SetPixel(x, y, new Color(wv * 0.72f, wv * 0.52f, wv * 0.32f));
                bool tile = (y % 12 < 2) || ((x + (y / 12 % 2) * 10) % 20 < 2);
                float rv = tile ? 0.50f : 0.92f + n;
                texRoof.SetPixel(x, y, new Color(rv, rv * 0.36f, rv * 0.28f));
            }
        }
        texStone.Apply(); texStone.wrapMode = TextureWrapMode.Repeat;
        texWood.Apply(); texWood.wrapMode = TextureWrapMode.Repeat;
        texRoof.Apply(); texRoof.wrapMode = TextureWrapMode.Repeat;
    }

    Material GrassMat()
    {
        Material m = Models.Mat(Color.white, 0.02f);
        m.mainTexture = grass;
        m.mainTextureScale = new Vector2(90f, 56f);
        return m;
    }

    // ====================== 世界数据 ======================

    void SetupData()
    {
        AddSettlement("风谷镇", 1150f, 820f, 0);
        AddSettlement("石桥堡", 520f, 380f, 2);
        AddSettlement("铁蹄城", 1900f, 430f, 0);
        AddSettlement("白沙村", 860f, 420f, 1);
        AddSettlement("青木村", 1660f, 830f, 1);
        AddSettlement("黑岩堡", 2000f, 1180f, 2);
        AddSettlement("暮色镇", 760f, 1250f, 0);
        AddSettlement("金穗村", 1320f, 380f, 1);
        AddSettlement("红杉城", 1500f, 700f, 0);

        for (int i = 0; i < 7; i++) SpawnBandit();
        AddParty("北方领主", 700f, 200f, 22, 1, 19f);
        AddParty("南方领主", 1900f, 1350f, 26, 1, 19f);
        AddParty("山贼", 1290f, 900f, 4, 0, 23f);
    }

    void AddSettlement(string name, float x, float z, int type)
    {
        Settlement s = new Settlement();
        s.name = name; s.x = x; s.z = z; s.type = type;
        s.pool = type == 1 ? 6 : 8;
        s.cost = type == 1 ? 10 : 20;
        s.garrison = type == 2 ? 10 : 0;
        settlements.Add(s);
    }

    void AddParty(string name, float x, float z, int strength, int kind, float speed)
    {
        Party p = new Party();
        p.name = name; p.x = x; p.z = z; p.strength = strength; p.kind = kind; p.speed = speed;
        p.think = 0f; p.dir = Random.value * Mathf.PI * 2f;
        parties.Add(p);
    }

    void SpawnBandit()
    {
        for (int i = 0; i < 30; i++)
        {
            float x = 120f + Random.value * 2160f;
            float z = 120f + Random.value * 1260f;
            if (Dist(x, z, px, pz) < 450f) continue;
            AddParty("山贼", x, z, 3 + Random.Range(0, 6), 0, 23f + Random.value * 4f);
            return;
        }
    }

    int Troops() { return farmers + infantry + knights; }
    int MaxTroops() { return 15 + renown / 10; }

    static float Dist(float x1, float z1, float x2, float z2)
    {
        float dx = x2 - x1, dz = z2 - z1;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static bool Blocked(float x, float z)
    {
        if (x > 1520f && x < 2140f && z > 160f && z < 330f) return true;
        if (x > 260f && x < 520f && z > 760f && z < 1180f) return true;
        if (x > 980f && x < 1500f && z > 1120f && z < 1250f) return true;
        return false;
    }

    // ====================== 世界场景 ======================

    void BuildWorld()
    {
        worldRoot = new GameObject("WorldRoot").transform;

        MakeGround(worldRoot, 1200f, 750f, 240f, 150f, GrassMat());

        Material hillM = Models.Mat(new Color(0.34f, 0.42f, 0.28f), 0.03f);
        Material rockM = Models.Mat(new Color(0.62f, 0.60f, 0.56f), 0.05f);
        Models.P(PrimitiveType.Sphere, worldRoot, new Vector3(1830f, -2f, 245f), new Vector3(620f, 60f, 240f), Quaternion.identity, hillM);
        Models.P(PrimitiveType.Sphere, worldRoot, new Vector3(1840f, 14f, 245f), new Vector3(360f, 44f, 150f), Quaternion.identity, rockM);
        Models.P(PrimitiveType.Sphere, worldRoot, new Vector3(390f, -2f, 970f), new Vector3(280f, 56f, 430f), Quaternion.identity, hillM);
        Models.P(PrimitiveType.Sphere, worldRoot, new Vector3(400f, 14f, 970f), new Vector3(160f, 38f, 240f), Quaternion.identity, rockM);
        Models.P(PrimitiveType.Sphere, worldRoot, new Vector3(1240f, -2f, 1185f), new Vector3(520f, 50f, 150f), Quaternion.identity, hillM);
        Models.P(PrimitiveType.Sphere, worldRoot, new Vector3(1250f, 12f, 1185f), new Vector3(280f, 34f, 90f), Quaternion.identity, rockM);

        Material trunkM = Models.Mat(new Color(0.30f, 0.20f, 0.12f), 0.05f);
        Material leafM = Models.Mat(new Color(0.16f, 0.42f, 0.16f), 0.05f);
        Material leafM2 = Models.Mat(new Color(0.20f, 0.50f, 0.20f), 0.05f);

        for (int i = 0; i < 150; i++)
        {
            float x = 60f + Random.value * 2280f;
            float z = 60f + Random.value * 1380f;
            if (Blocked(x, z)) continue;
            bool nearTown = false;
            foreach (Settlement s in settlements) if (Dist(x, z, s.x, s.z) < 70f) { nearTown = true; break; }
            if (nearTown) continue;
            float sc = 0.8f + Random.value * 0.6f;
            Models.P(PrimitiveType.Cylinder, worldRoot, new Vector3(x, 1.6f * sc, z), new Vector3(0.5f * sc, 1.6f * sc, 0.5f * sc), Quaternion.identity, trunkM);
            Models.P(PrimitiveType.Sphere, worldRoot, new Vector3(x, 4.2f * sc, z), new Vector3(3.4f * sc, 3.0f * sc, 3.4f * sc), Quaternion.identity, leafM);
            Models.P(PrimitiveType.Sphere, worldRoot, new Vector3(x + 0.6f * sc, 5.4f * sc, z - 0.4f * sc), new Vector3(2.0f * sc, 1.8f * sc, 2.0f * sc), Quaternion.identity, leafM2);
        }

        foreach (Settlement s in settlements) BuildSettlementVisual(s);

        // 玩家
        playerRv = MakeUnitView("PlayerWorld", 0, 2, true, true);
        playerRv.root.SetParent(worldRoot, false);

        // 队伍模型
        foreach (Party p in parties)
        {
            p.rv = MakeUnitView("Party_" + p.name, 1, p.kind == 0 ? 10 : 11, true, false);
            p.rv.root.SetParent(worldRoot, false);
            p.rv.root.position = new Vector3(p.x, 0f, p.z);
        }
    }

    void MakeGround(Transform parent, float cx, float cz, float sx, float sz, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Plane);
        g.transform.SetParent(parent, false);
        g.transform.position = new Vector3(cx, 0f, cz);
        g.transform.localScale = new Vector3(sx, 1f, sz);
        Collider c = g.GetComponent<Collider>();
        if (c != null) Destroy(c);
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    void BuildSettlementVisual(Settlement s)
    {
        Material stone = Models.Mat(new Color(0.78f, 0.78f, 0.76f), 0.08f);
        Material stoneD = Models.Mat(new Color(0.66f, 0.66f, 0.64f), 0.08f);
        Material wood = Models.Mat(new Color(0.85f, 0.78f, 0.66f), 0.08f);
        Material roof = Models.Mat(new Color(0.95f, 0.85f, 0.82f), 0.1f);
        Material dirt = Models.Mat(new Color(0.52f, 0.46f, 0.36f), 0.05f);
        stone.mainTexture = texStone; stone.mainTextureScale = new Vector2(3f, 2f);
        stoneD.mainTexture = texStone; stoneD.mainTextureScale = new Vector2(2f, 2f);
        wood.mainTexture = texWood; wood.mainTextureScale = new Vector2(2f, 2f);
        roof.mainTexture = texRoof; roof.mainTextureScale = new Vector2(2f, 2f);

        float x = s.x, z = s.z;
        Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 0.15f, z), new Vector3(64f, 0.3f, 64f), Quaternion.identity, dirt);

        if (s.type == 0)
        {
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 3f, z - 30f), new Vector3(60f, 6f, 3f), Quaternion.identity, stone);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 3f, z + 30f), new Vector3(60f, 6f, 3f), Quaternion.identity, stone);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x - 30f, 3f, z), new Vector3(3f, 6f, 60f), Quaternion.identity, stone);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x + 30f, 3f, z), new Vector3(3f, 6f, 60f), Quaternion.identity, stone);

            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 7f, z), new Vector3(14f, 12f, 14f), Quaternion.identity, stoneD);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 14.5f, z), new Vector3(17f, 3f, 17f), Quaternion.identity, roof);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 20f, z), new Vector3(9f, 8f, 9f), Quaternion.identity, stone);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 25f, z), new Vector3(11f, 2.5f, 11f), Quaternion.identity, roof);

            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x - 16f, 4f, z + 11f), new Vector3(10f, 7f, 9f), Quaternion.identity, wood);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x - 16f, 8.4f, z + 11f), new Vector3(12f, 1.8f, 11f), Quaternion.identity, roof);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x + 15f, 4f, z - 9f), new Vector3(10f, 7f, 9f), Quaternion.identity, wood);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x + 15f, 8.4f, z - 9f), new Vector3(12f, 1.8f, 11f), Quaternion.identity, roof);
        }
        else if (s.type == 1)
        {
            float[] ox = { -12f, 12f, 0f };
            float[] oz = { -4f, 4f, 13f };
            for (int i = 0; i < 3; i++)
            {
                Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x + ox[i], 2.2f, z + oz[i]), new Vector3(8f, 4.4f, 7f), Quaternion.identity, wood);
                Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x + ox[i], 5.2f, z + oz[i]), new Vector3(9.5f, 1.6f, 8.5f), Quaternion.identity, roof);
            }
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 1.5f, z - 12f), new Vector3(5f, 3f, 5f), Quaternion.identity, Models.Mat(new Color(0.72f, 0.64f, 0.32f), 0.05f));
        }
        else
        {
            for (int i = 0; i < 4; i++)
            {
                float ox = (i < 2) ? -24f : 24f;
                float oz = (i % 2 == 0) ? -24f : 24f;
                Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x + ox, 8f, z + oz), new Vector3(9f, 16f, 9f), Quaternion.identity, stone);
                Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x + ox, 17f, z + oz), new Vector3(11f, 2.6f, 11f), Quaternion.identity, roof);
            }
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 3f, z - 24f), new Vector3(48f, 6f, 2.5f), Quaternion.identity, stone);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 3f, z + 24f), new Vector3(48f, 6f, 2.5f), Quaternion.identity, stone);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x - 24f, 3f, z), new Vector3(2.5f, 6f, 48f), Quaternion.identity, stone);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x + 24f, 3f, z), new Vector3(2.5f, 6f, 48f), Quaternion.identity, stone);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 10f, z), new Vector3(16f, 20f, 16f), Quaternion.identity, stoneD);
            Models.P(PrimitiveType.Cube, worldRoot, new Vector3(x, 21.5f, z), new Vector3(18f, 2.6f, 18f), Quaternion.identity, roof);
        }
    }

    // ====================== 主循环 ======================

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (S <= 0f || Mathf.Abs(Screen.height / 720f - S) > 0.01f)
        {
            S = Screen.height / 720f;
            UW = Screen.width / S;
            uiReady = false;
        }
        if (messageTimer > 0f) messageTimer -= dt;

        BuildButtons();
        HandleTouches();

        if (state == ST_WORLD) UpdateWorld(dt);
        else UpdateBattle(dt);
    }

    // ====================== 世界逻辑 ======================

    void UpdateWorld(float dt)
    {
        float cs = Mathf.Cos(camYaw), sn = Mathf.Sin(camYaw);
        float wx = joyX * cs - joyY * sn;
        float wz = -joyX * sn - joyY * cs;
        float mag = Mathf.Sqrt(wx * wx + wz * wz);

        if (!menuOpen && mag > 0.12f)
        {
            float sp = 32f + horseLv * 3f;
            float nx = px + wx * sp * dt, nz = pz + wz * sp * dt;
            if (!Blocked(nx, pz)) px = nx;
            if (!Blocked(px, nz)) pz = nz;
            px = Mathf.Clamp(px, 30f, 2370f);
            pz = Mathf.Clamp(pz, 30f, 1470f);
            worldYaw = Mathf.Atan2(-wx, -wz) * Mathf.Rad2Deg;
            worldAnim += dt * Mathf.Min(1f, mag) * 1.4f;
        }

        playerRv.root.position = new Vector3(px, 0f, pz);
        playerRv.root.rotation = Quaternion.Euler(0f, worldYaw, 0f);
        playerRv.SetPose(worldAnim, -1f, false);

        UpdateCam(0f);

        if (!menuOpen)
        {
            dayTimer += dt;
            if (dayTimer >= 20f)
            {
                dayTimer -= 20f;
                day++;
                int tax = 8 + renown / 3;
                foreach (Settlement st in settlements) if (st.owned) tax += 15;
                int wage = farmers + infantry * 3 + knights * 6;
                gold += tax - wage;
                foreach (Settlement s in settlements) if (s.pool < 12) s.pool++;
                if (parties.Count < 9) SpawnBandit();
                if (gold < 0)
                {
                    gold = 0;
                    if (farmers > 0) farmers--;
                    else if (infantry > 0) infantry--;
                    else if (knights > 0) knights--;
                    message = "第" + day + "天：发不出军饷，有士兵逃走了！";
                }
                else message = "第" + day + "天：税收 +" + tax + "  军饷 -" + wage;
                messageTimer = 4f;
            }
        }

        nearSettlement = null;
        float best = 64f;
        foreach (Settlement s in settlements)
        {
            float d = Dist(s.x, s.z, px, pz);
            if (d < best) { best = d; nearSettlement = s; }
        }

        if (!menuOpen)
        {
            for (int i = 0; i < parties.Count; i++)
            {
                Party p = parties[i];
                float dx = px - p.x, dz = pz - p.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < 0.01f) d = 0.01f;
                float dir;
                bool chase = (p.kind == 0 && d < 170f && Troops() <= p.strength * 2)
                          || (p.kind == 1 && d < 130f && Troops() <= p.strength * 1.5f);
                bool flee = p.kind == 0 && d < 110f && Troops() > p.strength * 2;
                if (chase) dir = Mathf.Atan2(dz, dx);
                else if (flee) dir = Mathf.Atan2(-dz, -dx);
                else
                {
                    p.think -= dt;
                    if (p.think <= 0f) { p.think = 2f + Random.value * 4f; p.dir = Random.value * Mathf.PI * 2f; }
                    dir = p.dir;
                }
                float spd = (chase || flee) ? p.speed : p.speed * 0.55f;
                p.x = Mathf.Clamp(p.x + Mathf.Cos(dir) * spd * dt, 60f, 2340f);
                p.z = Mathf.Clamp(p.z + Mathf.Sin(dir) * spd * dt, 60f, 1440f);
                if (p.rv != null)
                {
                    p.rv.root.position = new Vector3(p.x, 0f, p.z);
                    p.rv.root.rotation = Quaternion.Euler(0f, Mathf.Atan2(-Mathf.Cos(dir), -Mathf.Sin(dir)) * Mathf.Rad2Deg, 0f);
                    p.rv.SetPose(p.think * 3f, -1f, false);
                }
                if (d < 14f) { StartBattle(p); return; }
            }
        }
    }

    void UpdateCam(float dt)
    {
        float sn = Mathf.Sin(camYaw), cs = Mathf.Cos(camYaw);
        float pr = camPitch * Mathf.Deg2Rad;
        float cp = Mathf.Cos(pr), sp = Mathf.Sin(pr);
        if (state == ST_WORLD)
        {
            float D = 17f;
            Vector3 pos = new Vector3(px + sn * D * cp, 1.5f + D * sp, pz + cs * D * cp);
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(px, 2.2f, pz) - pos);
            cam.fieldOfView = 55f;
        }
        else if (player != null)
        {
            float D = 9.5f;
            Vector3 pos = new Vector3(player.x + sn * D * cp, 1.2f + D * sp, player.z + cs * D * cp);
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(player.x, 1.7f, player.z) - pos);
            cam.fieldOfView = 58f;
        }
    }

    // ====================== 战斗 ======================

    void BuildArena()
    {
        battleRoot = new GameObject("BattleRoot").transform;
        MakeGround(battleRoot, 0f, 0f, 9.6f, 9.6f, GrassMat());

        Material wood = Models.Mat(new Color(0.42f, 0.30f, 0.18f), 0.08f);
        Models.P(PrimitiveType.Cube, battleRoot, new Vector3(0f, 0.45f, -36f), new Vector3(72f, 0.9f, 0.5f), Quaternion.identity, wood);
        Models.P(PrimitiveType.Cube, battleRoot, new Vector3(0f, 0.45f, 36f), new Vector3(72f, 0.9f, 0.5f), Quaternion.identity, wood);
        Models.P(PrimitiveType.Cube, battleRoot, new Vector3(-36f, 0.45f, 0f), new Vector3(0.5f, 0.9f, 72f), Quaternion.identity, wood);
        Models.P(PrimitiveType.Cube, battleRoot, new Vector3(36f, 0.45f, 0f), new Vector3(0.5f, 0.9f, 72f), Quaternion.identity, wood);

        Material trunkM = Models.Mat(new Color(0.30f, 0.20f, 0.12f), 0.05f);
        Material leafM = Models.Mat(new Color(0.16f, 0.42f, 0.16f), 0.05f);
        Material rockM = Models.Mat(new Color(0.55f, 0.55f, 0.55f), 0.05f);
        for (int i = 0; i < 18; i++)
        {
            float ang = Random.value * Mathf.PI * 2f;
            float r = 22f + Random.value * 11f;
            float x = Mathf.Cos(ang) * r, z = Mathf.Sin(ang) * r;
            float sc = 0.9f + Random.value * 0.6f;
            Models.P(PrimitiveType.Cylinder, battleRoot, new Vector3(x, 1.6f * sc, z), new Vector3(0.5f * sc, 1.6f * sc, 0.5f * sc), Quaternion.identity, trunkM);
            Models.P(PrimitiveType.Sphere, battleRoot, new Vector3(x, 4.1f * sc, z), new Vector3(3.3f * sc, 2.9f * sc, 3.3f * sc), Quaternion.identity, leafM);
        }
        for (int i = 0; i < 10; i++)
        {
            float ang = Random.value * Mathf.PI * 2f;
            float r = 18f + Random.value * 13f;
            Models.P(PrimitiveType.Sphere, battleRoot, new Vector3(Mathf.Cos(ang) * r, 0.35f, Mathf.Sin(ang) * r), new Vector3(2.2f, 1.1f, 1.6f), Quaternion.identity, rockM);
        }
    }

    RiderView MakeUnitView(string name, int team, int kind, bool mounted, bool isPlayer)
    {
        string mn, tx;
        bool shield = false;
        if (isPlayer) { mn = "Knight"; tx = "knight_texture"; shield = true; }
        else if (team == 0)
        {
            if (kind == 2) { mn = "Knight"; tx = "knight_texture"; shield = true; }
            else if (kind == 1) { mn = "Rogue"; tx = "rogue_texture"; shield = true; }
            else { mn = "Barbarian"; tx = "barbarian_texture"; }
        }
        else { mn = "Barbarian"; tx = "barbarian_texture"; }

        Color horseCol = isPlayer ? new Color(0.46f, 0.28f, 0.14f)
                        : (team == 0 ? new Color(0.36f, 0.24f, 0.14f) : new Color(0.30f, 0.15f, 0.10f));

        Color sCol = isPlayer ? new Color(0.80f, 0.62f, 0.20f) : (team == 0 ? new Color(0.25f, 0.45f, 0.80f) : new Color(0.70f, 0.22f, 0.18f));
        RiderView v = Models.BuildModelRider(mn, tx, mounted, shield, horseCol, sCol);
        if (v == null)
        {
            Color cloth = isPlayer ? new Color(0.80f, 0.62f, 0.20f)
                        : (team == 0 ? (kind == 0 ? new Color(0.50f, 0.42f, 0.30f)
                                                  : (kind == 1 ? new Color(0.20f, 0.36f, 0.68f) : new Color(0.25f, 0.48f, 0.85f)))
                                     : new Color(0.66f, 0.16f, 0.14f));
            v = Models.BuildRider(name, cloth, horseCol, mounted, shield);
        }
        return v;
    }

    Unit SpawnUnit(int team, int kind, bool mounted, float x, float z, bool isPlayer)
    {
        Unit u = new Unit();
        u.team = team; u.kind = kind; u.mounted = mounted; u.isPlayer = isPlayer;
        u.x = x; u.z = z;
        u.view = MakeUnitView(isPlayer ? "PlayerUnit" : "Unit", team, kind, mounted, isPlayer);
        u.view.root.SetParent(battleRoot, false);
        u.view.root.position = new Vector3(x, 0f, z);

        if (isPlayer)
        {
            u.maxHp = 140f + armorLv * 30f;
            u.speed = 9.5f + horseLv * 0.9f;
            u.damage = 26f + weaponLv * 9f;
        }
        else if (team == 0)
        {
            if (kind == 2) { u.maxHp = 125f; u.speed = 8.4f; u.damage = 22f; }
            else if (kind == 1) { u.maxHp = 85f; u.speed = 6.3f; u.damage = 16f; }
            else { u.maxHp = 55f; u.speed = 5.6f; u.damage = 9f; }
        }
        else
        {
            int tier = Mathf.Min(3, battleStrength / 6);
            u.maxHp = 60f + tier * 20f;
            u.speed = (mounted ? 7.2f : 5.4f) + tier * 0.7f;
            u.damage = 11f + tier * 5f;
        }
        u.hp = u.maxHp;
        units.Add(u);
        return u;
    }

    void StartBattle(Party p)
    {
        if (siegeTarget == null) { }
        battleParty = p;
        battleStrength = p.strength;
        state = ST_BATTLE;
        order = 0; blocking = false; endTimer = 0f; battleFinished = false;
        menuOpen = false; selected = null;
        worldRoot.gameObject.SetActive(false);
        BuildArena();
        units.Clear();

        player = SpawnUnit(0, 2, true, 0f, 9f, true);

        int n = Mathf.Min(Troops(), 14);
        List<int> kinds = new List<int>();
        for (int i = 0; i < knights && kinds.Count < n; i++) kinds.Add(2);
        for (int i = 0; i < infantry && kinds.Count < n; i++) kinds.Add(1);
        for (int i = 0; i < farmers && kinds.Count < n; i++) kinds.Add(0);
        for (int i = 0; i < kinds.Count; i++)
        {
            float fx = -4.5f + (i % 5) * 1.9f;
            float fz = 11.5f + (i / 5) * 2.2f;
            SpawnUnit(0, kinds[i], kinds[i] == 2, fx, fz, false);
        }

        int ne = Mathf.Clamp(p.strength, 1, 16);
        for (int i = 0; i < ne; i++)
        {
            bool mounted = battleStrength >= 12 && i % 2 == 0;
            SpawnUnit(1, 10, mounted, Random.Range(-9f, 9f), -11f - Random.value * 6f, false);
        }
        startA = 1 + kinds.Count;
        startB = ne;
        message = "";
        messageTimer = 0f;
        joyX = joyY = 0f; joyFinger = -1; viewFinger = -1;
        UpdateCam(0f);
    }

    void UpdateBattle(float dt)
    {
        if (player == null) return;

        // 玩家移动
        if (!player.dead)
        {
            float cs = Mathf.Cos(camYaw), sn = Mathf.Sin(camYaw);
            float wx = joyX * cs - joyY * sn;
            float wz = -joyX * sn - joyY * cs;
            float mag = Mathf.Sqrt(wx * wx + wz * wz);
            if (mag > 0.12f)
            {
                player.x += wx * player.speed * dt;
                player.z += wz * player.speed * dt;
                player.yaw = Mathf.Atan2(-wx, -wz) * Mathf.Rad2Deg;
                player.anim += dt * (0.6f + player.speed * 0.14f);
            }
            player.x = Mathf.Clamp(player.x, -33f, 33f);
            player.z = Mathf.Clamp(player.z, -33f, 33f);
        }

        if (arrowCd > 0f) arrowCd -= dt;
        for (int i = arrows.Count - 1; i >= 0; i--)
        {
            Arrow a = arrows[i];
            float step = 26f * dt;
            a.x += a.dx * step; a.z += a.dz * step; a.dist += step;
            if (a.view != null) a.view.position = new Vector3(a.x, 1.5f, a.z);
            bool hit = false;
            if (!battleFinished)
            {
                foreach (Unit u in units)
                {
                    if (u.dead) continue;
                    if (u.team == a.team) continue;
                    float ddx = u.x - a.x, ddz = u.z - a.z;
                    if (ddx * ddx + ddz * ddz < 1.6f)
                    {
                        Damage(u, a.dmg, a.team == 0 ? player : null);
                        hit = true;
                        break;
                    }
                }
            }
            if (hit || a.dist > 26f || Mathf.Abs(a.x) > 33f || Mathf.Abs(a.z) > 33f)
            {
                if (a.view != null) Destroy(a.view.gameObject);
                arrows.RemoveAt(i);
            }
        }

        if (!battleFinished)
        {
            // AI
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                if (u.dead || u.isPlayer) continue;

                if (u.fleeing)
                {
                    u.z += (u.team == 0 ? 1f : -1f) * u.speed * dt;
                    u.yaw = u.team == 0 ? 180f : 0f;
                    u.anim += dt * 1.4f;
                    continue;
                }

                Unit t = NearestEnemy(u);
                if (t == null) continue;
                float dx = t.x - u.x, dz = t.z - u.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                u.yaw = Mathf.Atan2(-dx, -dz) * Mathf.Rad2Deg;

                if (u.team == 1 && u.kind == 11 && u.atkCd <= 0f && d > 6f && d < 26f)
                {
                    u.atkCd = 1.8f + Random.value * 1.2f;
                    u.swing = 0.25f;
                    SpawnArrow(u.x, u.z, dx / d, dz / d, 1, 12f + battleStrength * 0.35f);
                    continue;
                }

                if (u.team == 0 && order == 1)
                {
                    if (d < 5f) { Engage(u, t, d, dx, dz, dt); }
                    else if (Dist(u.x, u.z, player.x, player.z) > 9f)
                    {
                        float pdx = player.x - u.x, pdz = player.z - u.z;
                        float pd = Mathf.Sqrt(pdx * pdx + pdz * pdz);
                        if (pd > 0.01f) { u.x += pdx / pd * u.speed * dt; u.z += pdz / pd * u.speed * dt; u.anim += dt * 1.2f; }
                    }
                    continue;
                }
                if (u.team == 0 && order == 2)
                {
                    if (d < 5.5f) Engage(u, t, d, dx, dz, dt);
                    continue;
                }
                Engage(u, t, d, dx, dz, dt);
            }

            // 计时/边界
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                if (u.atkCd > 0f) u.atkCd -= dt;
                if (u.swing > 0f) u.swing -= dt;
                if (u.dead) { u.deadT += dt; continue; }
                u.x = Mathf.Clamp(u.x, -33f, 33f);
                u.z = Mathf.Clamp(u.z, -33f, 33f);
            }

            // 分离
            for (int i = 0; i < units.Count; i++)
            {
                Unit a = units[i];
                if (a.dead) continue;
                for (int j = i + 1; j < units.Count; j++)
                {
                    Unit b = units[j];
                    if (b.dead) continue;
                    float dx = b.x - a.x, dz = b.z - a.z;
                    float d2 = dx * dx + dz * dz;
                    float minD = 2.4f;
                    if (d2 < minD * minD && d2 > 0.0001f)
                    {
                        float d = Mathf.Sqrt(d2);
                        float push = (minD - d) * 0.5f;
                        dx /= d; dz /= d;
                        a.x -= dx * push; a.z -= dz * push;
                        b.x += dx * push; b.z += dz * push;
                    }
                }
            }

            // 士气
            int na = 0, nb = 0;
            foreach (Unit u in units) { if (u.dead) continue; if (u.team == 0) na++; else nb++; }
            if (na > 0 && na < startA * 0.34f) foreach (Unit u in units) if (!u.dead && u.team == 0 && !u.isPlayer) u.fleeing = true;
            if (nb > 0 && nb < startB * 0.34f) foreach (Unit u in units) if (!u.dead && u.team == 1) u.fleeing = true;

            // 移除超时尸体与逃兵
            for (int i = units.Count - 1; i >= 0; i--)
            {
                Unit u = units[i];
                if (u.dead && u.deadT > 1.6f) units.RemoveAt(i);
                else if (!u.isPlayer && u.fleeing && Mathf.Abs(u.z) > 34.5f) units.RemoveAt(i);
            }

            // 结束判定
            int ea = 0, eb = 0;
            bool aFleeAll = true, bFleeAll = true;
            foreach (Unit u in units)
            {
                if (u.dead) continue;
                if (u.team == 0) { ea++; if (!u.fleeing) aFleeAll = false; }
                else { eb++; if (!u.fleeing) bFleeAll = false; }
            }
            if (eb == 0 || bFleeAll) FinishBattle(true);
            else if (ea == 0 || aFleeAll) FinishBattle(false);
        }
        else
        {
            endTimer -= dt;
            if (endTimer <= 0f) { EndBattle(); return; }
        }

        // 视图更新
        foreach (Unit u in units)
        {
            if (u.view == null) continue;
            u.view.root.position = new Vector3(u.x, 0f, u.z);
            u.view.root.rotation = Quaternion.Euler(0f, u.yaw, 0f);
            float sw = u.swing > 0f ? Mathf.Clamp01(1f - u.swing / 0.25f) : -1f;
            bool blk = u.isPlayer && blocking;
            if (u.dead)
            {
                if (!u.view.useModel) u.view.root.rotation = Quaternion.Euler(0f, u.yaw, u.deadT < 0.6f ? Mathf.Min(90f, u.deadT * 160f) : 88f);
            }
            else
            {
                u.view.SetPose(u.anim, sw, blk);
            }
        }
        UpdateCam(dt);
    }

    void Engage(Unit u, Unit t, float d, float dx, float dz, float dt)
    {
        if (d > 2.4f)
        {
            u.x += dx / d * u.speed * dt;
            u.z += dz / d * u.speed * dt;
            u.anim += dt * (0.6f + u.speed * 0.14f);
        }
        else if (u.atkCd <= 0f)
        {
            u.atkCd = 1.0f + Random.value * 0.3f;
            u.swing = 0.25f;
            Damage(t, u.damage, u);
        }
    }

    Unit NearestEnemy(Unit u)
    {
        Unit best = null;
        float bd = 1e9f;
        foreach (Unit o in units)
        {
            if (o.dead || o.team == u.team || o.fleeing) continue;
            float dx = o.x - u.x, dz = o.z - u.z;
            float d = dx * dx + dz * dz;
            if (d < bd) { bd = d; best = o; }
        }
        return best;
    }

    void Damage(Unit target, float dmg, Unit from)
    {
        if (target.dead) return;
        if (target.isPlayer && blocking && from != null)
        {
            float dx = from.x - target.x, dz = from.z - target.z;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            float yr = target.yaw * Mathf.Deg2Rad;
            float fx = -Mathf.Sin(yr), fz = -Mathf.Cos(yr);
            if (d > 0.01f && (dx * fx + dz * fz) / d > 0.1f) dmg *= 0.2f;
            else dmg *= 0.65f;
        }
        target.hp -= dmg;
        if (target.hp <= 0f)
        {
            target.dead = true;
            target.deadT = 0f;
            if (target.view != null) target.view.Die();
            if (target.isPlayer) FinishBattle(false);
        }
        else if (target.view != null)
        {
            target.view.HitReact();
        }
    }

    void AttackPressed()
    {
        if (player == null || player.dead || player.atkCd > 0f) return;
        player.atkCd = 0.45f;
        player.swing = 0.25f;
        float reach = 3.4f + weaponLv * 0.25f;
        float yr = player.yaw * Mathf.Deg2Rad;
        float fx = -Mathf.Sin(yr), fz = -Mathf.Cos(yr);
        Unit best = null;
        float bd = 1e9f;
        foreach (Unit o in units)
        {
            if (o.dead || o.team == 0) continue;
            float dx = o.x - player.x, dz = o.z - player.z;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d > reach) continue;
            if (d > 0.01f && (dx * fx + dz * fz) / d < 0.45f) continue;
            if (d < bd) { bd = d; best = o; }
        }
        if (best != null)
        {
            Damage(best, player.damage + Mathf.Min(22f, player.speed * 0.9f), player);
        }
    }

    void FinishBattle(bool win)
    {
        if (battleFinished) return;
        battleFinished = true;
        won = win;
        endTimer = 2.6f;
    }

    void EndBattle()
    {
        int losses = 0, kills = 0;
        foreach (Unit u in units)
        {
            if (!u.dead || u.isPlayer) continue;
            if (u.team == 1) kills++; else losses++;
        }
        int enemyCount = startB;
        bool wasLord = battleParty != null && battleParty.kind == 1;
        if (battleParty != null) parties.Remove(battleParty);

        if (won)
        {
            int gg = 20 + enemyCount * 10;
            int rg = 5 + enemyCount / 2;
            gold += gg;
            if (wasLord) rg += 12;
            renown += rg;
            int cap = Mathf.Max(0, kills / 2);
            captives += cap;
            if (questState == 1) { questKills += kills; if (questKills >= questTarget) questState = 2; }
            RemoveLosses(losses);
            message = "胜利！缴获 " + gg + " 金币，声望 +" + rg + "，阵亡 " + losses + " 人";
        }
        else
        {
            int lost = Mathf.Max(1, Troops() / 2);
            RemoveLosses(lost);
            int lg = gold / 2;
            gold -= lg;
            px = 1150f; pz = 900f;
            message = "战败！损失 " + lost + " 名士兵、" + lg + " 金币";
        }
        messageTimer = 5f;

        if (won && siegeTarget != null)
        {
            siegeTarget.owned = true;
            siegeTarget.garrison = 0;
            renown += 15;
            message += "，占领了" + siegeTarget.name + "！";
        }
        siegeTarget = null;
        foreach (Arrow a in arrows) if (a.view != null) Destroy(a.view.gameObject);
        arrows.Clear();
        if (battleRoot != null) Destroy(battleRoot.gameObject);
        battleRoot = null;
        units.Clear();
        player = null;
        battleParty = null;
        worldRoot.gameObject.SetActive(true);
        state = ST_WORLD;
        menuOpen = false;
        blocking = false;
        battleFinished = false;
        joyX = joyY = 0f; joyFinger = -1; viewFinger = -1;
        playerRv.root.position = new Vector3(px, 0f, pz);
    }

    void RemoveLosses(int n)
    {
        for (int i = 0; i < n; i++)
        {
            if (farmers > 0) farmers--;
            else if (infantry > 0) infantry--;
            else if (knights > 0) knights--;
        }
    }

    // ====================== UI 按钮 ======================

    void AddBtn(float x, float y, float w, float h, string text, System.Action act, bool active = false)
    {
        btns.Add(new Btn { r = new Rect(x * S, y * S, w * S, h * S), text = text, act = act, active = active });
    }

    void BuildButtons()
    {
        btns.Clear();
        float w = UW;

        if (state == ST_WORLD)
        {
            if (menuOpen && selected != null)
            {
                float bx = w - 420f + 16f, bw = 182f, bh = 48f, cg = 8f, rg = 8f;
                float top = 48f + 80f;
                bool village = selected.type == 1;
                List<KeyValuePair<string, System.Action>> items = new List<KeyValuePair<string, System.Action>>();
                items.Add(new KeyValuePair<string, System.Action>(
                    village ? ("招农民 " + selected.cost + "金 余" + selected.pool) : ("招步兵 " + selected.cost + "金 余" + selected.pool), Recruit));
                items.Add(new KeyValuePair<string, System.Action>("农→步 15金 (农" + farmers + ")", UpgradeFarmer));
                items.Add(new KeyValuePair<string, System.Action>("步→骑 60金 (步" + infantry + ")", UpgradeInfantry));
                items.Add(new KeyValuePair<string, System.Action>(
                    weaponLv >= 6 ? "武器满级" : ("升武器 " + (60 * weaponLv) + "金 Lv" + weaponLv), UpgradeWeapon));
                items.Add(new KeyValuePair<string, System.Action>(
                    armorLv >= 6 ? "护甲满级" : ("升护甲 " + (50 * armorLv) + "金 Lv" + armorLv), UpgradeArmor));
                items.Add(new KeyValuePair<string, System.Action>(
                    horseLv >= 6 ? "战马满级" : ("买战马 " + (70 * horseLv) + "金 Lv" + horseLv), UpgradeHorse));
                items.Add(new KeyValuePair<string, System.Action>("卖俘虏(" + captives + ") 12金/人", SellCaptives));
                if (questState == 0)
                    items.Add(new KeyValuePair<string, System.Action>("接任务 讨伐山贼x3", AcceptQuest));
                else if (questState == 1)
                    items.Add(new KeyValuePair<string, System.Action>("任务 " + questKills + "/" + questTarget, () => { menuMsg = "去野外击杀山贼"; }));
                else
                    items.Add(new KeyValuePair<string, System.Action>("交任务 +120金", CompleteQuest));
                items.Add(new KeyValuePair<string, System.Action>("领主大厅 对话", TalkLord));
                if (selected.type == 1)
                    items.Add(new KeyValuePair<string, System.Action>("劫掠村庄 +40金", RaidVillage));
                if (selected.type == 2)
                {
                    if (selected.owned) items.Add(new KeyValuePair<string, System.Action>("已占领 每天+15金", () => { menuMsg = "这座城堡已属于你"; }));
                    else items.Add(new KeyValuePair<string, System.Action>("攻打城堡 守军" + selected.garrison, () => StartSiege(selected)));
                }
                items.Add(new KeyValuePair<string, System.Action>("买货 -50金 (货" + cargo + ")", BuyCargo));
                items.Add(new KeyValuePair<string, System.Action>("卖货 +75金 (货" + cargo + ")", SellCargo));
                items.Add(new KeyValuePair<string, System.Action>("离 开", () => { menuOpen = false; }));
                for (int i = 0; i < items.Count; i++)
                {
                    float x = bx + (i % 2) * (bw + cg);
                    float y = top + (i / 2) * (bh + rg);
                    AddBtn(x, y, bw, bh, items[i].Key, items[i].Value);
                }
            }
            else if (nearSettlement != null && !menuOpen)
            {
                AddBtn(w - 344f, 420f, 320f, 68f, "进入 " + nearSettlement.name, () =>
                {
                    selected = nearSettlement;
                    menuOpen = true;
                    menuMsg = "";
                    joyX = joyY = 0f;
                });
            }
        }
        else if (state == ST_BATTLE)
        {
            if (!battleFinished)
            {
                AddBtn(w - 200f, 520f, 120f, 120f, "攻", AttackPressed);
                AddBtn(w - 320f, 528f, 100f, 100f, blocking ? "盾[开]" : "盾", () => { blocking = !blocking; }, blocking);
                AddBtn(w - 320f, 434f, 100f, 64f, "箭", ShootArrow);
                AddBtn(w / 2f - 180f, 18f, 112f, 42f, "冲锋", () => { order = 0; }, order == 0);
                AddBtn(w / 2f - 60f, 18f, 112f, 42f, "跟随", () => { order = 1; }, order == 1);
                AddBtn(w / 2f + 60f, 18f, 112f, 42f, "坚守", () => { order = 2; }, order == 2);
                AddBtn(96f, 60f, 88f, 40f, "撤退", () => { FinishBattle(false); });
            }
        }
    }

    void HandleTouches()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            Vector2 p = new Vector2(t.position.x, Screen.height - t.position.y);

            if (t.phase == TouchPhase.Began)
            {
                bool hit = false;
                foreach (Btn b in btns)
                {
                    if (b.r.Contains(p)) { if (b.act != null) b.act(); hit = true; break; }
                }
                if (hit) continue;

                if (joyFinger == -1 && (p - new Vector2(140f * S, 580f * S)).magnitude < 130f * S)
                {
                    joyFinger = t.fingerId;
                    UpdateJoy(p);
                }
                else if (viewFinger == -1)
                {
                    viewFinger = t.fingerId;
                    lastViewX = p.x;
                    lastViewY = p.y;
                }
            }
            else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
            {
                if (t.fingerId == joyFinger) UpdateJoy(p);
                else if (t.fingerId == viewFinger)
                {
                    camYaw -= (p.x - lastViewX) / S * 0.006f;
                    camPitch += (p.y - lastViewY) / S * 0.10f;
                    if (camPitch < 8f) camPitch = 8f;
                    if (camPitch > 72f) camPitch = 72f;
                    lastViewX = p.x;
                    lastViewY = p.y;
                }
            }
            else
            {
                if (t.fingerId == joyFinger) { joyFinger = -1; joyX = 0f; joyY = 0f; }
                if (t.fingerId == viewFinger) viewFinger = -1;
            }
        }
    }

    void UpdateJoy(Vector2 p)
    {
        float cx = 140f * S, cy = 580f * S, R = 72f * S;
        Vector2 d = p - new Vector2(cx, cy);
        if (d.magnitude > R) d = d.normalized * R;
        joyX = d.x / R;
        joyY = -d.y / R;
    }

    // ====================== 菜单动作 ======================

    void Recruit()
    {
        if (selected == null) return;
        if (selected.pool <= 0) { menuMsg = "没有可招募的人"; return; }
        if (Troops() >= MaxTroops()) { menuMsg = "部队已满 " + MaxTroops(); return; }
        if (gold < selected.cost) { menuMsg = "金币不足"; return; }
        gold -= selected.cost;
        selected.pool--;
        if (selected.type == 1) farmers++; else infantry++;
        menuMsg = "招募成功 部队 " + Troops() + "/" + MaxTroops();
    }

    void UpgradeFarmer()
    {
        if (farmers <= 0) { menuMsg = "没有农民"; return; }
        if (gold < 15) { menuMsg = "金币不足"; return; }
        gold -= 15; farmers--; infantry++;
        menuMsg = "1 名农民升为步兵";
    }

    void UpgradeInfantry()
    {
        if (infantry <= 0) { menuMsg = "没有步兵"; return; }
        if (gold < 60) { menuMsg = "金币不足"; return; }
        gold -= 60; infantry--; knights++;
        menuMsg = "1 名步兵升为骑士";
    }

    void UpgradeWeapon()
    {
        int c = 60 * weaponLv;
        if (weaponLv >= 6) { menuMsg = "武器已满级"; return; }
        if (gold < c) { menuMsg = "金币不足 需要 " + c; return; }
        gold -= c; weaponLv++;
        menuMsg = "武器升到 " + weaponLv + " 级";
    }

    void UpgradeArmor()
    {
        int c = 50 * armorLv;
        if (armorLv >= 6) { menuMsg = "护甲已满级"; return; }
        if (gold < c) { menuMsg = "金币不足 需要 " + c; return; }
        gold -= c; armorLv++;
        menuMsg = "护甲升到 " + armorLv + " 级";
    }

    void UpgradeHorse()
    {
        int c = 70 * horseLv;
        if (horseLv >= 6) { menuMsg = "战马已满级"; return; }
        if (gold < c) { menuMsg = "金币不足 需要 " + c; return; }
        gold -= c; horseLv++;
        menuMsg = "战马升到 " + horseLv + " 级";
    }

    void ShootArrow()
    {
        if (player == null || player.dead || arrowCd > 0f) return;
        arrowCd = 0.8f;
        float yr = player.yaw * Mathf.Deg2Rad;
        float fx = -Mathf.Sin(yr), fz = -Mathf.Cos(yr);
        SpawnArrow(player.x + fx * 0.8f, player.z + fz * 0.8f, fx, fz, 0, 20f + weaponLv * 4f);
    }

    void SpawnArrow(float x, float z, float dx, float dz, int team, float dmg)
    {
        Arrow a = new Arrow();
        a.x = x; a.z = z; a.dx = dx; a.dz = dz; a.dist = 0f; a.team = team; a.dmg = dmg;
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Collider cc = go.GetComponent<Collider>(); if (cc != null) Destroy(cc);
        go.transform.SetParent(battleRoot, false);
        go.transform.localScale = new Vector3(0.07f, 0.35f, 0.07f);
        go.transform.rotation = Quaternion.Euler(90f, Mathf.Atan2(-dx, -dz) * Mathf.Rad2Deg, 0f);
        go.GetComponent<Renderer>().sharedMaterial = Models.Mat(team == 0 ? new Color(0.62f, 0.48f, 0.26f) : new Color(0.35f, 0.12f, 0.10f), 0.1f);
        go.transform.position = new Vector3(x, 1.5f, z);
        a.view = go.transform;
        arrows.Add(a);
    }

    void StartSiege(Settlement s)
    {
        Party p = new Party();
        p.name = "守军"; p.strength = s.garrison; p.kind = 1;
        siegeTarget = s;
        StartBattle(p);
    }

    void SellCaptives()
    {
        if (captives <= 0) { menuMsg = "没有俘虏"; return; }
        int g = captives * 12;
        gold += g;
        menuMsg = "卖出 " + captives + " 名俘虏，得到 " + g + " 金";
        captives = 0;
    }

    void AcceptQuest()
    {
        questState = 1; questKills = 0; questTarget = 3;
        menuMsg = "任务：击杀 3 名山贼，回来领赏 120 金";
    }

    void CompleteQuest()
    {
        if (questState != 2) { menuMsg = "任务还没完成"; return; }
        gold += 120; renown += 10; questState = 0;
        menuMsg = "任务完成！赏金 +120 金，声望 +10";
    }

    void RaidVillage()
    {
        if (selected == null) return;
        gold += 40;
        selected.pool = 0;
        if (renown > 0) renown = Mathf.Max(0, renown - 5);
        menuMsg = "劫掠了村庄，+40 金，声望 -5";
    }

    void TalkLord()
    {
        string[] lines = {
            "领主说：北边的山贼越来越猖狂了，你愿意去清剿吗？",
            "领主说：你的部队人数不多，但看起来还算精神。",
            "领主说：这片土地需要更多像你这样的骑士。",
            "领主说：城堡的城墙年久失修，真担心哪天山贼会来攻城。"
        };
        menuMsg = lines[Random.Range(0, lines.Length)];
    }

    void BuyCargo()
    {
        if (gold < 50) { menuMsg = "金币不足 需要 50"; return; }
        gold -= 50; cargo++;
        menuMsg = "买下一车货物 (" + cargo + ")，到别的城镇卖";
    }

    void SellCargo()
    {
        if (cargo <= 0) { menuMsg = "没有货物可卖"; return; }
        cargo--; gold += 75;
        menuMsg = "卖出一车货物 +75 金";
    }

    // ====================== OnGUI ======================

    void EnsureStyles()
    {
        if (uiReady) return;
        uiReady = true;
        stLeft = new GUIStyle(GUI.skin.label);
        stLeft.fontSize = Mathf.RoundToInt(24f * S);
        stLeft.normal.textColor = Color.white;
        stLeft.alignment = TextAnchor.MiddleLeft;

        stCenter = new GUIStyle(GUI.skin.label);
        stCenter.fontSize = Mathf.RoundToInt(22f * S);
        stCenter.normal.textColor = Color.white;
        stCenter.alignment = TextAnchor.MiddleCenter;

        stRight = new GUIStyle(GUI.skin.label);
        stRight.fontSize = Mathf.RoundToInt(24f * S);
        stRight.normal.textColor = Color.white;
        stRight.alignment = TextAnchor.MiddleRight;

        stSmall = new GUIStyle(GUI.skin.label);
        stSmall.fontSize = Mathf.RoundToInt(17f * S);
        stSmall.normal.textColor = Color.white;
        stSmall.alignment = TextAnchor.MiddleCenter;

        stBig = new GUIStyle(GUI.skin.label);
        stBig.fontSize = Mathf.RoundToInt(76f * S);
        stBig.normal.textColor = Color.white;
        stBig.alignment = TextAnchor.MiddleCenter;
    }

    void Fill(Rect r, Color c)
    {
        Color o = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = o;
    }

    void OnGUI()
    {
        EnsureStyles();

        if (state == ST_WORLD)
        {
            GUI.Label(new Rect(90f * S, 10f * S, 1100f * S, 30f * S),
                "金币 " + gold + "  声望 " + renown + "  部队 " + Troops() + "/" + MaxTroops() + "  第" + day + "天", stLeft);
            GUI.Label(new Rect(90f * S, 40f * S, 500f * S, 24f * S),
                "农" + farmers + "  步" + infantry + "  骑" + knights, stLeft);
            if (messageTimer > 0f && message.Length > 0 && !menuOpen)
                GUI.Label(new Rect(0, 84f * S, Screen.width, 30f * S), message, stCenter);
            if (!menuOpen)
                GUI.Label(new Rect(0, Screen.height - 40f * S, Screen.width, 24f * S),
                    "摇杆移动 · 拖动屏幕转视角 · 靠近城镇进入 · 撞上山贼进入战斗", stSmall);

            foreach (Party p in parties)
            {
                Vector3 sp = cam.WorldToScreenPoint(new Vector3(p.x, 3.6f, p.z));
                if (sp.z <= 0.1f || sp.z > 140f) continue;
                float ly = Screen.height - sp.y;
                GUI.Label(new Rect(sp.x - 60f * S, ly - 20f * S, 140f * S, 20f * S), p.name + " " + p.strength, stSmall);
            }

            if (menuOpen && selected != null)
            {
                Fill(new Rect((UW - 420f) * S, 40f * S, 400f * S, 640f * S), new Color(0.06f, 0.06f, 0.08f, 0.88f));
                GUI.Label(new Rect((UW - 420f) * S, 44f * S, 400f * S, 30f * S), selected.name, stCenter);
                GUI.Label(new Rect((UW - 420f) * S, 68f * S, 400f * S, 24f * S),
                    "金币 " + gold + "  部队 " + Troops() + "/" + MaxTroops() + "  俘虏 " + captives, stSmall);
                if (menuMsg.Length > 0)
                    GUI.Label(new Rect((UW - 420f) * S, 600f * S, 400f * S, 28f * S), menuMsg, stCenter);
            }
        }
        else if (state == ST_BATTLE && player != null)
        {
            Fill(new Rect(100f * S, 24f * S, 240f * S, 24f * S), new Color(0f, 0f, 0f, 0.6f));
            float frac = Mathf.Clamp01(player.hp / player.maxHp);
            Fill(new Rect(100f * S, 24f * S, 240f * S * frac, 24f * S), new Color(0.30f, 0.85f, 0.35f, 1f));
            GUI.Label(new Rect(100f * S, 24f * S, 240f * S, 24f * S),
                "生命 " + Mathf.RoundToInt(Mathf.Max(0f, player.hp)), stSmall);

            int ally = 0, enemy = 0;
            foreach (Unit u in units)
            {
                if (u.dead) continue;
                if (u.team == 0) ally++; else enemy++;
            }
            GUI.Label(new Rect(Screen.width - 340f * S, 10f * S, 300f * S, 30f * S),
                "我方 " + ally + "  敌方 " + enemy, stRight);
            GUI.Label(new Rect(0, Screen.height - 38f * S, Screen.width, 24f * S),
                "右半屏拖动转视角 · 盾键格挡 · 冲锋越快伤害越高", stSmall);

            foreach (Unit u in units)
            {
                if (u.dead || u.isPlayer) continue;
                Vector3 sp = cam.WorldToScreenPoint(new Vector3(u.x, 3.4f, u.z));
                if (sp.z <= 0.1f) continue;
                float bx = sp.x - 30f * S;
                float by = Screen.height - sp.y;
                Fill(new Rect(bx, by, 60f * S, 6f * S), new Color(0f, 0f, 0f, 0.55f));
                float hf = Mathf.Clamp01(u.hp / u.maxHp);
                Fill(new Rect(bx, by, 60f * S * hf, 6f * S), u.team == 0 ? new Color(0.3f, 0.8f, 0.35f, 0.95f) : new Color(0.85f, 0.25f, 0.2f, 0.95f));
            }

            if (battleFinished)
            {
                Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.55f));
                GUI.Label(new Rect(0, Screen.height * 0.5f - 60f * S, Screen.width, 90f * S), won ? "胜 利" : "战 败", stBig);
            }
        }

        // 摇杆
        float jcx = 140f * S, jcy = 580f * S, JR = 72f * S;
        GUI.color = new Color(1f, 1f, 1f, 0.32f);
        GUI.DrawTexture(new Rect(jcx - JR, jcy - JR, JR * 2f, JR * 2f), disc);
        GUI.color = new Color(1f, 1f, 1f, 0.75f);
        float kx = jcx + joyX * JR, ky = jcy - joyY * JR;
        GUI.DrawTexture(new Rect(kx - JR * 0.42f, ky - JR * 0.42f, JR * 0.84f, JR * 0.84f), disc);
        GUI.color = Color.white;

        // 按钮
        foreach (Btn b in btns)
        {
            Fill(b.r, b.active ? new Color(0.72f, 0.48f, 0.16f, 0.92f) : new Color(0.10f, 0.10f, 0.16f, 0.82f));
            GUI.Label(b.r, b.text, stCenter);
        }
    }
}
