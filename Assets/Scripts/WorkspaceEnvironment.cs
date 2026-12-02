using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public enum WorkspaceTheme
{
    Industrial,
    Science,
    Nature
}

public sealed class WorkspaceEnvironment : IDisposable
{
    private readonly Transform root;
    private readonly Shader shader;
    private readonly Texture2D universityLogo;
    private readonly List<Material> materials = new List<Material>();

    public WorkspaceEnvironment(WorkspaceTheme theme, Transform owner, Shader shader, Texture2D universityLogo)
    {
        this.shader = shader;
        this.universityLogo = universityLogo;
        root = new GameObject(theme + " – Arbeitsumgebung").transform;
        root.SetParent(owner, true);

        switch (theme)
        {
            case WorkspaceTheme.Industrial:
                BuildIndustrial();
                break;
            case WorkspaceTheme.Science:
                BuildScience();
                break;
            case WorkspaceTheme.Nature:
                BuildNature();
                break;
        }
    }

    private void BuildIndustrial()
    {
        Material concrete = Paint("Beton", 84, 88, 90);
        Material wall = Paint("Stahlpaneel", 67, 79, 88);
        Material frame = Paint("Stahlträger", 40, 49, 57);
        Material amber = Paint("Sicherheitsmarkierung", 222, 150, 54);
        Material lamp = Paint("Warmes Hallenlicht", 248, 213, 150, glowing: true);

        BuildRoom(concrete, wall);
        AddUniversitySign("TH Wildau – Metallschild", new Vector3(-1.7f, 2.47f, 5.75f), 2.32f, frame);
        foreach (float x in new[] { -2.81f, -0.59f })
        {
            Box("Schraubenkopf", amber, x, 2.90f, 5.681f, 0.036f, 0.036f, 0.015f);
            Box("Schraubenkopf", amber, x, 2.04f, 5.681f, 0.036f, 0.036f, 0.015f);
        }
        for (int i = -2; i <= 2; i++)
        {
            float z = i * 2.5f;
            Box("Querträger", frame, 0, 4.45f, z, 10, 0.22f, 0.25f);
            Box("Deckenleuchte", lamp, 0, 4.28f, z, 3.4f, 0.08f, 0.14f);
            foreach (int side in new[] { -1, 1 })
            {
                Box("Stahlstütze", frame, side * 4.8f, 2.25f, z, 0.26f, 4.5f, 0.32f);
                Box("Sicherheitslinie", amber, side * 2.1f, 0.006f, z, 0.09f, 0.012f, 1.8f);
            }
        }

        int firstWorkbenchPart = root.childCount;
        Box("Werkbankplatte", frame, -2.85f, 0.88f, 3.4f, 2.2f, 0.15f, 0.75f);
        Box("Werkbanksockel", wall, -2.85f, 0.42f, 3.4f, 2f, 0.84f, 0.68f);
        for (int i = 0; i < 3; i++)
        {
            Box("Schublade", concrete, -3.48f + i * 0.63f, 0.56f, 3.04f, 0.56f, 0.33f, 0.09f);
            Box("Griff", amber, -3.48f + i * 0.63f, 0.62f, 2.985f, 0.22f, 0.04f, 0.05f);
        }
        AddToolWall(frame, amber);
        var workbench = new GameObject("Werkbank an der linken Wand").transform;
        workbench.SetParent(root, false);
        workbench.localPosition = new Vector3(-2.85f, 0, 3.4f);
        while (root.GetChild(firstWorkbenchPart) != workbench)
            root.GetChild(firstWorkbenchPart).SetParent(workbench, true);
        workbench.SetLocalPositionAndRotation(new Vector3(-4.49f, 0, 1.25f), Quaternion.Euler(0, -90f, 0));

        AddLathe(frame, amber);
        AddToolCart(frame, amber);
        AddDrinkPallets();
        Box("Rolltor", frame, 1.7f, 1.75f, 5.89f, 3.3f, 3.5f, 0.14f);
        for (int i = 0; i < 11; i++)
            Box("Torlamelle", wall, 1.7f, 0.22f + i * 0.3f, 5.79f, 3.1f, 0.25f, 0.08f);
        for (int i = 0; i < 2; i++)
            Shape(PrimitiveType.Cylinder, "Leitung", amber, new Vector3(4.55f, 3.0f + i * 0.28f, 0),
                new Vector3(0.14f, 5.65f, 0.14f), new Vector3(90, 0, 0));
    }

    private void BuildScience()
    {
        Material floor = Paint("Graphitboden", 74, 100, 113);
        Material white = Paint("Keramik", 196, 219, 225);
        Material blue = Paint("Laborpaneel", 40, 87, 111);
        Material cyan = Paint("Lichtband", 83, 224, 242, glowing: true);
        Material dark = Paint("Displayglas", 22, 48, 62);

        BuildRoom(floor, white);
        AddUniversitySign("TH Wildau – Wandtafel", new Vector3(0, 3.54f, 5.75f), 2.52f, blue);
        Box("Lichtleiste unter Wandtafel", cyan, 0, 3.02f, 5.675f, 2.34f, 0.018f, 0.018f);
        for (int i = -2; i <= 2; i++)
        {
            float z = i * 2.3f;
            Box("Deckenpaneel", blue, 0, 4.41f, z, 8.6f, 0.16f, 0.65f);
            Box("Deckenlicht", cyan, 0, 4.30f, z, 7.6f, 0.04f, 0.08f);
            foreach (int side in new[] { -1, 1 })
            {
                Box("Wandmodul", blue, side * 4.88f, 1.65f, z, 0.12f, 2.65f, 1.8f);
                Box("Wandleuchte", cyan, side * 4.79f, 2.74f, z, 0.035f, 0.05f, 1.48f);
            }
        }

        for (int i = -1; i <= 1; i++)
        {
            float x = i * 2.7f;
            Box("Laborschrank", white, x, 0.52f, 4.96f, 2.4f, 1.04f, 0.85f);
            Box("Arbeitsplatte", blue, x, 1.04f, 4.96f, 2.45f, 0.12f, 0.9f);
            Box("Displayrahmen", blue, x, 2.2f, 5.73f, 2.3f, 1.45f, 0.2f);
            Box("Display", dark, x, 2.2f, 5.60f, 2.14f, 1.25f, 0.09f);
            for (int bar = 0; bar < 5; bar++)
            {
                float h = 0.18f + ((bar * 3 + i + 5) % 5) * 0.13f;
                Box("Diagrammbalken", cyan, x - 0.68f + bar * 0.34f, 1.75f + h * 0.5f,
                    5.545f, 0.17f, h, 0.02f);
            }
        }
        AddLabEquipment(white, dark, cyan);
        AddLabStorage(white, blue, cyan, dark);
        AddLabCans();
        Box("Bodenlicht links", cyan, -2.3f, 0.008f, 0, 0.048f, 0.016f, 10.5f);
        Box("Bodenlicht rechts", cyan, 2.3f, 0.008f, 0, 0.048f, 0.016f, 10.5f);
    }

    private void BuildRoom(Material floor, Material wall)
    {
        Box("Boden", floor, 0, -0.10f, 0, 10.4f, 0.2f, 12.4f);
        Box("Decke", wall, 0, 4.65f, 0, 10.4f, 0.2f, 12.4f);
        Box("Rückwand", wall, 0, 2.3f, 6, 10.4f, 4.6f, 0.2f);
        Box("Vorderwand", wall, 0, 2.3f, -6, 10.4f, 4.6f, 0.2f);
        Box("Seitenwand links", wall, -5, 2.3f, 0, 0.2f, 4.6f, 12);
        Box("Seitenwand rechts", wall, 5, 2.3f, 0, 0.2f, 4.6f, 12);
    }

    private void BuildNature()
    {
        Material grass = Paint("Wiese", 105, 146, 83);
        Material pale = Paint("Kies", 180, 169, 137);
        Material bark = Paint("Rinde", 105, 74, 51);
        Material leaves = Paint("Blattgrün", 67, 123, 73);
        Material lightLeaves = Paint("Helles Blattgrün", 110, 158, 76);
        Material stone = Paint("Stein", 123, 138, 132);
        Material hills = Paint("Ferner Hügel", 96, 136, 121);

        Box("Wiese", grass, 0, -0.12f, 0, 80, 0.24f, 80);
        Box("Holzpfosten links", bark, 0.96f, 0.83f, 4.13f, 0.12f, 1.66f, 0.13f);
        Box("Holzpfosten rechts", bark, 2.62f, 0.83f, 4.13f, 0.12f, 1.66f, 0.13f);
        AddUniversitySign("TH Wildau – Holzschild", new Vector3(1.79f, 1.52f, 4.01f), 2f, bark);
        Shape(PrimitiveType.Cylinder, "Kiesfläche", pale, new Vector3(0, 0.003f, 0),
            new Vector3(4.4f, 0.007f, 5.1f));
        for (int i = 0; i < 7; i++)
        {
            float z = 2.55f + i * 0.58f;
            Shape(PrimitiveType.Cylinder, "Trittstein", stone, new Vector3(0.3f * Mathf.Sin(i * 0.7f), 0.015f, z),
                new Vector3(0.66f, 0.025f, 0.39f), new Vector3(0, i * 27, 0));
        }

        AddForestRestArea(bark, leaves, lightLeaves);

        AddWoodlandDetails(bark, leaves, stone);
        AddWoodlandSurprise(bark);

        var random = new System.Random(28);
        for (int i = 0; i < 24; i++)
        {
            float angle = i * Mathf.PI * 2f / 24f + (float)random.NextDouble() * 0.18f;
            float distance = 5.3f + (float)random.NextDouble() * 5f;
            float x = Mathf.Cos(angle) * distance;
            float z = Mathf.Sin(angle) * distance;
            float h = 2f + (float)random.NextDouble() * 2.1f;
            Shape(PrimitiveType.Cylinder, "Baumstamm", bark, new Vector3(x, h * 0.36f, z),
                new Vector3(0.22f, h * 0.36f, 0.22f));
            Shape(PrimitiveType.Sphere, "Baumkrone", leaves, new Vector3(x, h * 0.8f, z),
                new Vector3(h * 0.66f, h * 0.62f, h * 0.61f));
            Shape(PrimitiveType.Sphere, "Laub", lightLeaves, new Vector3(x + 0.41f, h, z - 0.12f),
                new Vector3(h * 0.43f, h * 0.42f, h * 0.45f));
        }

        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3f;
            Shape(PrimitiveType.Sphere, "Hügel", hills,
                new Vector3(Mathf.Cos(angle) * 24f, -0.8f, Mathf.Sin(angle) * 24f),
                new Vector3(17 + i % 2 * 4, 5f + i % 3, 18));
            Shape(PrimitiveType.Sphere, "Fels", stone,
                new Vector3(Mathf.Cos(angle) * 3.5f, 0.07f, Mathf.Sin(angle) * 3.65f),
                new Vector3(0.75f, 0.37f, 0.55f), new Vector3(0, i * 43f, 0));
        }
    }

    private void AddLathe(Material frame, Material amber)
    {
        Material enamel = Paint("Drehbank Gehäuse", 64, 112, 101);
        Material steel = Paint("Drehbank Stahl", 170, 182, 185);
        const float z = 3.68f;

        Box("Drehbank Sockel", frame, 2.55f, 0.13f, z, 2.42f, 0.26f, 0.65f);
        foreach (float x in new[] { 1.69f, 3.41f })
            Box("Drehbank Standfuß", enamel, x, 0.53f, z, 0.57f, 0.67f, 0.60f);

        Box("Drehbank Maschinenbett", frame, 2.55f, 0.94f, z, 2.40f, 0.18f, 0.64f);
        foreach (float rail in new[] { z - 0.19f, z + 0.19f })
            Box("Drehbank Führungsschiene", steel, 2.65f, 1.04f, rail, 2.14f, 0.055f, 0.08f);

        Box("Spindelstock", enamel, 1.62f, 1.34f, z, 0.52f, 0.64f, 0.58f);
        var spindle = new GameObject("Drehbank Spindel").transform;
        spindle.SetParent(root, false);
        spindle.localPosition = new Vector3(1.96f, 1.36f, z);
        Shape(PrimitiveType.Cylinder, "Spannfutter", steel, spindle.localPosition,
            new Vector3(0.39f, 0.12f, 0.39f), new Vector3(0, 0, 90)).SetParent(spindle, true);
        Shape(PrimitiveType.Cylinder, "Werkstück in der Drehbank", steel, new Vector3(2.36f, 1.36f, z),
            new Vector3(0.15f, 0.31f, 0.15f), new Vector3(0, 0, 90)).SetParent(spindle, true);
        for (int i = 0; i < 3; i++)
        {
            Quaternion rotation = Quaternion.AngleAxis(i * 120f, Vector3.right);
            Vector3 jaw = spindle.localPosition + rotation * new Vector3(0.13f, 0.15f, 0);
            Shape(PrimitiveType.Cube, "Spannbacke", frame, jaw, new Vector3(0.07f, 0.09f, 0.07f),
                rotation.eulerAngles).SetParent(spindle, true);
        }

        root.gameObject.AddComponent<WorkspaceAmbientAnimation>().PlayLoop(progress =>
            spindle.localRotation = Quaternion.AngleAxis(Mathf.SmoothStep(0f, 1080f, progress), Vector3.right));

        Box("Reitstock", enamel, 3.40f, 1.23f, z, 0.47f, 0.42f, 0.47f);
        Shape(PrimitiveType.Cylinder, "Reitstockpinole", steel, new Vector3(3.05f, 1.36f, z),
            new Vector3(0.10f, 0.16f, 0.10f), new Vector3(0, 0, 90));

        Box("Werkzeugschlitten", enamel, 2.63f, 1.125f, z, 0.43f, 0.15f, 0.58f);
        Box("Werkzeughalter", frame, 2.63f, 1.25f, z - 0.19f, 0.18f, 0.11f, 0.18f);
        Shape(PrimitiveType.Cylinder, "Handrad", steel, new Vector3(2.63f, 1.11f, z - 0.32f),
            new Vector3(0.20f, 0.038f, 0.20f), new Vector3(90, 0, 0));

        Box("Bedienfeld der Drehbank", frame, 1.62f, 1.42f, z - 0.31f, 0.30f, 0.20f, 0.055f);
        Box("Schalter der Drehbank", amber, 1.65f, 1.41f, z - 0.345f, 0.09f, 0.07f, 0.022f);
    }

    private void AddToolCart(Material frame, Material amber)
    {
        Material red = Paint("Werkstattrot", 152, 56, 47);
        const float x = -4.23f;
        const float z = -0.96f;

        Box("Werkzeugwagen", red, x, 0.52f, z, 0.60f, 0.78f, 0.86f);
        Box("Ablage des Werkzeugwagens", frame, x, 0.94f, z, 0.68f, 0.08f, 0.93f);
        for (int i = 0; i < 4; i++)
        {
            float y = 0.26f + i * 0.15f;
            Box("Schublade des Werkzeugwagens", red, x + 0.312f, y, z, 0.045f, 0.125f, 0.76f);
            Box("Schubladengriff", amber, x + 0.346f, y + 0.02f, z, 0.035f, 0.033f, 0.29f);
        }
        foreach (float wheelZ in new[] { z - 0.31f, z + 0.31f })
            foreach (float wheelX in new[] { x - 0.21f, x + 0.21f })
                Shape(PrimitiveType.Cylinder, "Lenkrolle", frame, new Vector3(wheelX, 0.095f, wheelZ),
                    new Vector3(0.16f, 0.046f, 0.16f), new Vector3(0, 0, 90));

        Box("Werkzeugkoffer", amber, x, 1.07f, z + 0.08f, 0.38f, 0.18f, 0.52f);
        Box("Koffergriff", frame, x, 1.176f, z + 0.08f, 0.065f, 0.054f, 0.18f);
    }

    private void AddLabStorage(Material white, Material blue, Material cyan, Material dark)
    {
        const float x = 4.56f;
        const float z = 1.55f;

        Box("Laborregal Rückwand", blue, x + 0.30f, 1.35f, z, 0.09f, 2.22f, 1.55f);
        foreach (float edge in new[] { z - 0.74f, z + 0.74f })
            Box("Laborregal Seitenwand", white, x, 1.35f, edge, 0.63f, 2.22f, 0.08f);

        for (int shelf = 0; shelf < 4; shelf++)
            Box("Laborregal Ablage", white, x, 0.32f + shelf * 0.69f, z, 0.63f, 0.08f, 1.53f);

        for (int i = 0; i < 4; i++)
        {
            float itemZ = z - 0.49f + i * 0.29f;
            Box("Probenbox", i % 2 == 0 ? dark : blue, x - 0.08f, 0.53f, itemZ, 0.32f, 0.34f, 0.24f);
            Box("Probenbox Etikett", white, x - 0.248f, 0.56f, itemZ, 0.018f, 0.09f, 0.14f);

            float height = 0.12f + (i % 2) * 0.06f;
            Shape(PrimitiveType.Cylinder, "Laborflasche", cyan, new Vector3(x - 0.04f, 1.05f + height, itemZ),
                new Vector3(0.16f, height, 0.16f));
            Shape(PrimitiveType.Cylinder, "Laborflasche Verschluss", dark,
                new Vector3(x - 0.04f, 1.06f + height * 2f, itemZ),
                new Vector3(0.11f, 0.035f, 0.11f));
        }

        Box("Messgerät im Laborregal", white, x - 0.03f, 1.93f, z + 0.21f, 0.36f, 0.44f, 0.65f);
        Box("Messgerät Display", dark, x - 0.224f, 1.99f, z + 0.21f, 0.035f, 0.22f, 0.46f);
        Box("Messgerät Anzeige", cyan, x - 0.248f, 2.02f, z + 0.23f, 0.02f, 0.048f, 0.24f);
    }

    private void AddWoodlandDetails(Material bark, Material leaves, Material stone)
    {
        Material wood = Paint("Verwittertes Holz", 160, 118, 73);
        Material cutWood = Paint("Helles Stirnholz", 195, 148, 99);
        Material roof = Paint("Vogelhaus Dach", 117, 68, 47);

        for (int i = 0; i < 4; i++)
        {
            float x = -5.05f + i * 1.12f;
            Box("Zaunpfosten", bark, x, 0.55f, 5.30f, 0.14f, 1.10f, 0.15f);
            if (i < 3)
            {
                Box("Zaunlatte unten", wood, x + 0.56f, 0.34f, 5.23f, 1.11f, 0.12f, 0.09f);
                Box("Zaunlatte oben", wood, x + 0.56f, 0.77f, 5.23f, 1.11f, 0.12f, 0.09f);
            }
        }

        Box("Vogelhaus Pfosten", bark, -3.05f, 1.06f, 4.84f, 0.11f, 2.12f, 0.11f);
        Box("Vogelhaus", wood, -3.05f, 2.08f, 4.74f, 0.38f, 0.41f, 0.32f);
        Shape(PrimitiveType.Cube, "Vogelhaus Dach links", roof, new Vector3(-3.16f, 2.33f, 4.74f),
            new Vector3(0.30f, 0.052f, 0.43f), new Vector3(0, 0, 28));
        Shape(PrimitiveType.Cube, "Vogelhaus Dach rechts", roof, new Vector3(-2.94f, 2.33f, 4.74f),
            new Vector3(0.30f, 0.052f, 0.43f), new Vector3(0, 0, -28));
        Shape(PrimitiveType.Cylinder, "Vogelhaus Einflugloch", bark, new Vector3(-3.05f, 2.13f, 4.57f),
            new Vector3(0.12f, 0.009f, 0.12f), new Vector3(90, 0, 0));
        Box("Vogelhaus Sitzsteg", cutWood, -3.05f, 2.025f, 4.53f, 0.055f, 0.027f, 0.12f);
        AddBirdAnimation(new Vector3(-3.05f, 2.13f, 4.56f), wood);

        Shape(PrimitiveType.Cylinder, "Liegender Baumstamm", bark, new Vector3(3.60f, 0.24f, 5.00f),
            new Vector3(0.50f, 0.86f, 0.50f), new Vector3(0, 0, 90));
        Shape(PrimitiveType.Cylinder, "Schnittfläche des Baumstamms", cutWood, new Vector3(2.73f, 0.24f, 5.00f),
            new Vector3(0.43f, 0.02f, 0.43f), new Vector3(0, 0, 90));
        Shape(PrimitiveType.Sphere, "Moospolster auf dem Stamm", leaves, new Vector3(3.74f, 0.46f, 4.95f),
            new Vector3(0.89f, 0.12f, 0.32f));
        Shape(PrimitiveType.Sphere, "Stein am Weg", stone, new Vector3(1.15f, 0.10f, 5.22f),
            new Vector3(0.60f, 0.36f, 0.42f));
    }

    private void AddBirdAnimation(Vector3 perch, Material feathers)
    {
        Material breast = Paint("Rotkehlchen Brust", 215, 119, 67);
        var bird = new GameObject("Rotkehlchen").transform;
        bird.SetParent(root, false);
        bird.localPosition = perch;

        Shape(PrimitiveType.Sphere, "Vogelkörper", feathers, perch, new Vector3(0.12f, 0.13f, 0.19f)).SetParent(bird, true);
        Shape(PrimitiveType.Sphere, "Rote Brust", breast, perch + new Vector3(0, -0.015f, -0.053f),
            new Vector3(0.084f, 0.095f, 0.09f)).SetParent(bird, true);
        Shape(PrimitiveType.Sphere, "Vogelkopf", feathers, perch + new Vector3(0, 0.061f, -0.053f),
            new Vector3(0.09f, 0.09f, 0.09f)).SetParent(bird, true);
        Shape(PrimitiveType.Sphere, "Schnabel", breast, perch + new Vector3(0, 0.055f, -0.101f),
            new Vector3(0.024f, 0.022f, 0.048f)).SetParent(bird, true);

        Transform leftWing = Shape(PrimitiveType.Sphere, "Linker Flügel", feathers, perch + Vector3.left * 0.089f,
            new Vector3(0.16f, 0.025f, 0.10f));
        Transform rightWing = Shape(PrimitiveType.Sphere, "Rechter Flügel", feathers, perch + Vector3.right * 0.089f,
            new Vector3(0.16f, 0.025f, 0.10f));
        leftWing.SetParent(bird, true);
        rightWing.SetParent(bird, true);

        root.gameObject.AddComponent<WorkspaceAmbientAnimation>().PlayLoop(progress =>
        {
            bird.gameObject.SetActive(progress > 0f && progress < 1f);
            float arc = Mathf.Sin(progress * Mathf.PI);
            bird.localPosition = perch + new Vector3(Mathf.Sin(progress * 2f * Mathf.PI) * 0.24f * arc,
                0.32f * arc, -0.68f * arc);
            float flap = Mathf.Sin(progress * 30f * Mathf.PI) * 42f;
            leftWing.localRotation = Quaternion.Euler(0, 0, -flap);
            rightWing.localRotation = Quaternion.Euler(0, 0, flap);
        });
    }

    private void AddToolWall(Material frame, Material amber)
    {
        Material board = Paint("Lochwand", 106, 118, 123);
        Material steel = Paint("Werkzeugstahl", 184, 200, 207);
        Material grip = Paint("Roter Werkzeuggriff", 164, 61, 47);

        Box("Rahmen der Werkzeugwand", frame, -2.85f, 1.53f, 3.69f, 2.18f, 1.12f, 0.12f);
        Box("Werkzeugwand", board, -2.85f, 1.53f, 3.62f, 2.04f, 0.98f, 0.045f);
        for (int row = 0; row < 3; row++)
            for (int column = 0; column < 8; column++)
                Box("Lochmarkierung", frame, -3.73f + column * 0.25f, 1.14f + row * 0.39f,
                    3.594f, 0.035f, 0.035f, 0.009f);

        Box("Hammerstiel", amber, -3.55f, 1.49f, 3.53f, 0.10f, 0.53f, 0.075f);
        Box("Hammergriff", grip, -3.55f, 1.31f, 3.526f, 0.115f, 0.22f, 0.09f);
        Box("Hammerkopf", steel, -3.55f, 1.78f, 3.53f, 0.35f, 0.12f, 0.1f);

        Box("Sägeblatt", steel, -2.68f, 1.67f, 3.542f, 0.55f, 0.17f, 0.045f);
        for (int tooth = 0; tooth < 7; tooth++)
            Shape(PrimitiveType.Cube, "Sägezahn", steel, new Vector3(-2.91f + tooth * 0.078f, 1.585f, 3.542f),
                new Vector3(0.042f, 0.042f, 0.034f), new Vector3(0, 0, 45f));
        foreach (float y in new[] { 1.59f, 1.75f })
            Box("Sägegriff Querstrebe", grip, -3.02f, y, 3.526f, 0.23f, 0.055f, 0.07f);
        Box("Sägegriff", grip, -3.12f, 1.67f, 3.526f, 0.055f, 0.18f, 0.07f);

        for (int i = 0; i < 3; i++)
        {
            float x = -2.26f + i * 0.13f;
            float y = 1.29f + i * 0.055f;
            Shape(PrimitiveType.Cylinder, "Schraubendrehergriff", i == 1 ? grip : amber,
                new Vector3(x, y, 3.52f), new Vector3(0.075f, 0.086f, 0.075f));
            Shape(PrimitiveType.Cylinder, "Schraubendreherklinge", steel,
                new Vector3(x, y + 0.17f, 3.52f), new Vector3(0.03f, 0.10f, 0.03f));
        }
    }

    private void AddLabEquipment(Material shell, Material dark, Material cyan)
    {
        Material sample = Paint("Bernsteinfarbene Proben", 232, 158, 68);

        Box("Mikroskop Sockel", dark, -2.75f, 1.14f, 4.86f, 0.62f, 0.08f, 0.45f);
        Box("Mikroskop Stativ", shell, -2.75f, 1.38f, 5.02f, 0.135f, 0.43f, 0.14f);
        Box("Mikroskoparm", shell, -2.75f, 1.59f, 4.88f, 0.15f, 0.15f, 0.36f);
        Box("Objekttisch", dark, -2.75f, 1.30f, 4.81f, 0.35f, 0.045f, 0.26f);
        Box("Objektträger", cyan, -2.75f, 1.331f, 4.79f, 0.16f, 0.016f, 0.07f);
        Shape(PrimitiveType.Cylinder, "Objektiv", dark, new Vector3(-2.75f, 1.47f, 4.74f),
            new Vector3(0.09f, 0.09f, 0.09f));
        Shape(PrimitiveType.Cylinder, "Okular", dark, new Vector3(-2.75f, 1.70f, 4.73f),
            new Vector3(0.13f, 0.14f, 0.13f), new Vector3(-32f, 0, 0));

        Box("Probenständer Sockel", shell, 0.55f, 1.14f, 4.76f, 0.69f, 0.08f, 0.24f);
        Box("Probenständer Halterung", dark, 0.55f, 1.28f, 4.76f, 0.69f, 0.075f, 0.23f);
        for (int i = 0; i < 5; i++)
        {
            float x = 0.30f + i * 0.125f;
            Shape(PrimitiveType.Cylinder, "Probenröhrchen", i % 2 == 0 ? cyan : sample,
                new Vector3(x, 1.36f, 4.76f), new Vector3(0.075f, 0.16f, 0.075f));
            Shape(PrimitiveType.Cylinder, "Röhrchendeckel", shell,
                new Vector3(x, 1.52f, 4.76f), new Vector3(0.09f, 0.035f, 0.09f));
        }

        Box("Analysegerät", shell, 2.72f, 1.32f, 4.88f, 0.82f, 0.44f, 0.48f);
        Box("Bedienfeld", dark, 2.72f, 1.38f, 4.63f, 0.66f, 0.22f, 0.038f);
        Box("Statusanzeige Hintergrund", dark, 2.58f, 1.394f, 4.604f, 0.29f, 0.085f, 0.02f);
        Transform meter = Box("Messanzeige", cyan, 2.48f, 1.394f, 4.591f, 0.045f, 0.046f, 0.008f);
        root.gameObject.AddComponent<WorkspaceAmbientAnimation>().PlayLoop(progress =>
        {
            float strength = Mathf.Sin(progress * Mathf.PI);
            float width = Mathf.Lerp(0.045f, 0.26f, strength);
            meter.localScale = new Vector3(width, 0.046f, 0.008f);
            meter.localPosition = new Vector3(2.4575f + width * 0.5f, 1.394f, 4.591f);
        });
        Box("Starttaste", sample, 2.94f, 1.394f, 4.604f, 0.08f, 0.08f, 0.02f);
    }

    private void AddForestRestArea(Material bark, Material leaves, Material lightLeaves)
    {
        Material timber = Paint("Bankholz", 171, 125, 76);
        Material flowers = Paint("Wiesenblüten", 237, 187, 77);
        const float benchX = -2.25f;
        const float benchZ = 3.05f;

        foreach (float x in new[] { benchX - 0.65f, benchX + 0.65f })
        {
            Box("Bankfuß", bark, x, 0.22f, benchZ, 0.15f, 0.44f, 0.45f);
            Box("Lehnenstütze", bark, x, 0.60f, benchZ + 0.20f, 0.095f, 0.59f, 0.09f);
        }
        for (int i = 0; i < 3; i++)
            Box("Sitzlatte", timber, benchX, 0.46f, benchZ + (i - 1) * 0.14f, 1.65f, 0.07f, 0.12f);
        for (int i = 0; i < 2; i++)
            Box("Rückenlehne", timber, benchX, 0.68f + i * 0.145f, benchZ + 0.14f, 1.65f, 0.12f, 0.065f);

        foreach (Vector3 patch in new[] { new Vector3(-1.25f, 0, 3.9f), new Vector3(2.85f, 0, 3.6f) })
        {
            Shape(PrimitiveType.Sphere, "Farnpolster", leaves, patch + Vector3.up * 0.09f,
                new Vector3(0.78f, 0.23f, 0.52f));
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 2.4f;
                Vector3 stem = patch + new Vector3(Mathf.Cos(angle) * 0.3f, 0.16f, Mathf.Sin(angle) * 0.22f);
                Shape(PrimitiveType.Cylinder, "Blütenstiel", lightLeaves, stem, new Vector3(0.026f, 0.15f, 0.026f));
                Shape(PrimitiveType.Sphere, "Wiesenblüte", flowers, stem + Vector3.up * 0.15f,
                    new Vector3(0.12f, 0.07f, 0.12f));
            }
        }
    }

    private void AddLabCans()
    {
        Material white = Paint("Ultra-Dose", 240, 240, 236);
        Material aluminum = Paint("Aluminium", 162, 174, 183);
        AddUltraCan(new Vector3(-3.50f, 1.10f, 4.73f), -16f, white, aluminum);
        AddUltraCan(new Vector3(3.32f, 1.10f, 5.01f), 18f, white, aluminum);
        AddUltraCan(new Vector3(4.32f, 1.74f, 1.04f), 90f, white, aluminum);
    }

    private void AddDrinkPallets()
    {
        Material pallet = Paint("Blaue Lagerpalette", 47, 86, 105);
        Material wrap = Paint("Weiße Tray-Verpackung", 217, 222, 226);
        Material rim = Paint("Aluminium", 158, 171, 181);
        Material white = Paint("Ultra-Dose", 240, 240, 236);

        foreach (float x in new[] { 2.1f, 3.4f })
        {
            const float z = -4.72f;
            int tiers = x < 3f ? 5 : 3;
            for (int slat = -2; slat <= 2; slat++)
                Box("Palettenbrett", pallet, x + slat * 0.21f, 0.11f, z, 0.18f, 0.055f, 0.77f);
            for (int runner = -1; runner <= 1; runner++)
                Box("Palettenkufe", pallet, x + runner * 0.42f, 0.047f, z, 0.12f, 0.09f, 0.69f);

            for (int level = 0; level < tiers; level++)
                for (int column = 0; column < 2; column++)
                {
                    float trayX = x + (column - 0.5f) * 0.49f + (level % 2) * 0.015f;
                    float bottom = 0.138f + level * 0.185f;
                    bool open = level == tiers - 1 && column == 0;
                    float height = open ? 0.058f : 0.182f;
                    Box("Monster Energy Ultra Tray", wrap, trayX, bottom + height * 0.5f, z, 0.48f, height, 0.60f);
                    AddUltraLabel(new Vector3(trayX, bottom + height * 0.5f, z + 0.302f), 180f,
                        open ? 0.26f : 0.33f, height * 0.80f, multiline: !open);

                    if (open)
                        for (int row = 0; row < 2; row++)
                            for (int can = 0; can < 4; can++)
                                AddUltraCan(new Vector3(trayX + (can - 1.5f) * 0.088f,
                                    bottom + 0.033f, z + 0.12f + row * 0.09f), 180f, white, rim, row == 1);
                }
        }
    }

    private void AddWoodlandSurprise(Material bark)
    {
        Material wood = Paint("Waldpicknick Holz", 160, 114, 70);
        Material red = Paint("Waldpilz Hut", 172, 56, 46);
        Material cream = Paint("Waldpilz Stiel", 244, 227, 202);
        Material white = Paint("Ultra-Dose", 240, 240, 236);
        Material aluminum = Paint("Aluminium", 162, 174, 183);
        const float x = -2.65f;
        const float z = -3.85f;

        Shape(PrimitiveType.Cylinder, "Baumstumpf", bark, new Vector3(x, 0.15f, z), new Vector3(0.59f, 0.15f, 0.56f));
        Shape(PrimitiveType.Cylinder, "Stirnholz", wood, new Vector3(x, 0.306f, z), new Vector3(0.54f, 0.008f, 0.51f));
        for (int row = 0; row < 3; row++)
            for (int tile = 0; tile < 3; tile++)
                Box("Picknickdecke", (tile + row) % 2 == 0 ? red : cream,
                    x - 0.12f + tile * 0.079f, 0.315f, z - 0.08f + row * 0.079f, 0.079f, 0.006f, 0.079f);

        AddUltraCan(new Vector3(x - 0.06f, 0.318f, z - 0.025f), -150f, white, aluminum);
        AddUltraCan(new Vector3(x + 0.08f, 0.318f, z + 0.02f), -126f, white, aluminum);

        for (int i = 0; i < 3; i++)
        {
            float mushroomX = x - 0.41f + i * 0.17f;
            float mushroomZ = z + 0.34f + (i % 2) * 0.12f;
            float height = 0.12f + 0.032f * i;
            Shape(PrimitiveType.Cylinder, "Pilzstiel", cream, new Vector3(mushroomX, height * 0.5f, mushroomZ),
                new Vector3(0.048f, height * 0.5f, 0.048f));
            Shape(PrimitiveType.Sphere, "Pilzhut", red, new Vector3(mushroomX, height, mushroomZ),
                new Vector3(0.15f, 0.085f, 0.15f));
        }
    }

    private void AddUltraCan(Vector3 bottom, float yaw, Material white, Material aluminum, bool label = true)
    {
        Shape(PrimitiveType.Cylinder, "Monster Energy Ultra", white, bottom + Vector3.up * 0.080f,
            new Vector3(0.067f, 0.074f, 0.067f));
        Shape(PrimitiveType.Cylinder, "Dosenboden", aluminum, bottom + Vector3.up * 0.005f,
            new Vector3(0.061f, 0.005f, 0.061f));
        Shape(PrimitiveType.Cylinder, "Dosendeckel", aluminum, bottom + Vector3.up * 0.154f,
            new Vector3(0.060f, 0.006f, 0.060f));
        Box("Dosenlasche", white, bottom.x, bottom.y + 0.163f, bottom.z, 0.017f, 0.005f, 0.028f);

        if (label)
        {
            Vector3 front = Quaternion.Euler(0, yaw, 0) * Vector3.back;
            AddUltraLabel(bottom + Vector3.up * 0.081f + front * 0.035f, yaw, 0.057f, 0.105f, multiline: true);
        }
    }

    private void AddUltraLabel(Vector3 position, float yaw, float width, float height, bool multiline)
    {
        const float unitsPerMeter = 1000f;
        var labelObject = new GameObject("Monster Energy Ultra Aufdruck", typeof(TextMeshPro));
        Transform labelTransform = labelObject.transform;
        labelTransform.SetParent(root, false);
        labelTransform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        labelTransform.localScale = Vector3.one / unitsPerMeter;

        var label = labelObject.GetComponent<TextMeshPro>();
        label.rectTransform.sizeDelta = new Vector2(width, height) * unitsPerMeter;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(24, 33, 38, 255);
        label.enableAutoSizing = true;
        label.fontSizeMin = 2f;
        label.fontSizeMax = 90f;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = multiline
            ? "<b><i><size=195%>M</size></i>\nMONSTER</b>\n<color=#156887>ENERGY</color>\nULTRA"
            : "<b>MONSTER</b> <color=#156887>ULTRA</color>";
    }

    private void AddUniversitySign(string name, Vector3 position, float width, Material frame)
    {
        if (universityLogo == null)
            return;

        float logoWidth = width - 0.36f;
        float logoHeight = logoWidth * universityLogo.height / universityLogo.width;
        float signHeight = logoHeight + 0.25f;

        Box(name, frame, position.x, position.y, position.z, width, signHeight, 0.12f);
        Material face = Paint("Helle Schildfläche", 249, 249, 245, glowing: true);
        Box("Schildfläche", face, position.x, position.y, position.z - 0.064f,
            width - 0.085f, signHeight - 0.085f, 0.008f);

        const float unitsPerMeter = 1000f;
        var artwork = new GameObject("TH Wildau Logo", typeof(RectTransform), typeof(Canvas), typeof(RawImage));
        var rect = (RectTransform)artwork.transform;
        rect.SetParent(root, false);
        rect.localPosition = position - Vector3.forward * 0.072f;
        rect.localScale = Vector3.one / unitsPerMeter;
        rect.sizeDelta = new Vector2(logoWidth, logoHeight) * unitsPerMeter;

        artwork.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var image = artwork.GetComponent<RawImage>();
        image.texture = universityLogo;
        image.raycastTarget = false;
    }

    private Material Paint(string name, byte r, byte g, byte b, bool glowing = false)
    {
        var material = new Material(shader) { name = name };
        Color color = new Color32(r, g, b, 255);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Emission", glowing ? 1f : 0f);

        materials.Add(material);
        return material;
    }

    private Transform Box(string name, Material material, float x, float y, float z, float w, float h, float d)
    {
        return Shape(PrimitiveType.Cube, name, material, new Vector3(x, y, z), new Vector3(w, h, d));
    }

    private Transform Shape(PrimitiveType type, string name, Material material, Vector3 position, Vector3 size,
        Vector3 rotation = default)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        shape.name = name;
        Collider collider = shape.GetComponent<Collider>();
        collider.enabled = false;
        UnityEngine.Object.Destroy(collider);
        shape.transform.SetParent(root, false);
        shape.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(rotation));
        shape.transform.localScale = size;
        var renderer = shape.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return shape.transform;
    }

    public void Dispose()
    {
        if (root != null)
            UnityEngine.Object.Destroy(root.gameObject);

        foreach (Material material in materials)
            UnityEngine.Object.Destroy(material);
    }
}
