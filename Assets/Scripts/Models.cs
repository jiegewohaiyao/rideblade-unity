using UnityEngine;

public class RiderView
{
    public Transform root;
    public Transform armR, armL;
    public Transform[] horseLegs;
    public Transform[] manLegs;
    public bool mounted;
    public bool hasShield;

    public void SetPose(float phase, float swingT, bool blocking)
    {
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

    public static Material Mat(Color c, float smooth = 0.12f, float metal = 0f)
    {
        Material m = new Material(Shader.Find("Standard"));
        m.color = c;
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
            Material horseM = Mat(horseCol, 0.25f);
            Material maneM = Mat(horseCol * 0.42f, 0.1f);
            P(PrimitiveType.Capsule, model, new Vector3(0f, 1.28f, 0.03f), new Vector3(0.62f, 0.95f, 0.60f), Quaternion.Euler(90f, 0f, 0f), horseM);
            P(PrimitiveType.Sphere, model, new Vector3(0f, 1.31f, 0.78f), new Vector3(0.80f, 0.82f, 0.78f), Quaternion.identity, horseM);
            P(PrimitiveType.Sphere, model, new Vector3(0f, 1.27f, -0.68f), new Vector3(0.72f, 0.76f, 0.72f), Quaternion.identity, horseM);
            P(PrimitiveType.Capsule, model, new Vector3(0f, 1.68f, -1.02f), new Vector3(0.30f, 0.48f, 0.30f), Quaternion.Euler(-48f, 0f, 0f), horseM);
            P(PrimitiveType.Capsule, model, new Vector3(0f, 2.06f, -1.40f), new Vector3(0.25f, 0.30f, 0.25f), Quaternion.Euler(60f, 0f, 0f), horseM);
            P(PrimitiveType.Capsule, model, new Vector3(-0.08f, 2.26f, -1.30f), new Vector3(0.06f, 0.11f, 0.06f), Quaternion.identity, horseM);
            P(PrimitiveType.Capsule, model, new Vector3(0.08f, 2.26f, -1.30f), new Vector3(0.06f, 0.11f, 0.06f), Quaternion.identity, horseM);
            P(PrimitiveType.Capsule, model, new Vector3(0f, 1.86f, -1.06f), new Vector3(0.13f, 0.40f, 0.13f), Quaternion.Euler(-48f, 0f, 0f), maneM);
            P(PrimitiveType.Capsule, model, new Vector3(0f, 1.24f, 1.10f), new Vector3(0.10f, 0.40f, 0.10f), Quaternion.Euler(35f, 0f, 0f), maneM);

            v.horseLegs = new Transform[4];
            float[] lx = { -0.26f, 0.26f, -0.26f, 0.26f };
            float[] lz = { -0.66f, -0.66f, 0.70f, 0.70f };
            for (int i = 0; i < 4; i++)
            {
                Transform leg = new GameObject("Leg" + i).transform;
                leg.SetParent(model, false);
                leg.localPosition = new Vector3(lx[i], 1.02f, lz[i]);
                P(PrimitiveType.Capsule, leg, new Vector3(0f, -0.50f, 0f), new Vector3(0.15f, 0.50f, 0.15f), Quaternion.identity, horseM);
                P(PrimitiveType.Cube, leg, new Vector3(0f, -1.00f, -0.02f), new Vector3(0.17f, 0.09f, 0.22f), Quaternion.identity, bootM);
                v.horseLegs[i] = leg;
            }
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
