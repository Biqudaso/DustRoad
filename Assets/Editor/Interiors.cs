using UnityEngine;
using UnityEditor;

// Editor-side builder for enterable buildings. Every building is a shell of solid wall
// pieces with a real doorway (no collider across the opening), a roof collider for
// shelter detection, interior lamps and LootContainer furniture that can be opened in game.
public static partial class RoadScene
{
    static readonly string[] ScrapProps = { "Tuft", "Shale", "Ruts", "Tree", "Snag", "Saguaro", "Bramble", "Ivy" };

    static void ClearFootprint(float x, float z, float w, float d)
    {
        for (int i = scenery.childCount - 1; i >= 0; i--)
        {
            var child = scenery.GetChild(i);
            bool scrap = false;
            foreach (var n in ScrapProps) if (child.name == n) { scrap = true; break; }
            if (!scrap) continue;
            var p = child.position;
            if (Mathf.Abs(p.x - x) < w * .5f && Mathf.Abs(p.z - z) < d * .5f)
                Object.DestroyImmediate(child.gameObject);
        }
    }

    static Transform Piece(Transform parent, string name, Vector3 pos, Vector3 size, string color, bool solid = false)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = Paint(color);
        if (solid)
        {
            obj.layer = 8;
            obj.AddComponent<BoxCollider>();
        }
        return obj.transform;
    }

    static void AddLamp(Transform parent, string name, Vector3 localPos, string hex, float range, float intensity)
    {
        var lamp = LightAt(name, parent, localPos, ColorOf(hex), range, intensity);
        lamp.shadows = LightShadows.None;
    }

    static void InteriorSign(Transform root, string text, Vector3 localPos, float yRot, float scale, string tint)
    {
        var sign = new GameObject("Sign " + text).AddComponent<TextMesh>();
        sign.transform.SetParent(root, false);
        sign.transform.localPosition = localPos;
        sign.transform.localRotation = Quaternion.Euler(0, yRot, 0);
        sign.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        sign.GetComponent<MeshRenderer>().sharedMaterial = Surface("Sign", "Road/ShopSign");
        sign.anchor = TextAnchor.MiddleCenter;
        sign.fontStyle = FontStyle.Bold;
        sign.fontSize = 80;
        sign.characterSize = scale;
        sign.color = ColorOf(tint);
        sign.text = text;
    }

    // ------------------------------------------------------------- container builders
    static LootContainer NewLoot(Transform root, int kind, string label, Vector3 pos, float yaw)
    {
        var go = new GameObject("Loot " + label);
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        go.layer = 8;
        var c = go.AddComponent<LootContainer>();
        c.kind = kind;
        c.label = label;
        return c;
    }

    static Transform Lid(Transform parent, string name, Vector3 localPos)
    {
        var lid = new GameObject(name).transform;
        lid.SetParent(parent, false);
        lid.localPosition = localPos;
        return lid;
    }

    static LootContainer DrawerUnit(Transform root, Vector3 pos, float yaw, float w, string label)
    {
        var c = NewLoot(root, 0, label, pos, yaw);
        var t = c.transform;
        var box = t.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, .43f, 0);
        box.size = new Vector3(w, .86f, .5f);
        Piece(t, "Carcass", new Vector3(0, .43f, -.05f), new Vector3(w, .8f, .42f), "6d4f34");
        Piece(t, "Top", new Vector3(0, .86f, 0), new Vector3(w + .06f, .05f, .54f), "4e3a2a");
        var lid = Lid(t, "Drawer bank", new Vector3(0, .5f, .2f));
        Piece(lid, "Front upper", new Vector3(0, 0, .02f), new Vector3(w - .1f, .31f, .05f), "9a7450");
        Piece(lid, "Pull upper", new Vector3(0, .02f, .065f), new Vector3(.26f, .045f, .05f), "2c2926");
        Piece(lid, "Front lower", new Vector3(0, -.36f, .02f), new Vector3(w - .1f, .31f, .05f), "9a7450");
        Piece(lid, "Pull lower", new Vector3(0, -.34f, .065f), new Vector3(.26f, .045f, .05f), "2c2926");
        c.lid = lid;
        c.slide = true;
        c.openOffset = new Vector3(0, 0, .34f);
        return c;
    }

    static LootContainer FridgeUnit(Transform root, Vector3 pos, float yaw, float h, string label, string color = "c6cfca")
    {
        var c = NewLoot(root, 1, label, pos, yaw);
        var t = c.transform;
        var box = t.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, h * .5f, 0);
        box.size = new Vector3(.78f, h, .68f);
        Piece(t, "Cabinet", new Vector3(0, h * .5f, -.03f), new Vector3(.72f, h - .04f, .58f), color);
        Piece(t, "Base", new Vector3(0, .045f, 0), new Vector3(.76f, .09f, .66f), "33393c");
        Piece(t, "Division", new Vector3(0, h * .7f, .27f), new Vector3(.72f, .035f, .025f), "5d6769");
        var lid = Lid(t, "Fridge door", new Vector3(-.37f, .07f, .275f));
        Piece(lid, "Door", new Vector3(.375f, (h - .12f) * .5f, 0), new Vector3(.73f, h - .14f, .06f), color);
        Piece(lid, "Handle", new Vector3(.67f, h * .5f, .05f), new Vector3(.04f, .4f, .05f), "454e52");
        c.lid = lid;
        c.hingeAxis = 1;
        c.hingeSign = -1f;
        c.openAngle = 108f;
        return c;
    }

    static LootContainer CabinetUnit(Transform root, Vector3 pos, float yaw, float w, float h, string body, string label, int kind)
    {
        var c = NewLoot(root, kind, label, pos, yaw);
        var t = c.transform;
        var box = t.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, h * .5f, 0);
        box.size = new Vector3(w, h, .52f);
        Piece(t, "Carcass", new Vector3(0, h * .5f, -.04f), new Vector3(w, h - .06f, .42f), body);
        Piece(t, "Top", new Vector3(0, h - .02f, 0), new Vector3(w + .06f, .055f, .56f), "43362b");
        Piece(t, "Plinth", new Vector3(0, .05f, 0), new Vector3(w + .02f, .1f, .52f), "3b332c");
        var lid = Lid(t, "Cabinet door", new Vector3(-w * .5f + .02f, .08f, .215f));
        Piece(lid, "Door", new Vector3(w * .5f - .04f, (h - .14f) * .5f, 0), new Vector3(w - .1f, h - .18f, .055f), Lighten(body, 1.15f));
        Piece(lid, "Handle", new Vector3(w - .16f, h * .5f, .05f), new Vector3(.045f, .2f, .05f), "2c2926");
        c.lid = lid;
        c.hingeAxis = 1;
        c.hingeSign = -1f;
        c.openAngle = 104f;
        return c;
    }

    static string Lighten(string hex, float k)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var col);
        col = new Color(Mathf.Clamp01(col.r * k), Mathf.Clamp01(col.g * k), Mathf.Clamp01(col.b * k));
        return ColorUtility.ToHtmlStringRGB(col);
    }

    static LootContainer MedCabinet(Transform root, Vector3 pos, float yaw, float w, float h, string label)
    {
        var c = NewLoot(root, 3, label, pos, yaw);
        var t = c.transform;
        var box = t.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, h * .5f, 0);
        box.size = new Vector3(w, h, .3f);
        Piece(t, "Cabinet", new Vector3(0, h * .5f, -.03f), new Vector3(w, h, .22f), "cfd3c8");
        Piece(t, "Cross bar", new Vector3(0, h * .5f, .085f), new Vector3(w * .42f, .11f, .02f), "b23c30");
        Piece(t, "Cross post", new Vector3(0, h * .5f, .088f), new Vector3(.11f, h * .58f, .02f), "b23c30");
        var lid = Lid(t, "Medicine door", new Vector3(-w * .5f + .01f, 0, .115f));
        Piece(lid, "Door", new Vector3(w * .5f - .02f, h * .5f, 0), new Vector3(w - .04f, h - .04f, .05f), "e3e2d6");
        Piece(lid, "Window", new Vector3(w * .5f - .02f, h * .62f, .03f), new Vector3(w * .5f, h * .3f, .02f), "86b6b3");
        Piece(lid, "Handle", new Vector3(w - .1f, h * .45f, .05f), new Vector3(.035f, .14f, .04f), "5a6366");
        c.lid = lid;
        c.hingeAxis = 1;
        c.hingeSign = -1f;
        c.openAngle = 110f;
        return c;
    }

    static LootContainer BoxUnit(Transform root, Vector3 pos, float yaw, int kind, string label, string color, float w, float h, float d)
    {
        var c = NewLoot(root, kind, label, pos, yaw);
        var t = c.transform;
        var box = t.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, h * .5f, 0);
        box.size = new Vector3(w, h, d);
        Piece(t, "Box", new Vector3(0, h * .5f - .02f, 0), new Vector3(w, h - .04f, d), color);
        Piece(t, "Band", new Vector3(0, h * .5f - .02f, 0), new Vector3(w + .02f, .06f, d + .02f), "3b3b3b");
        var lid = Lid(t, "Lid hinge", new Vector3(0, h - .02f, -d * .5f + .02f));
        Piece(lid, "Lid", new Vector3(0, .03f, d * .5f - .02f), new Vector3(w + .04f, .07f, d - .02f), Lighten(color, 1.15f));
        Piece(lid, "Latch", new Vector3(0, .02f, d - .05f), new Vector3(.14f, .1f, .04f), "c9b071");
        c.lid = lid;
        c.hingeAxis = 0;
        c.hingeSign = -1f;
        c.openAngle = 100f;
        return c;
    }

    static LootContainer ShelfUnit(Transform root, Vector3 pos, float yaw, float w, float h = 1.95f)
    {
        var c = NewLoot(root, 6, "货架", pos, yaw);
        var t = c.transform;
        var box = t.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, h * .5f, 0);
        box.size = new Vector3(w, h, .5f);
        Piece(t, "Back", new Vector3(0, h * .5f, -.22f), new Vector3(w, h, .05f), "4c5658");
        foreach (float sx in new[] { -w * .5f + .04f, w * .5f - .04f })
            Piece(t, "Upright", new Vector3(sx, h * .5f, 0), new Vector3(.08f, h, .5f), "3f484a");
        float[] levels = { .22f, .72f, 1.22f, 1.74f };
        string[] goods = { "b8543e", "d8c690", "6d9a94", "c98a3e", "8d9a6e", "b9b3a0" };
        for (int i = 0; i < levels.Length; i++)
        {
            Piece(t, "Board", new Vector3(0, levels[i], 0), new Vector3(w - .1f, .05f, .48f), "596467");
            int seed = Mathf.RoundToInt(Mathf.Abs(pos.x * 13f + pos.z * 7f + i * 5f));
            var rng = new System.Random(seed);
            if (i == levels.Length - 1) continue;
            float cursor = -w * .5f + .16f;
            while (cursor < w * .5f - .3f)
            {
                if (rng.NextDouble() < .22) { cursor += .26f; continue; }
                float bw = .16f + (float)rng.NextDouble() * .2f, bh = .18f + (float)rng.NextDouble() * .16f, bd = .26f + (float)rng.NextDouble() * .1f;
                Piece(t, "Goods", new Vector3(cursor + bw * .5f, levels[i] + .03f + bh * .5f, .02f + (float)(rng.NextDouble() - .5) * .08f),
                    new Vector3(bw, bh, bd), goods[rng.Next(goods.Length)]);
                cursor += bw + .05f;
            }
        }
        return c;
    }

    static LootContainer LockerUnit(Transform root, Vector3 pos, float yaw, string label = "储物柜")
    {
        var c = CabinetUnit(root, pos, yaw, .72f, 1.86f, "56676e", label, 7);
        return c;
    }

    // ------------------------------------------------------------------ shells
    static Transform Enterable(string name, string signText, float x, float z, float yaw, float W, float D, float H,
        string wall, string trim, string signTint, int layout)
    {
        ClearFootprint(x, z, W + 1.2f, D + 1.2f);
        var root = new GameObject("Enterable " + name).transform;
        root.SetParent(scenery, false);
        root.position = new Vector3(x, Relief.Height(x, z), z);
        root.rotation = Quaternion.Euler(0, yaw, 0);
        float t = .3f;
        Piece(root, "Floor", new Vector3(0, .015f, 0), new Vector3(W - t, .03f, D - t), "6d675c");
        Piece(root, "Wall back", new Vector3(0, H * .5f, D * .5f - t * .5f), new Vector3(W, H, t), wall, true);
        Piece(root, "Wall left", new Vector3(-W * .5f + t * .5f, H * .5f, 0), new Vector3(t, H, D - 2 * t), wall, true);
        Piece(root, "Wall right", new Vector3(W * .5f - t * .5f, H * .5f, 0), new Vector3(t, H, D - 2 * t), wall, true);
        // Front wall: two solid piers and a lintel leave a 1.7 m doorway with no collider in it.
        float segment = W * .5f - .85f;
        Piece(root, "Wall front L", new Vector3(-(W * .5f + .85f) * .5f, H * .5f, -D * .5f + t * .5f), new Vector3(segment, H, t), wall, true);
        Piece(root, "Wall front R", new Vector3((W * .5f + .85f) * .5f, H * .5f, -D * .5f + t * .5f), new Vector3(segment, H, t), wall, true);
        Piece(root, "Wall lintel", new Vector3(0, (H + 2.2f) * .5f, -D * .5f + t * .5f), new Vector3(1.7f, H - 2.2f, t), wall, true);
        // Roof carries a collider so interior detection can raycast upwards.
        Piece(root, "Roof", new Vector3(0, H + .14f, 0), new Vector3(W + .5f, .28f, D + .5f), trim, true);
        Piece(root, "Parapet", new Vector3(0, H + .37f, -D * .5f - .05f), new Vector3(W + .5f, .22f, .24f), trim);
        Piece(root, "Ceiling beam", new Vector3(0, H - .1f, 0), new Vector3(W - .5f, .16f, .22f), trim);
        Piece(root, "Door post L", new Vector3(-.9f, 1.12f, -D * .5f - .02f), new Vector3(.14f, 2.24f, .4f), trim);
        Piece(root, "Door post R", new Vector3(.9f, 1.12f, -D * .5f - .02f), new Vector3(.14f, 2.24f, .4f), trim);
        Piece(root, "Door header", new Vector3(0, 2.26f, -D * .5f - .02f), new Vector3(1.94f, .16f, .42f), trim);
        Piece(root, "Threshold", new Vector3(0, .03f, -D * .5f - .55f), new Vector3(2.3f, .06f, 1.1f), "8a8375");
        Piece(root, "Skirt", new Vector3(0, .22f, -D * .5f - .025f), new Vector3(W + .04f, .44f, .1f), trim);
        foreach (float wx in new[] { -2.7f, 2.7f })
        {
            if (Mathf.Abs(wx) + 1.0f > W * .5f - .5f) continue;
            Piece(root, "Window frame", new Vector3(wx, 1.62f, -D * .5f - .04f), new Vector3(1.3f, 1.05f, .08f), trim);
            Piece(root, "Window glass", new Vector3(wx, 1.62f, -D * .5f - .085f), new Vector3(1.12f, .87f, .03f), "263338");
            Piece(root, "Window bar", new Vector3(wx, 1.62f, -D * .5f - .105f), new Vector3(.05f, .9f, .03f), trim);
        }
        Piece(root, "Ceiling lamp", new Vector3(0, H - .2f, 0), new Vector3(.5f, .07f, .5f), "f6dca4");
        bool big = W > 10f;
        AddLamp(root, "Interior lamp", new Vector3(0, H - .5f, 0), "ffd8a0", big ? 13f : 10.5f, 1.75f);
        AddLamp(root, "Porch lamp", new Vector3(0, 2.55f, -D * .5f - .55f), "ffcb84", 6.5f, 1.5f);
        InteriorSign(root, signText, new Vector3(0, H - .24f, -D * .5f - .2f), 0f, signText.Length > 3 ? .1f : .125f, signTint);

        float back = D * .5f - .56f, front = -D * .5f;
        float left = -W * .5f, right = W * .5f;
        if (layout == 0)
        {
            ShelfUnit(root, new Vector3(-3.3f, 0, back), 0f, 2.4f);
            ShelfUnit(root, new Vector3(-.4f, 0, back), 0f, 2.4f);
            ShelfUnit(root, new Vector3(2.9f, 0, back), 0f, 2.4f);
            FridgeUnit(root, new Vector3(right - .66f, 0, back - .5f), -90f, 1.75f, "冷藏柜");
            FridgeUnit(root, new Vector3(right - .66f, 0, back - 1.5f), -90f, 1.75f, "冷藏柜", "d5d8cc");
            DrawerUnit(root, new Vector3(left + .68f, 0, front + 1.7f), 90f, 1.35f, "收银抽屉");
            DrawerUnit(root, new Vector3(1.3f, 0, front + 1.1f), 0f, 1.0f, "柜台抽屉");
            BoxUnit(root, new Vector3(-1.7f, 0, back - 1.7f), 24f, 5, "木箱", "7a6042", .86f, .56f, .6f);
        }
        else if (layout == 1)
        {
            MedCabinet(root, new Vector3(-2.9f, 1.05f, D * .5f - .48f), 180f, 1.05f, .76f, "药柜");
            MedCabinet(root, new Vector3(-1.55f, 1.05f, D * .5f - .48f), 180f, 1.05f, .76f, "药柜");
            MedCabinet(root, new Vector3(-.2f, 1.05f, D * .5f - .48f), 180f, 1.05f, .76f, "药柜");
            MedCabinet(root, new Vector3(right - .46f, 1.1f, D * .5f - 2.1f), -90f, .95f, .72f, "急救药柜");
            FridgeUnit(root, new Vector3(right - .66f, 0, back - 1.0f), -90f, 1.75f, "药品冷藏柜");
            DrawerUnit(root, new Vector3(left + .68f, 0, front + 1.6f), 90f, 1.3f, "诊疗抽屉");
            CabinetUnit(root, new Vector3(left + .52f, 0, D * .5f - 1.7f), 90f, 1.25f, 1.86f, "78858a", "文件柜", 2);
            BoxUnit(root, new Vector3(2.4f, 0, back - 1.5f), -18f, 5, "医疗箱", "b9b6a6", .8f, .5f, .55f);
        }
        else if (layout == 2)
        {
            DrawerUnit(root, new Vector3(left + .68f, 0, D * .5f - 1.6f), 90f, 1.25f, "五斗柜");
            DrawerUnit(root, new Vector3(1.75f, 0, back), 180f, 1.15f, "床头柜");
            FridgeUnit(root, new Vector3(right - .66f, 0, front + 1.3f), -90f, 1.7f, "冰箱");
            CabinetUnit(root, new Vector3(-2.3f, 0, back), 180f, 1.5f, 1.95f, "7c5a3c", "碗柜", 2);
            BoxUnit(root, new Vector3(right - .7f, 0, back - 1.35f), -90f, 4, "工具箱", "a54335", .82f, .46f, .46f);
            MedCabinet(root, new Vector3(3.05f, 1.12f, D * .5f - .48f), 180f, .86f, .68f, "小药柜");
            BoxUnit(root, new Vector3(-1.5f, 0, front + 1.25f), 15f, 5, "木箱", "7a6042", .8f, .55f, .58f);
        }
        else
        {
            ShelfUnit(root, new Vector3(-3.5f, 0, back), 0f, 2.5f);
            ShelfUnit(root, new Vector3(-.7f, 0, back), 0f, 2.5f);
            BoxUnit(root, new Vector3(2.3f, 0, back + .1f), 180f, 4, "工具箱", "a54335", .82f, .46f, .46f);
            BoxUnit(root, new Vector3(3.45f, 0, back + .1f), 180f, 4, "工具箱", "8f4a33", .82f, .46f, .46f);
            LockerUnit(root, new Vector3(right - .5f, 0, D * .5f - 2.1f), -90f, "储物柜");
            LockerUnit(root, new Vector3(right - .5f, 0, D * .5f - 3.0f), -90f, "储物柜");
            DrawerUnit(root, new Vector3(left + .68f, 0, front + 1.7f), 90f, 1.35f, "工具抽屉");
            BoxUnit(root, new Vector3(-1.9f, 0, .2f), 28f, 5, "零件箱", "6b6256", .9f, .6f, .62f);
            BoxUnit(root, new Vector3(1.9f, 0, front + 1.25f), -14f, 5, "木箱", "7a6042", .86f, .56f, .6f);
        }
        return root;
    }

    static void EnterableRow(float x)
    {
        Enterable("诊所", "诊 所", x - 13f, 16.5f, 0f, 10f, 7.4f, 3.05f, "aba492", "5c574e", "ceeeed", 1);
        Enterable("杂货铺", "杂货铺", x, 16.9f, 0f, 11f, 8f, 3.2f, "988c6e", "5a4f42", "fbad44", 0);
        Enterable("民居", "民 居", x + 13f, 16.4f, 0f, 9.5f, 7.2f, 2.95f, "956347", "57493d", "f0d9a8", 2);
    }

    // Flat sandstone shelves in the desert belt: burrowers cannot feel tires through rock.
    static void SandstoneOutcrops()
    {
        int k = 0;
        foreach (var r in WorldPlan.Rocks)
        {
            float ang = 18f + (k++) * 23f;
            Box("Sandstone shelf", new Vector3(r.x, .04f, r.y), new Vector3(14f, .16f, 11f), "a08063").rotation = Quaternion.Euler(0, ang, 0);
            Box("Sandstone ledge", new Vector3(r.x + .6f, .11f, r.y - .4f), new Vector3(9.6f, .16f, 7.8f), "8f7460").rotation = Quaternion.Euler(0, ang + 14, 0);
            Box("Sandstone cap", new Vector3(r.x - .4f, .18f, r.y + .3f), new Vector3(5.6f, .14f, 4.8f), "a68a70").rotation = Quaternion.Euler(0, ang - 11, 0);
        }
    }

    static void Interiors()
    {
        // Roadside service stop right at the start of the eastern highway.
        Enterable("路边便利店", "便利店", 62f, 15.8f, 0f, 10.5f, 7.6f, 3.1f, "988c6e", "57483c", "fbad44", 0);
        Enterable("修车铺", "修车铺", 96f, -16.4f, 180f, 11.5f, 8.4f, 3.3f, "756e60", "3f4749", "ceeeed", 3);
        Enterable("林中诊所", "诊 所", 262f, -16.6f, 180f, 10f, 7.4f, 3.05f, "aba492", "5c574e", "ceeeed", 1);
        SandstoneOutcrops();
    }
}
