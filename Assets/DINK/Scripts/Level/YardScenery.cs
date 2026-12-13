using UnityEngine;

public sealed class YardScenery : MonoBehaviour
{
    private Material steel, blue, rust, yellow, ivory, rubber, lamp;

    private void Awake()
    {
        steel = Paint("Gunmetal", new Color(.24f, .25f, .27f));
        blue = Paint("Container blue", new Color(.13f, .33f, .47f));
        rust = Paint("Oxide red", new Color(.56f, .20f, .12f));
        yellow = Paint("Safety yellow", new Color(.91f, .57f, .14f));
        ivory = Paint("Faded paint", new Color(.78f, .76f, .63f));
        rubber = Paint("Tire rubber", new Color(.10f, .10f, .10f));
        lamp = Paint("Amber fixture", new Color(1f, .76f, .38f));
        lamp.EnableKeyword("_EMISSION");
        lamp.SetColor("_EmissionColor", new Color(1.3f, .75f, .30f));
    }

    internal void Decorate(Transform room, int kind, Transform module)
    {
        switch (kind)
        {
            case -1:
                DecorateDispatch(room);
                break;
            case 0:
                DecorateScrapyard(room, module);
                break;
            case 1:
                DetailContainer(module, "Container A", blue);
                DetailContainer(module, "Container B", rust);
                break;
            case 2:
                DetailRamp(module);
                break;
        }
    }

    internal void DetailWall(Transform room, Vector3 inside, Vector3 along, float width)
    {
        Quaternion facing = Quaternion.LookRotation(along);
        Box(room, "Wall sill", inside + Vector3.up * .28f, new Vector3(.08f, .24f, width), steel, facing);
        Box(room, "Wall cap", inside + Vector3.up * 4.23f, new Vector3(.10f, .23f, width), steel, facing);
        for (float offset = -width * .5f + .35f; offset < width * .5f; offset += 2.65f)
        {
            Vector3 point = inside + along * offset;
            Box(room, "Steel wall rib", point + Vector3.up * 2.22f, new Vector3(.12f, 3.85f, .18f), steel, facing);
        }
    }

    private void DecorateDispatch(Transform room)
    {
        // The sale pad is on the south side, which has no connecting doorway.
        Box(room, "Recycling hopper", new Vector3(-3.1f, .66f, -6.9f), new Vector3(2.7f, 1.32f, .82f), rust);
        Box(room, "Receiving lip", new Vector3(-3.1f, 1.37f, -6.87f), new Vector3(2.83f, .18f, .94f), yellow);
        Box(room, "Work bench", new Vector3(3f, .52f, -6.95f), new Vector3(2.5f, 1.04f, .64f), blue);
        Box(room, "Work surface", new Vector3(3f, 1.08f, -6.95f), new Vector3(2.62f, .12f, .75f), ivory);
        Box(room, "Tool wall", new Vector3(3f, 1.77f, -7.12f), new Vector3(2.5f, 1.18f, .12f), steel);
        for (int slot = 0; slot < 5; slot++)
            Box(room, "Hanging tool", new Vector3(2.2f + slot * .4f, 1.87f, -7.02f),
                new Vector3(.075f, .34f, .05f), ivory, Quaternion.Euler(0f, 0f, 13f));
        for (int slot = -1; slot <= 1; slot++)
        {
            Box(room, "Garage lamp", new Vector3(slot * 3f, 3.16f, -7.05f), new Vector3(.92f, .15f, .22f), lamp);
            Box(room, "Garage beam", new Vector3(slot * 3f, 3.48f, -6.9f), new Vector3(.15f, .24f, .85f), steel);
        }
        for (int side = -1; side <= 1; side += 2)
            Box(room, "Receiving lane paint", new Vector3(side * 2.18f, .013f, -4.55f),
                new Vector3(.10f, .018f, 3.25f), yellow);
    }

    private void DecorateScrapyard(Transform room, Transform module)
    {
        // Mount the gantry above the existing walls and keep the driveable floor open.
        Box(module, "Scrapyard overhead gantry", new Vector3(0f, 4.92f, 0f), new Vector3(14.9f, .46f, .54f), steel);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(module, "Gantry column", new Vector3(side * 7.30f, 2.48f, 0f),
                new Vector3(.28f, 4.96f, .58f), steel);
            for (int mark = -2; mark <= 2; mark++)
                Box(module, "Salvage lane paint", new Vector3(side * 3.9f, .013f, mark * 2.1f),
                    new Vector3(.11f, .018f, 1.15f), yellow);
        }
        for (int slot = -6; slot <= 6; slot += 2)
            Box(module, "Gantry warning paint", new Vector3(slot, 4.92f, -.282f),
                new Vector3(.48f, .34f, .02f), yellow, Quaternion.Euler(0f, 0f, -20f));
        Box(module, "Gantry trolley", new Vector3(-2.7f, 4.64f, 0f), new Vector3(.8f, .36f, .78f), yellow);
        Box(module, "Gantry hoist", new Vector3(-2.7f, 4.03f, 0f), new Vector3(.10f, 1.02f, .10f), steel);
        Box(module, "Gantry grab", new Vector3(-2.7f, 3.49f, 0f), new Vector3(.65f, .22f, .52f), rust);

        // No doors reach this corner, even when an opening is offset.
        for (int index = 0; index < 4; index++)
        {
            Vector3 point = new(6.35f + index % 2 * .48f, .22f + index * .23f, 6.55f);
            Piece(room, "Discarded tire", PrimitiveType.Cylinder, point,
                new Vector3(.71f, .12f, .71f), rubber, Quaternion.Euler(index * 7f, 0f, 0f));
            Box(room, "Discarded beam", new Vector3(6.45f, .21f + index * .13f, 5.8f),
                new Vector3(.29f, .14f, .88f), index % 2 == 0 ? rust : steel, Quaternion.Euler(0f, index * 28f, 0f));
        }
    }

    private void DetailContainer(Transform module, string name, Material shell)
    {
        Transform container = module.Find(name);
        if (container == null)
            return;

        container.GetComponent<Renderer>().sharedMaterial = shell;
        Vector3 center = container.localPosition;
        Vector3 size = container.localScale;
        Box(module, "Upper stacked container", center + Vector3.up * size.y, size, shell);
        for (int tier = 0; tier < 2; tier++)
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 face = center + new Vector3(side * (size.x * .5f + .025f), size.y * tier, 0f);
            for (int rib = -5; rib <= 5; rib++)
                Box(module, "Container rib", face + Vector3.forward * (.59f * rib),
                    new Vector3(.05f, size.y * .88f, .075f), steel);
            Box(module, "Container frame", face + Vector3.up * (size.y * .47f),
                new Vector3(.09f, .13f, size.z), steel);
            if (tier == 0)
                Box(module, "Container identification stripe", face + Vector3.right * (.038f * side),
                    new Vector3(.015f, .23f, 1.24f), ivory, Quaternion.Euler(26f, 0f, 0f));
        }
    }

    private void DetailRamp(Transform module)
    {
        Transform ramp = module.Find("Ramp");
        if (ramp == null)
            return;

        ramp.GetComponent<Renderer>().sharedMaterial = steel;
        Vector3 size = ramp.localScale;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 edge = new(side * (size.x * .5f - .085f), size.y * .5f + .015f, 0f);
            Box(module, "Ramp edge paint", ramp.localPosition + ramp.localRotation * edge,
                new Vector3(.13f, .025f, size.z), yellow, ramp.localRotation);
        }
        Transform barrier = module.Find("Load Barrier");
        if (barrier == null)
            return;

        barrier.GetComponent<Renderer>().sharedMaterial = rust;
        for (int stripe = -2; stripe <= 2; stripe++)
            Box(module, "Loading barrier stripe", barrier.localPosition + new Vector3(-.32f, 0f, stripe * .46f),
                new Vector3(.02f, .58f, .16f), yellow, Quaternion.Euler(28f, 0f, 0f));
    }

    private static Material Paint(string name, Color color)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", .22f);
        return material;
    }

    private static void Box(Transform parent, string name, Vector3 point, Vector3 size, Material material,
        Quaternion? rotation = null)
    {
        Piece(parent, name, PrimitiveType.Cube, point, size, material, rotation ?? Quaternion.identity);
    }

    private static void Piece(Transform parent, string name, PrimitiveType shape, Vector3 point, Vector3 size,
        Material material, Quaternion rotation)
    {
        GameObject piece = GameObject.CreatePrimitive(shape);
        piece.name = name;
        Collider collider = piece.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        piece.transform.SetParent(parent, false);
        piece.transform.SetLocalPositionAndRotation(point, rotation);
        piece.transform.localScale = size;
        piece.GetComponent<Renderer>().sharedMaterial = material;
    }

    private void OnDestroy()
    {
        foreach (Material material in new[] { steel, blue, rust, yellow, ivory, rubber, lamp })
            Destroy(material);
    }
}

