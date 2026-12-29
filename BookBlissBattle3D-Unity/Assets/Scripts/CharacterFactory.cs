using System.Collections.Generic;
using UnityEngine;

namespace BookBlissBattle3D
{
    /// <summary>
    /// Builds a 3D soldier from primitives so the project opens and plays with
    /// zero imported assets. Replace these parts with AI-generated models later
    /// using the prompts in README.md; gameplay code does not depend on the mesh.
    /// The gun sits in two hands: rear hand on the grip, support hand under the
    /// handguard, and bullets leave from the muzzle transform.
    /// </summary>
    public static class CharacterFactory
    {
        static Material Mat(Color color)
        {
            Material m = new Material(Shader.Find("Standard"));
            m.color = color;
            m.SetFloat("_Glossiness", 0.25f);
            return m;
        }

        static GameObject Part(PrimitiveType type, string name, Transform parent,
            Vector3 localPosition, Vector3 localScale, Color color, Vector3 euler = default(Vector3))
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<Renderer>().material = Mat(color);
            return go;
        }

        public static Combatant CreateSoldier(string displayName, TeamId team, bool isPlayer, Color teamColor)
        {
            GameObject root = new GameObject(displayName);
            CharacterController controller = root.AddComponent<CharacterController>();
            controller.height = 1.72f;
            controller.radius = 0.36f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.45f;
            controller.slopeLimit = 55f;

            // Capsule hitbox so swept bullets register body hits.
            CapsuleCollider hitbox = root.AddComponent<CapsuleCollider>();
            hitbox.height = 1.72f;
            hitbox.radius = 0.37f;
            hitbox.center = new Vector3(0f, 0.9f, 0f);
            hitbox.isTrigger = true;

            Combatant combatant = root.AddComponent<Combatant>();

            GameObject model = new GameObject("Model");
            model.transform.SetParent(root.transform, false);
            combatant.ModelRoot = model.transform;

            Color uniform = Color.Lerp(teamColor, new Color(0.32f, 0.36f, 0.28f), 0.45f);
            Color dark = new Color(0.16f, 0.17f, 0.19f);
            Color skin = new Color(0.72f, 0.5f, 0.36f);
            List<Renderer> teamRenderers = new List<Renderer>();

            // Legs pivot at the hip so they can swing while running.
            GameObject legL = new GameObject("LegLeft");
            legL.transform.SetParent(model.transform, false);
            legL.transform.localPosition = new Vector3(0f, 0.82f, 0.14f);
            Part(PrimitiveType.Cube, "Thigh", legL.transform, new Vector3(0f, -0.24f, 0f),
                new Vector3(0.2f, 0.5f, 0.2f), uniform);
            Part(PrimitiveType.Cube, "Boot", legL.transform, new Vector3(0.07f, -0.76f, 0f),
                new Vector3(0.34f, 0.14f, 0.22f), dark);
            combatant.LegLeft = legL.transform;

            GameObject legR = new GameObject("LegRight");
            legR.transform.SetParent(model.transform, false);
            legR.transform.localPosition = new Vector3(0f, 0.82f, -0.14f);
            Part(PrimitiveType.Cube, "Thigh", legR.transform, new Vector3(0f, -0.24f, 0f),
                new Vector3(0.2f, 0.5f, 0.2f), uniform);
            Part(PrimitiveType.Cube, "Boot", legR.transform, new Vector3(0.07f, -0.76f, 0f),
                new Vector3(0.34f, 0.14f, 0.22f), dark);
            combatant.LegRight = legR.transform;

            // Torso, vest and belt.
            GameObject torso = Part(PrimitiveType.Cube, "Torso", model.transform,
                new Vector3(0f, 1.12f, 0f), new Vector3(0.46f, 0.62f, 0.56f), uniform);
            teamRenderers.Add(torso.GetComponent<Renderer>());
            Part(PrimitiveType.Cube, "Vest", model.transform, new Vector3(0.1f, 1.14f, 0f),
                new Vector3(0.3f, 0.48f, 0.6f), dark);
            Part(PrimitiveType.Cube, "Belt", model.transform, new Vector3(0f, 0.84f, 0f),
                new Vector3(0.48f, 0.12f, 0.58f), dark);

            // Jetpack: twin tanks on the back.
            Part(PrimitiveType.Cylinder, "JetTankL", model.transform, new Vector3(-0.36f, 1.18f, 0.16f),
                new Vector3(0.2f, 0.42f, 0.2f), new Color(0.55f, 0.6f, 0.66f));
            Part(PrimitiveType.Cylinder, "JetTankR", model.transform, new Vector3(-0.36f, 1.18f, -0.16f),
                new Vector3(0.2f, 0.42f, 0.2f), new Color(0.55f, 0.6f, 0.66f));
            Part(PrimitiveType.Cube, "JetNozzle", model.transform, new Vector3(-0.36f, 0.72f, 0f),
                new Vector3(0.24f, 0.16f, 0.42f), dark);

            // Head and helmet.
            Part(PrimitiveType.Sphere, "Head", model.transform, new Vector3(0.02f, 1.62f, 0f),
                Vector3.one * 0.42f, skin);
            GameObject helmet = Part(PrimitiveType.Sphere, "Helmet", model.transform,
                new Vector3(-0.02f, 1.7f, 0f), new Vector3(0.5f, 0.38f, 0.5f), uniform);
            teamRenderers.Add(helmet.GetComponent<Renderer>());
            Part(PrimitiveType.Cube, "Visor", model.transform, new Vector3(0.2f, 1.64f, 0f),
                new Vector3(0.12f, 0.1f, 0.34f), new Color(0.08f, 0.1f, 0.14f));

            // Aim pivot at the shoulder: gun and both arms rotate together.
            GameObject aimPivot = new GameObject("AimPivot");
            aimPivot.transform.SetParent(model.transform, false);
            aimPivot.transform.localPosition = new Vector3(0.12f, 1.32f, 0f);
            combatant.AimPivot = aimPivot.transform;

            GameObject gun = Part(PrimitiveType.Cube, "Gun", aimPivot.transform,
                new Vector3(0.42f, 0f, 0f), new Vector3(0.9f, 0.13f, 0.13f), dark);
            combatant.GunBody = gun;
            Part(PrimitiveType.Cube, "Magazine", aimPivot.transform, new Vector3(0.34f, -0.17f, 0f),
                new Vector3(0.11f, 0.3f, 0.1f), dark, new Vector3(0f, 0f, 12f));
            Part(PrimitiveType.Cube, "Stock", aimPivot.transform, new Vector3(-0.12f, -0.03f, 0f),
                new Vector3(0.3f, 0.16f, 0.12f), new Color(0.3f, 0.22f, 0.16f));
            Part(PrimitiveType.Cube, "Sight", aimPivot.transform, new Vector3(0.42f, 0.13f, 0f),
                new Vector3(0.16f, 0.1f, 0.08f), dark);

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(aimPivot.transform, false);
            muzzle.transform.localPosition = new Vector3(0.92f, 0f, 0f);
            combatant.Muzzle = muzzle.transform;

            // Rear arm down to the grip, support arm forward under the handguard.
            Part(PrimitiveType.Cube, "ArmRear", aimPivot.transform, new Vector3(-0.02f, -0.2f, 0.2f),
                new Vector3(0.16f, 0.5f, 0.16f), uniform, new Vector3(0f, 0f, -28f));
            Part(PrimitiveType.Sphere, "HandRear", aimPivot.transform, new Vector3(0.14f, -0.1f, 0.08f),
                Vector3.one * 0.17f, skin);
            GameObject armSupport = Part(PrimitiveType.Cube, "ArmSupport", aimPivot.transform,
                new Vector3(0.34f, -0.22f, -0.18f), new Vector3(0.15f, 0.52f, 0.15f), uniform,
                new Vector3(0f, 0f, -52f));
            combatant.ArmSupport = armSupport.transform;
            Part(PrimitiveType.Sphere, "HandSupport", aimPivot.transform, new Vector3(0.58f, -0.1f, -0.04f),
                Vector3.one * 0.17f, skin);

            combatant.TeamRenderers = teamRenderers.ToArray();
            combatant.Init(displayName, team, isPlayer, teamColor);
            combatant.EquipWeapon(1);
            return combatant;
        }
    }
}
