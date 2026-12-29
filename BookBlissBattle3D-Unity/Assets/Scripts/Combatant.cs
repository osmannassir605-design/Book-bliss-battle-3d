using UnityEngine;

namespace BookBlissBattle3D
{
    public enum TeamId { Blue = 0, Red = 1, None = 2 }

    public class WeaponDef
    {
        public string Name;
        public float Damage, FireInterval, BulletSpeed, SpreadDegrees, Range, ReloadTime;
        public int Magazine, Pellets;
        public Color Tracer;

        public WeaponDef(string name, float damage, float fireInterval, float bulletSpeed,
            float spread, float range, int magazine, float reload, int pellets, Color tracer)
        {
            Name = name; Damage = damage; FireInterval = fireInterval; BulletSpeed = bulletSpeed;
            SpreadDegrees = spread; Range = range; Magazine = magazine; ReloadTime = reload;
            Pellets = pellets; Tracer = tracer;
        }
    }

    public static class Weapons
    {
        public static readonly WeaponDef[] All =
        {
            new WeaponDef("Pistol",  16f, 0.28f, 42f, 1.2f, 45f, 12, 1.0f, 1, new Color(1f, 0.85f, 0.35f)),
            new WeaponDef("AK-47",   13f, 0.11f, 48f, 2.6f, 50f, 30, 1.6f, 1, new Color(1f, 0.65f, 0.2f)),
            new WeaponDef("M4",      11f, 0.085f,52f, 1.6f, 52f, 30, 1.4f, 1, new Color(0.55f, 0.9f, 1f)),
            new WeaponDef("Shotgun", 9f,  0.85f, 38f, 6.5f, 26f, 6,  2.0f, 7, new Color(1f, 0.45f, 0.25f)),
            new WeaponDef("Sniper",  70f, 1.25f, 85f, 0.1f, 90f, 5,  2.2f, 1, new Color(0.75f, 0.55f, 1f)),
            new WeaponDef("SMG",     9f,  0.06f, 44f, 3.4f, 40f, 36, 1.3f, 1, new Color(0.5f, 1f, 0.65f)),
        };
    }

    [RequireComponent(typeof(CharacterController))]
    public class Combatant : MonoBehaviour
    {
        public string DisplayName = "Soldier";
        public TeamId Team = TeamId.None;
        public bool IsPlayer;
        public bool IsBot;
        public float MaxHealth = 100f;
        public float Health = 100f;
        public float Armor;
        public int Kills;
        public int Deaths;
        public int Lives = -1; // -1 = unlimited respawns
        public bool Dead;
        public int WeaponIndex;
        public int AmmoInMag;
        public int Grenades = 3;
        public float JetpackFuel = 1f;
        public Vector2 AimDirection = Vector2.right;
        public float MoveSpeed = 7.5f;

        // Model references, filled by CharacterFactory.
        public Transform ModelRoot;
        public Transform AimPivot;
        public Transform Muzzle;
        public Transform LegLeft;
        public Transform LegRight;
        public Transform ArmSupport;
        public GameObject GunBody;
        public Renderer[] TeamRenderers;

        CharacterController controller;
        Vector3 velocity;
        float fireCooldown;
        float reloadTimer;
        float respawnTimer;
        float walkCycle;
        float recoil;
        Combatant lastAttacker;

        public WeaponDef Weapon { get { return Weapons.All[WeaponIndex]; } }
        public bool Reloading { get { return reloadTimer > 0f; } }
        public Vector3 Center { get { return transform.position + Vector3.up * 1.0f; } }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            AmmoInMag = Weapon.Magazine;
        }

        public void Init(string displayName, TeamId team, bool isPlayer, Color teamColor)
        {
            DisplayName = displayName;
            Team = team;
            IsPlayer = isPlayer;
            IsBot = !isPlayer;
            if (TeamRenderers != null)
                foreach (Renderer r in TeamRenderers)
                    if (r != null) r.material.color = teamColor;
        }

        void Update()
        {
            if (fireCooldown > 0f) fireCooldown -= Time.deltaTime;
            if (reloadTimer > 0f)
            {
                reloadTimer -= Time.deltaTime;
                if (reloadTimer <= 0f) AmmoInMag = Weapon.Magazine;
            }
            if (Dead)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer <= 0f && (Lives < 0 || Lives > 0)) Respawn();
            }
            AnimateModel();
        }

        /// <summary>Shared motor for the player and bots. moveX is -1..1, aim is a 2D direction.</summary>
        public void MotorUpdate(float moveX, bool jetpack, Vector2 aim, bool firing)
        {
            if (Dead) return;
            if (aim.sqrMagnitude > 0.04f) AimDirection = aim.normalized;

            float dt = Time.deltaTime;
            float targetX = Mathf.Clamp(moveX, -1f, 1f) * MoveSpeed;
            float accel = controller.isGrounded ? 14f : 7f;
            velocity.x = Mathf.MoveTowards(velocity.x, targetX, accel * dt * MoveSpeed * 0.35f);

            if (controller.isGrounded && velocity.y < 0f) velocity.y = -2f;
            if (jetpack && JetpackFuel > 0f)
            {
                velocity.y = Mathf.Min(velocity.y + 34f * dt, 6.5f);
                JetpackFuel = Mathf.Max(0f, JetpackFuel - dt * 0.38f);
                if (Random.value < 0.55f) Effects.JetFlame(transform.position + Vector3.up * 0.55f);
            }
            else
            {
                velocity.y -= 22f * dt;
                if (controller.isGrounded)
                    JetpackFuel = Mathf.Min(1f, JetpackFuel + dt * 0.55f);
            }
            velocity.y = Mathf.Max(velocity.y, -18f);
            velocity.z = 0f;

            controller.Move(velocity * dt);
            Vector3 p = transform.position;
            p.z = 0f;
            p.x = Mathf.Clamp(p.x, -44f, 44f);
            p.y = Mathf.Max(p.y, 0.05f);
            transform.position = p;

            if (firing) TryShoot();
        }

        public void AddImpulse(Vector3 impulse)
        {
            velocity += impulse;
        }

        public void TryShoot()
        {
            if (Dead || fireCooldown > 0f || Reloading) return;
            if (AmmoInMag <= 0) { StartReload(); return; }
            fireCooldown = Weapon.FireInterval;
            AmmoInMag--;
            recoil = 1f;

            Vector3 origin = Muzzle != null ? Muzzle.position : Center + (Vector3)AimDirection;
            for (int i = 0; i < Weapon.Pellets; i++)
            {
                float spread = Random.Range(-Weapon.SpreadDegrees, Weapon.SpreadDegrees);
                Vector2 dir = Quaternion.Euler(0f, 0f, spread) * AimDirection;
                Bullet.Spawn(this, origin, new Vector3(dir.x, dir.y, 0f),
                    Weapon.BulletSpeed, Weapon.Damage, Weapon.Range, Weapon.Tracer);
            }
            Effects.MuzzleFlash(origin, AimDirection);
            SoundFx.Shoot(WeaponIndex);
            if (AmmoInMag <= 0) StartReload();
        }

        public void StartReload()
        {
            if (Dead || Reloading || AmmoInMag >= Weapon.Magazine) return;
            reloadTimer = Weapon.ReloadTime;
            SoundFx.Reload();
        }

        public void EquipWeapon(int index)
        {
            WeaponIndex = Mathf.Clamp(index, 0, Weapons.All.Length - 1);
            AmmoInMag = Weapon.Magazine;
            reloadTimer = 0f;
            if (GunBody != null)
            {
                float length = WeaponIndex == 4 ? 1.35f : WeaponIndex == 3 ? 1.05f : 0.9f;
                GunBody.transform.localScale = new Vector3(length, 0.13f, 0.13f);
            }
        }

        public void ThrowGrenade()
        {
            if (Dead || Grenades <= 0) return;
            Grenades--;
            Vector3 origin = Center + (Vector3)AimDirection * 0.6f + Vector3.up * 0.35f;
            Vector3 throwVelocity = new Vector3(AimDirection.x, AimDirection.y + 0.35f, 0f).normalized * 15f
                                    + new Vector3(velocity.x * 0.45f, 0f, 0f);
            Grenade.Spawn(this, origin, throwVelocity);
            SoundFx.ThrowGrenade();
        }

        public void TakeDamage(float amount, Combatant attacker)
        {
            if (Dead || amount <= 0f) return;
            if (attacker != null && attacker != this && Team != TeamId.None && attacker.Team == Team)
                return; // no friendly fire in team modes
            lastAttacker = attacker;
            float remaining = amount;
            if (Armor > 0f)
            {
                float absorbed = Mathf.Min(Armor, amount * 0.6f);
                Armor -= absorbed;
                remaining -= absorbed;
            }
            Health -= remaining;
            Effects.HitSpark(Center);
            if (Health <= 0f) Die();
        }

        public void Heal(float amount)
        {
            if (!Dead) Health = Mathf.Min(MaxHealth, Health + amount);
        }

        void Die()
        {
            Dead = true;
            Deaths++;
            if (Lives > 0) Lives--;
            respawnTimer = 3f;
            velocity = Vector3.zero;
            if (ModelRoot != null) ModelRoot.gameObject.SetActive(false);
            controller.enabled = false;
            Effects.Explosion(Center, 0.7f);
            SoundFx.Death();
            if (GameManager.Instance != null)
                GameManager.Instance.OnKill(lastAttacker, this);
        }

        public void Respawn()
        {
            Dead = false;
            Health = MaxHealth;
            Armor = 0f;
            JetpackFuel = 1f;
            Grenades = Mathf.Max(Grenades, 2);
            AmmoInMag = Weapon.Magazine;
            velocity = Vector3.zero;
            if (GameManager.Instance != null)
                transform.position = GameManager.Instance.GetSpawnPoint(Team);
            if (ModelRoot != null) ModelRoot.gameObject.SetActive(true);
            controller.enabled = true;
            Effects.RespawnRing(transform.position);
        }

        void AnimateModel()
        {
            if (ModelRoot == null) return;
            float facing = AimDirection.x >= 0f ? 1f : -1f;
            ModelRoot.localScale = new Vector3(facing, 1f, 1f);
            if (AimPivot != null)
            {
                float angle = Mathf.Atan2(AimDirection.y, Mathf.Abs(AimDirection.x)) * Mathf.Rad2Deg;
                recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 7f);
                AimPivot.localRotation = Quaternion.Euler(0f, 0f, angle + recoil * 4f);
                AimPivot.localPosition = new Vector3(0.12f - recoil * 0.09f, 1.32f, 0f);
            }
            float speed = Mathf.Abs(velocity.x);
            if (controller != null && controller.isGrounded && speed > 0.4f)
                walkCycle += Time.deltaTime * speed * 1.7f;
            float swing = Mathf.Sin(walkCycle) * Mathf.Clamp01(speed / MoveSpeed) * 38f;
            if (LegLeft != null) LegLeft.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (LegRight != null) LegRight.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (!controller.isGrounded)
            {
                if (LegLeft != null) LegLeft.localRotation = Quaternion.Euler(18f, 0f, 0f);
                if (LegRight != null) LegRight.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            }
        }
    }
}
