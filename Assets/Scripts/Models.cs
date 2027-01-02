using UnityEngine;

public class RiderView
{
    public Transform root;
    public Transform armR, armL;
    public Transform[] horseLegs;
    public Transform[] manLegs;
    public bool mounted;
    public bool hasShield;
    public Animation anim;
    public Animation horseAnim;
    public Transform horse;
    public bool useModel;
    private string curClip = "";
    private string curHorseClip = "";
    private float hitTimer = 0f;
    private int atkSeq = 0;
    private float prevSwing = -1f;
    static readonly string[] ATK = {
        "1H_Melee_Attack_Slice_Diagonal", "1H_Melee_Attack_Slice_Horizontal",
        "1H_Melee_Attack_Chop", "1H_Melee_Attack_Stab"
    };

    public void HitReact()
    {
        if (!useModel || anim == null || curClip == "DEAD") return;
        AnimationState st = anim["Hit_A"];
        if (st == null) return;
        st.wrapMode = WrapMode.Once;
        anim.Play("Hit_A");
        curClip = "Hit_A";
        hitTimer = 0.28f;
    }

    public void Die()
    {
        if (!useModel || anim == null) return;
        AnimationState st = anim["Death_A"];
        if (st == null) return;
        st.wrapMode = WrapMode.ClampForever;
        anim.Play("Death_A");
        curClip = "DEAD";
    }
    private float lastPhase = -1f;

    public void SetPose(float phase, float swingT, bool blocking)
    {
        if (useModel)
        {
            if (curClip == "DEAD") return;
            if (hitTimer > 0f) { hitTimer -= Time.deltaTime; return; }
            bool moving = Mathf.Abs(phase - lastPhase) > 1e-5f;
            lastPhase = phase;
            if (swingT >= 0f && prevSwing < 0f) atkSeq++;
            prevSwing = swingT;

            string clip;
            bool once = false;
            if (swingT >= 0f) { clip = ATK[atkSeq % ATK.Length]; once = true; }
            else if (blocking) clip = "Blocking";
            else if (mounted) clip = "Sit_Chair_Idle";
            else if (moving) clip = "Running_A";
            else clip = "Idle";

            if (anim != null && clip != curClip)
            {
                AnimationState st = anim[clip];
                if (st != null)
                {
                    st.wrapMode = once ? WrapMode.Once : WrapMode.Loop;
                    if (curClip.Length == 0) anim.Play(clip);
                    else anim.CrossFade(clip, 0.1f);
                    curClip = clip;
                }
            }
            if (mounted && horseLegs != null)
            {
                float hs = Mathf.Sin(phase * 9f) * 26f;
                for (int i = 0; i < 4; i++)
                    horseLegs[i].localRotation = Quaternion.Euler(((i == 0 || i == 3) ? 1f : -1f) * hs, 0f, 0f);
            }
            if (horseAnim != null)
            {
                string hc = moving ? "Run" : "Idle";
                if (hc != curHorseClip)
                {
                    AnimationState hst = horseAnim[hc];
                    if (hst != null)
                    {
                        hst.wrapMode = WrapMode.Loop;
                        if (curHorseClip.Length == 0) horseAnim.Play(hc);
                        else horseAnim.CrossFade(hc, 0.15f);
                        curHorseClip = hc;
                    }
                }
            }
            return;
        }

        float s = Mathf.Sin(phase * 9f);
        if (mounted && horseLegs != null)
        {
            for (int i = 0; i < 4; i++)
            {
                float a = ((i == 0 || i == 3) ? 26f : -26f) * s;
                horseLegs[i].localRotation = Quaternion.Euler(a, 0f, 0f);
            }
        }
        if (!mounted && manLegs != null)
        {
            for (int i = 0; i < 2; i++)
            {
                float a = (i == 0 ? 1f : -1f) * 30f * s;
                manLegs[i].localRotation = Quaternion.Euler(a, 0f, 0f);
            }
        }
        float armX;
        if (swingT >= 0f) armX = -150f + 150f * swingT;
        else armX = mounted ? -25f : 8f + 20f * s;
        armR.localRotation = Quaternion.Euler(armX, 0f, 14f);
        float armLX = blocking ? -100f : (mounted ? -22f : -6f * s);
        armL.localRotation = Quaternion.Euler(armLX, 0f, -14f);
    }
}

public static class Models
{
    static readonly Color SkinCol = new Color(0.84f, 0.66f, 0.52f);
    static readonly Color SteelCol = new Color(0.70f, 0.72f, 0.78f);
    static readonly Color BootCol = new Color(0.22f, 0.16f, 0.12f);

    static Shader litShader;

    public static Shader LitShader()
    {
        if (litShader == null) litShader = Shader.Find("Standard");
        return litShader;
    }

    public static Material Mat(Color c, float smooth = 0.12f, float metal = 0f)
    {
        Material m = new Material(LitShader());
        m.color = c;
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Glossiness", smooth);
        m.SetFloat("_Metallic", metal);
        return m;
    }

    public static GameObject P(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scl, Quaternion rot, Material m)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scl;
        go.transform.localRotation = rot;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.Destroy(c);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    // ===== 程序马（所有骑兵共用） =====
    public static Transform BuildHorseModel(Transform parent, Color horseCol, out Transform[] legs)
    {
        Transform model = new GameObject("Horse").transform;
        model.SetParent(parent, false);

        Material horseM = Mat(horseCol, 0.25f);
        Material maneM = Mat(horseCol * 0.42f, 0.1f);
        Material bootM = Mat(BootCol, 0.1f);

        P(PrimitiveType.Capsule, model, new Vector3(0f, 1.28f, 0.03f), new Vector3(0.62f, 0.95f, 0.60f), Quaternion.Euler(90f, 0f, 0f), horseM);
        P(PrimitiveType.Sphere, model, new Vector3(0f, 1.31f, 0.78f), new Vector3(0.80f, 0.82f, 0.78f), Quaternion.identity, horseM);
        P(PrimitiveType.Sphere, model, new Vector3(0f, 1.27f, -0.68f), new Vector3(0.72f, 0.76f, 0.72f), Quaternion.identity, horseM);
        P(PrimitiveType.Capsule, model, new Vector3(0f, 1.68f, -1.02f), new Vector3(0.30f, 0.48f, 0.30f), Quaternion.Euler(-48f, 0f, 0f), horseM);
        P(PrimitiveType.Capsule, model, new Vector3(0f, 2.06f, -1.40f), new Vector3(0.25f, 0.30f, 0.25f), Quaternion.Euler(60f, 0f, 0f), horseM);
        P(PrimitiveType.Capsule, model, new Vector3(-0.08f, 2.26f, -1.30f), new Vector3(0.06f, 0.11f, 0.06f), Quaternion.identity, horseM);
        P(PrimitiveType.Capsule, model, new Vector3(0.08f, 2.26f, -1.30f), new Vector3(0.06f, 0.11f, 0.06f), Quaternion.identity, horseM);
        P(PrimitiveType.Capsule, model, new Vector3(0f, 1.86f, -1.06f), new Vector3(0.13f, 0.40f, 0.13f), Quaternion.Euler(-48f, 0f, 0f), maneM);
        P(PrimitiveType.Capsule, model, new Vector3(0f, 1.24f, 1.10f), new Vector3(0.10f, 0.40f, 0.10f), Quaternion.Euler(35f, 0f, 0f), maneM);

        legs = new Transform[4];
        float[] lx = { -0.26f, 0.26f, -0.26f, 0.26f };
        float[] lz = { -0.66f, -0.66f, 0.70f, 0.70f };
        for (int i = 0; i < 4; i++)
        {
            Transform leg = new GameObject("Leg" + i).transform;
            leg.SetParent(model, false);
            leg.localPosition = new Vector3(lx[i], 1.02f, lz[i]);
            P(PrimitiveType.Capsule, leg, new Vector3(0f, -0.50f, 0f), new Vector3(0.15f, 0.50f, 0.15f), Quaternion.identity, horseM);
            P(PrimitiveType.Cube, leg, new Vector3(0f, -1.00f, -0.02f), new Vector3(0.17f, 0.09f, 0.22f), Quaternion.identity, bootM);
            legs[i] = leg;
        }
        return model;
    }

    // ===== KayKit 带骨骼动画的模型（Knight / Rogue / Barbarian） =====
    public static RiderView BuildModelRider(string modelName, string texName, bool mounted, bool shield, Color horseCol, Color shieldColor)
    {
        GameObject prefab = Resources.Load<GameObject>("Models/" + modelName);
        if (prefab == null) return null;

        RiderView v = new RiderView();
        v.mounted = mounted;
        v.hasShield = shield;
        v.useModel = true;
        v.root = new GameObject("M_" + modelName).transform;

        if (mounted)
        {
            GameObject hp = Resources.Load<GameObject>("Models/Horse");
            if (hp != null)
            {
                GameObject h = Object.Instantiate(hp);
                h.name = "Horse";
                h.transform.SetParent(v.root, false);
                h.transform.localPosition = Vector3.zero;
                h.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                h.transform.localScale = Vector3.one * 0.33f;
                v.horse = h.transform;
                v.horseAnim = h.GetComponentInChildren<Animation>();
                Material hm = Mat(horseCol, 0.2f);
                foreach (Renderer r in h.GetComponentsInChildren<Renderer>())
                {
                    Material[] ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) ms[i] = hm;
                    r.sharedMaterials = ms;
                }
            }
            if (v.horse == null)
            {
                Transform[] legs;
                BuildHorseModel(v.root, horseCol, out legs);
                v.horseLegs = legs;
            }
        }

        GameObject go = Object.Instantiate(prefab);
        go.name = "Char";
        go.transform.SetParent(v.root, false);
        go.transform.localPosition = new Vector3(0f, mounted ? (v.horse != null ? 1.05f : 1.10f) : 0f, mounted ? 0.02f : 0f);
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = Vector3.one * 0.85f;

        v.anim = go.GetComponentInChildren<Animation>();
        if (v.anim == null) v.anim = go.AddComponent<Animation>();
        v.anim.playAutomatically = false;

        Texture2D tex = Resources.Load<Texture2D>("Models/" + texName);
        Material um = Mat(Color.white, 0.2f);
        if (tex != null) um.mainTexture = tex;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            Material[] ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) ms[i] = um;
            r.sharedMaterials = ms;
        }
        AttachWeapon(go, "handslot.r", "sword_1handed", new Color(0.80f, 0.82f, 0.88f));
        if (shield) AttachWeapon(go, "handslot.l", "shield_round", shieldColor);
        return v;
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform r = FindDeep(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static void AttachWeapon(GameObject go, string slot, string model, Color color)
    {
        Transform slotT = FindDeep(go.transform, slot);
        GameObject prefab = Resources.Load<GameObject>("Models/" + model);
        if (slotT == null || prefab == null) return;
        GameObject w = Object.Instantiate(prefab);
        w.transform.SetParent(slotT, false);
        w.transform.localPosition = Vector3.zero;
        w.transform.localRotation = Quaternion.identity;
        Material m = Mat(color, 0.35f, 0.35f);
        foreach (Renderer r in w.GetComponentsInChildren<Renderer>())
        {
            Material[] ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) ms[i] = m;
            r.sharedMaterials = ms;
        }
    }

    // ===== 后备：程序拼装的骑兵/步兵 =====
    public static RiderView BuildRider(string name, Color cloth, Color horseCol, bool mounted, bool shield)
    {
        RiderView v = new RiderView();
        v.mounted = mounted;
        v.hasShield = shield;
        v.root = new GameObject(name).transform;
        Transform model = new GameObject("Model").transform;
        model.SetParent(v.root, false);

        Material clothM = Mat(cloth, 0.12f);
        Material clothDarkM = Mat(cloth * 0.72f, 0.1f);
        Material skinM = Mat(SkinCol, 0.25f);
        Material steelM = Mat(SteelCol, 0.55f, 0.55f);
        Material bootM = Mat(BootCol, 0.1f);
        Material goldM = Mat(new Color(0.55f, 0.44f, 0.2f), 0.4f, 0.3f);

        float manY = 0f;
        if (mounted)
        {
            Transform[] legs;
            Transform horse = BuildHorseModel(model, horseCol, out legs);
            horse.localPosition = Vector3.zero;
            v.horseLegs = legs;
            manY = 0.86f;
        }

        Transform man = new GameObject("Man").transform;
        man.SetParent(model, false);
        man.localPosition = new Vector3(0f, manY, mounted ? 0.06f : 0f);

        P(PrimitiveType.Capsule, man, new Vector3(0f, 1.16f, 0f), new Vector3(0.44f, 0.36f, 0.30f), Quaternion.identity, clothM);
        P(PrimitiveType.Sphere, man, new Vector3(0f, 0.88f, 0f), new Vector3(0.42f, 0.30f, 0.32f), Quaternion.identity, clothDarkM);
        P(PrimitiveType.Sphere, man, new Vector3(0f, 1.70f, 0f), new Vector3(0.33f, 0.36f, 0.33f), Quaternion.identity, skinM);
        P(PrimitiveType.Sphere, man, new Vector3(0f, 1.79f, 0f), new Vector3(0.40f, 0.26f, 0.40f), Quaternion.identity, steelM);

        v.armR = new GameObject("ArmR").transform;
        v.armR.SetParent(man, false);
        v.armR.localPosition = new Vector3(0.26f, 1.50f, 0f);
        P(PrimitiveType.Capsule, v.armR, new Vector3(0f, -0.28f, 0f), new Vector3(0.13f, 0.26f, 0.13f), Quaternion.identity, clothM);
        P(PrimitiveType.Capsule, v.armR, new Vector3(0f, -0.58f, 0f), new Vector3(0.11f, 0.24f, 0.11f), Quaternion.identity, skinM);
        P(PrimitiveType.Cube, v.armR, new Vector3(0f, -1.02f, 0f), new Vector3(0.06f, 0.66f, 0.06f), Quaternion.identity, steelM);
        P(PrimitiveType.Cube, v.armR, new Vector3(0f, -0.70f, 0f), new Vector3(0.22f, 0.05f, 0.07f), Quaternion.identity, goldM);

        v.armL = new GameObject("ArmL").transform;
        v.armL.SetParent(man, false);
        v.armL.localPosition = new Vector3(-0.26f, 1.50f, 0f);
        P(PrimitiveType.Capsule, v.armL, new Vector3(0f, -0.28f, 0f), new Vector3(0.13f, 0.26f, 0.13f), Quaternion.identity, clothM);
        P(PrimitiveType.Capsule, v.armL, new Vector3(0f, -0.56f, 0f), new Vector3(0.11f, 0.22f, 0.11f), Quaternion.identity, skinM);
        if (shield)
        {
            Material shieldM = Mat(cloth * 0.8f + new Color(0.15f, 0.13f, 0.1f), 0.2f);
            P(PrimitiveType.Cylinder, v.armL, new Vector3(0f, -0.52f, -0.16f), new Vector3(0.62f, 0.035f, 0.62f), Quaternion.Euler(90f, 0f, 0f), shieldM);
            P(PrimitiveType.Sphere, v.armL, new Vector3(0f, -0.52f, -0.20f), new Vector3(0.16f, 0.16f, 0.10f), Quaternion.identity, steelM);
        }

        v.manLegs = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float sx = i == 0 ? -0.12f : 0.12f;
            Transform leg = new GameObject("MLeg" + i).transform;
            leg.SetParent(man, false);
            leg.localPosition = new Vector3(sx, 0.88f, 0f);
            if (mounted) leg.localRotation = Quaternion.Euler(28f, 0f, i == 0 ? 66f : -66f);
            P(PrimitiveType.Capsule, leg, new Vector3(0f, -0.40f, 0f), new Vector3(0.16f, 0.38f, 0.16f), Quaternion.identity, clothDarkM);
            P(PrimitiveType.Capsule, leg, new Vector3(0f, -0.74f, 0f), new Vector3(0.14f, 0.32f, 0.14f), Quaternion.identity, bootM);
            v.manLegs[i] = leg;
        }
        return v;
    }
}
