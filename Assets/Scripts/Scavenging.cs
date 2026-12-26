using System.Collections.Generic;
using UnityEngine;

// Handles openable containers inside enterable buildings: looking for the nearest one,
// rolling its loot once, animating drawers/doors and ejecting the found items as real pickups.
public sealed class Scavenging : MonoBehaviour
{
    public static Scavenging Instance { get; private set; }
    public LootContainer Focus { get; private set; }
    public string Hint { get; private set; } = "";
    public bool Indoors { get; private set; }
    public IReadOnlyList<LootContainer> Containers => containers;

    RoadGame game;
    RoadTrade trade;
    readonly List<LootContainer> containers = new List<LootContainer>();
    float nextScan, nextContainerScan;

    void Prime(LootContainer c)
    {
        if (c.lid)
        {
            c.lidBasePos = c.lid.localPosition;
            c.lidBaseRot = c.lid.localRotation;
        }
        c.primed = true;
        containers.Add(c);
    }

    public void Setup(RoadGame g)
    {
        Instance = this;
        game = g;
        trade = g.GetComponent<RoadTrade>();
        foreach (var c in FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            Prime(c);
    }

    // Districts are instantiated after Start, so new containers are picked up while driving.
    void Rescan()
    {
        nextContainerScan = Time.time + 1.2f;
        foreach (var c in FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (!c.primed) Prime(c);
    }

    static readonly int[][] Tables =
    {
        // 抽屉: mixed junk
        new[] { 1, 1, 1, 2, 5, 5, 3, 4, 0 },
        // 冰箱: mostly food
        new[] { 5, 5, 5, 5, 2 },
        // 橱柜: household
        new[] { 5, 5, 1, 3, 4, 0 },
        // 药柜: medical
        new[] { 2, 2, 2, 2, 5, 1 },
        // 工具箱: parts
        new[] { 1, 1, 3, 3, 0, 4 },
        // 木箱: anything
        new[] { 1, 2, 3, 4, 5, 0, 5 },
        // 货架: store stock
        new[] { 5, 5, 4, 1, 2, 5 },
        // 储物柜: personal
        new[] { 2, 1, 5, 4, 3 },
    };

    static int[] Roll(LootContainer c)
    {
        var rng = new System.Random(Mathf.RoundToInt(c.transform.position.x * 73f) * 397 ^ Mathf.RoundToInt(c.transform.position.z * 91f) * 7919 ^ (c.kind + 3) * 104729);
        if(c.kind==8)return new[]{rng.Next(3)==0?0:1};
        var table = Tables[Mathf.Clamp(c.kind, 0, Tables.Length - 1)];
        int count = c.kind == 6 || c.kind == 5 ? rng.Next(1, 4) : rng.Next(0, 3);
        if (c.kind == 3 && count == 0) count = 1;
        if (c.kind == 1 && count == 0 && rng.NextDouble() < .6) count = 1;
        var result = new List<int>();
        for (int i = 0; i < count; i++) result.Add(table[rng.Next(table.Length)]);
        return result.ToArray();
    }

    void Open(LootContainer c)
    {
        c.searched = true;
        c.loot = Roll(c);
        Vector3 forward = game.person.position - c.transform.position;
        if(c.name=="Supply desk")forward=-c.transform.forward;
        forward.y = 0;
        if (forward.sqrMagnitude < .01f) forward = -c.transform.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        int spawned = 0;
        var names = new List<string>();
        for (int i = 0; i < c.loot.Length; i++)
        {
            float side = (i - (c.loot.Length - 1) * .5f) * .52f;
            Vector3 pos = c.transform.position + forward * Random.Range(.85f, 1.15f) + right * (side + Random.Range(-.08f, .08f));
            if (!trade.SpawnLoot(c.loot[i], pos, forward))
            {
                pos = game.person.position + forward * .55f + right * side;
                if (!trade.SpawnLoot(c.loot[i], pos, forward)) continue;
            }
            spawned++;
            names.Add(RoadTrade.GoodsNames[c.loot[i]]);
        }
        Ambience.Instance?.Play(c.slide ? Ambience.Sfx.Door : Ambience.Sfx.Click, .5f, c.slide ? .9f : 1.2f);
        game.GetComponent<DriveSim>().MakeNoise(2.2f);
        if (spawned == 0) game.Notice($"打开{c.label} · 空的");
        else game.Notice($"搜出：{string.Join("、", names)}");
    }

    public bool TryUse(RoadGame g, bool pressed)
    {
        var c = Focus;
        if (c == null || c.searched || g.Carrying || g.driving || g.inside || g.HoldingNozzle) return false;
        if (pressed){
            g.person.GetComponent<RoadMotion>().Reach(c.lid?c.lid.position:c.transform.position+Vector3.up*.8f);
            Open(c);
        }
        return true;
    }

    void Update()
    {
        if (!game) return;
        if (Time.time >= nextContainerScan) Rescan();
        float dt = Time.deltaTime;
        if (dt > 0)
        {
            foreach (var c in containers)
            {
                float target = c.searched ? 1f : 0f;
                if (Mathf.Approximately(c.openT, target)) continue;
                c.openT = Mathf.MoveTowards(c.openT, target, dt * 3.2f);
                if (!c.lid) continue;
                float k = Mathf.SmoothStep(0, 1, c.openT);
                if (c.slide) c.lid.localPosition = c.lidBasePos + c.openOffset * k;
                else
                {
                    Vector3 axis = c.hingeAxis == 0 ? Vector3.right : Vector3.up;
                    c.lid.localRotation = c.lidBaseRot * Quaternion.AngleAxis(c.openAngle * c.hingeSign * k, axis);
                }
            }
        }
        if (game.hp <= 0 || Time.timeScale <= 0)
        {
            Hint = "";
            return;
        }
        if (Time.time >= nextScan)
        {
            nextScan = Time.time + .1f;
            RefreshFocus();
            // A roof slab overhead means the player is sheltered indoors.
            Indoors = false;
            if (!game.driving && !game.inside)
            {
                Vector3 origin = game.person.position + Vector3.up * .9f;
                if (Physics.Raycast(origin, Vector3.up, out var hit, 5.5f, 1 << 8, QueryTriggerInteraction.Ignore) &&
                    hit.collider.bounds.size.x > 3.5f && hit.collider.bounds.size.z > 3.5f)
                    Indoors = true;
            }
        }
        Hint = Focus != null && !Focus.searched && !game.driving && !game.inside && !game.Carrying && !game.HoldingNozzle && game.hp > 0
            ? $"F 打开{Focus.label}搜刮" : "";
    }

    void RefreshFocus()
    {
        Focus = null;
        if (game.driving || game.inside || game.Carrying || game.HoldingNozzle || game.person == null) return;
        Vector3 feet = game.person.position;
        float best = 2.35f;
        LootContainer found = null;
        foreach (var c in containers)
        {
            Vector3 delta = c.transform.position - feet;
            if(Mathf.Abs(delta.y)>2.05f)continue;
            delta.y = 0;
            float d = delta.magnitude;
            if (d >= best) continue;
            // Prefer containers the player is facing or standing close to.
            Vector3 eye = feet + Vector3.up * 1.25f;
            Vector3 target = c.transform.position + Vector3.up * .35f;
            if (Physics.Linecast(eye, target, out var hit, (1 << 8) | (1 << 9), QueryTriggerInteraction.Ignore) &&
                hit.collider.transform != c.transform && !hit.collider.transform.IsChildOf(c.transform))
                continue;
            found = c;
            best = d;
        }
        Focus = found;
    }
}
