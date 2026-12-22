using UnityEngine;

// Marker placed by the world builder on every openable drawer, fridge, cabinet, toolbox and shelf.
public sealed class LootContainer : MonoBehaviour
{
    public int kind;              // 0 抽屉 1 冰箱 2 橱柜 3 药柜 4 工具箱 5 木箱 6 货架 7 储物柜
    public string label = "抽屉";
    public Transform lid;         // animated leaf, null for open shelves
    public bool slide;            // drawers slide out, hinged doors rotate
    public Vector3 openOffset = new Vector3(0, 0, .42f);
    public float openAngle = 100f;
    public int hingeAxis = 1;     // 0 X, 1 Y
    public float hingeSign = 1f;

    [System.NonSerialized] public bool searched;
    [System.NonSerialized] public float openT;
    [System.NonSerialized] public int[] loot;
    [System.NonSerialized] public Vector3 lidBasePos;
    [System.NonSerialized] public Quaternion lidBaseRot;
    [System.NonSerialized] public bool primed;
}
