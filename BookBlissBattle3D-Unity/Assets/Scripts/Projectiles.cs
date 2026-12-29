using UnityEngine;

namespace BookBlissBattle3D
{
    /// <summary>
    /// A bullet is swept as a segment every step, so fast shots stop exactly on
    /// the first ground, barrier, platform or soldier they touch and can never
    /// tunnel through cover between frames.
    /// </summary>
    public class Bullet : MonoBehaviour
    {
        Combatant owner;
        Vector3 direction;
        float speed;
        float damage;
        float remainingRange;

        public static void Spawn(Combatant owner, Vector3 origin, Vector3 direction,
            float speed, float damage, float range, Color tracerColor)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Bullet";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = origin;
            go.transform.localScale = new Vector3(0.55f, 0.055f, 0.055f);
            go.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up) *
                                    Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            Shader shader = Shader.Find("Unlit/Color");
            Material mat = new Material(shader);
            mat.color = tracerColor;
            go.GetComponent<Renderer>().material = mat;

            Bullet bullet = go.AddComponent<Bullet>();
            bullet.owner = owner;
            bullet.direction = direction.normalized;
            bullet.speed = speed;
            bullet.damage = damage;
            bullet.remainingRange = range;
        }

        void Update()
        {
            float step = speed * Time.deltaTime;
            step = Mathf.Min(step, remainingRange);
            Vector3 from = transform.position;
            Vector3 to = from + direction * step;

            RaycastHit[] hits = Physics.RaycastAll(from, direction, step + 0.05f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null) continue;
                Combatant target = hit.collider.GetComponentInParent<Combatant>();
                if (target != null && target == owner) continue;
                if (hit.collider.isTrigger && target == null) continue;

                transform.position = hit.point;
                if (target != null && !target.Dead)
                    target.TakeDamage(damage, owner);
                else
                    Effects.Impact(hit.point);
                Destroy(gameObject);
                return;
            }

            transform.position = to;
            remainingRange -= step;
            if (remainingRange <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>Thrown grenade: real arc, bounce, roll, fuse, and blast damage
    /// that is blocked by cover through a line-of-sight check.</summary>
    public class Grenade : MonoBehaviour
    {
        Combatant owner;
        float fuse = 2.1f;
        bool exploded;

        public static void Spawn(Combatant owner, Vector3 origin, Vector3 velocity)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Grenade";
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * 0.24f;
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.18f, 0.32f, 0.16f);
            go.GetComponent<Renderer>().material = mat;

            Rigidbody body = go.AddComponent<Rigidbody>();
            body.mass = 0.4f;
            body.velocity = velocity;
            body.angularVelocity = new Vector3(0f, 0f, -9f);
            PhysicMaterial bounce = new PhysicMaterial("GrenadeBounce");
            bounce.bounciness = 0.45f;
            bounce.dynamicFriction = 0.55f;
            bounce.staticFriction = 0.6f;
            go.GetComponent<Collider>().material = bounce;

            Grenade grenade = go.AddComponent<Grenade>();
            grenade.owner = owner;
        }

        void Update()
        {
            if (exploded) return;
            fuse -= Time.deltaTime;
            if (fuse <= 0f) Explode();
        }

        void Explode()
        {
            exploded = true;
            Vector3 center = transform.position;
            Effects.Explosion(center, 1.15f);
            SoundFx.Explosion();
            if (GameManager.Instance != null) GameManager.Instance.ShakeCamera(0.35f);

            float radius = 4.2f;
            Collider[] nearby = Physics.OverlapSphere(center, radius);
            foreach (Collider col in nearby)
            {
                Combatant target = col.GetComponentInParent<Combatant>();
                if (target == null || target.Dead) continue;
                Vector3 toTarget = target.Center - center;
                float distance = toTarget.magnitude;
                // Cover blocks the blast.
                if (Physics.Raycast(center, toTarget.normalized, out RaycastHit hit, distance))
                {
                    Combatant hitCombatant = hit.collider.GetComponentInParent<Combatant>();
                    if (hitCombatant != target) continue;
                }
                float falloff = 1f - Mathf.Clamp01(distance / radius);
                target.TakeDamage(85f * falloff + 8f, owner);
                target.AddImpulse(toTarget.normalized * (7f * falloff) + Vector3.up * 4f * falloff);
            }
            Destroy(gameObject);
        }
    }

    public enum PickupKind { Weapon, Health, Armor, Grenades, Fuel }

    public class Pickup : MonoBehaviour
    {
        public PickupKind Kind;
        public int WeaponIndex;
        float respawnTimer;
        Vector3 basePosition;
        Renderer[] renderers;

        public static Pickup Spawn(PickupKind kind, int weaponIndex, Vector3 position, Color color)
        {
            GameObject go = new GameObject("Pickup_" + kind);
            go.transform.position = position;

            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(crate.GetComponent<Collider>());
            crate.transform.SetParent(go.transform, false);
            crate.transform.localScale = new Vector3(0.72f, 0.42f, 0.5f);
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            crate.GetComponent<Renderer>().material = mat;

            GameObject icon = GameObject.CreatePrimitive(
                kind == PickupKind.Health ? PrimitiveType.Sphere : PrimitiveType.Cube);
            Object.Destroy(icon.GetComponent<Collider>());
            icon.transform.SetParent(go.transform, false);
            icon.transform.localPosition = Vector3.up * 0.48f;
            icon.transform.localScale = kind == PickupKind.Weapon
                ? new Vector3(0.85f, 0.12f, 0.12f)
                : Vector3.one * 0.34f;
            Material iconMat = new Material(Shader.Find("Unlit/Color"));
            iconMat.color = Color.white;
            icon.GetComponent<Renderer>().material = iconMat;

            Pickup pickup = go.AddComponent<Pickup>();
            pickup.Kind = kind;
            pickup.WeaponIndex = weaponIndex;
            pickup.basePosition = position;
            pickup.renderers = go.GetComponentsInChildren<Renderer>();
            return pickup;
        }

        void Update()
        {
            if (respawnTimer > 0f)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer <= 0f) SetVisible(true);
                return;
            }
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * 2.4f) * 0.12f);
            transform.Rotate(0f, 55f * Time.deltaTime, 0f);

            if (GameManager.Instance == null) return;
            foreach (Combatant c in GameManager.Instance.Combatants)
            {
                if (c == null || c.Dead) continue;
                if (Vector3.Distance(c.Center, transform.position) > 1.25f) continue;
                Apply(c);
                Effects.PickupGlow(transform.position, Color.white);
                SoundFx.Pickup();
                respawnTimer = 12f;
                SetVisible(false);
                break;
            }
        }

        void SetVisible(bool visible)
        {
            if (renderers == null) return;
            foreach (Renderer r in renderers) if (r != null) r.enabled = visible;
        }

        void Apply(Combatant c)
        {
            switch (Kind)
            {
                case PickupKind.Weapon: c.EquipWeapon(WeaponIndex); break;
                case PickupKind.Health: c.Heal(55f); break;
                case PickupKind.Armor: c.Armor = Mathf.Min(60f, c.Armor + 45f); break;
                case PickupKind.Grenades: c.Grenades = Mathf.Min(6, c.Grenades + 2); break;
                case PickupKind.Fuel: c.JetpackFuel = 1f; break;
            }
            if (c.IsPlayer && GameManager.Instance != null)
                GameManager.Instance.ShowMessage(
                    Kind == PickupKind.Weapon ? Weapons.All[WeaponIndex].Name : Kind.ToString());
        }
    }
}
