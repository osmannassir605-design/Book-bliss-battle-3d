using UnityEngine;

namespace BookBlissBattle3D
{
    /// <summary>
    /// Twin-stick touch controls (left stick moves and flies, right stick aims
    /// and fires) plus keyboard and mouse for testing in the editor.
    /// </summary>
    [RequireComponent(typeof(Combatant))]
    public class PlayerController : MonoBehaviour
    {
        public Vector2 LeftStick;
        public Vector2 RightStick;
        public Vector2 LeftStickOrigin;
        public Vector2 RightStickOrigin;
        public bool LeftStickActive;
        public bool RightStickActive;

        Combatant combatant;
        int leftTouchId = -1;
        int rightTouchId = -1;
        bool grenadeQueued;
        bool reloadQueued;

        void Awake() { combatant = GetComponent<Combatant>(); }

        public void QueueGrenade() { grenadeQueued = true; }
        public void QueueReload() { reloadQueued = true; }

        void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            float moveX = 0f;
            bool jetpack = false;
            Vector2 aim = combatant.AimDirection;
            bool firing = false;

            // Keyboard and mouse (editor / desktop testing).
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow))
                jetpack = true;
            if (Input.GetKeyDown(KeyCode.R)) reloadQueued = true;
            if (Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.F)) grenadeQueued = true;
            if (Input.GetKeyDown(KeyCode.Q))
                combatant.EquipWeapon((combatant.WeaponIndex + 1) % Weapons.All.Length);

            Camera cam = Camera.main;
            if (cam != null && Input.mousePresent && Input.GetMouseButton(0))
            {
                Vector3 mouseWorld = cam.ScreenToWorldPoint(
                    new Vector3(Input.mousePosition.x, Input.mousePosition.y,
                        Mathf.Abs(cam.transform.position.z)));
                Vector2 toMouse = (Vector2)(mouseWorld - combatant.Center);
                if (toMouse.sqrMagnitude > 0.2f) aim = toMouse.normalized;
                firing = true;
            }

            // Touch twin sticks.
            LeftStick = Vector2.zero;
            RightStick = Vector2.zero;
            foreach (Touch touch in Input.touches)
            {
                if (touch.phase == TouchPhase.Began)
                {
                    if (touch.position.x < Screen.width * 0.45f && leftTouchId < 0)
                    {
                        leftTouchId = touch.fingerId;
                        LeftStickOrigin = touch.position;
                        LeftStickActive = true;
                    }
                    else if (touch.position.x >= Screen.width * 0.45f && rightTouchId < 0)
                    {
                        rightTouchId = touch.fingerId;
                        RightStickOrigin = touch.position;
                        RightStickActive = true;
                    }
                }
                else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    float radius = Screen.height * 0.16f;
                    if (touch.fingerId == leftTouchId)
                        LeftStick = Vector2.ClampMagnitude((touch.position - LeftStickOrigin) / radius, 1f);
                    if (touch.fingerId == rightTouchId)
                        RightStick = Vector2.ClampMagnitude((touch.position - RightStickOrigin) / radius, 1f);
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    if (touch.fingerId == leftTouchId) { leftTouchId = -1; LeftStickActive = false; }
                    if (touch.fingerId == rightTouchId) { rightTouchId = -1; RightStickActive = false; }
                }
            }

            if (LeftStickActive)
            {
                moveX = LeftStick.x;
                if (LeftStick.y > 0.45f) jetpack = true;
            }
            if (RightStickActive && RightStick.magnitude > 0.25f)
            {
                aim = RightStick.normalized;
                firing = RightStick.magnitude > 0.45f;
            }

            combatant.MotorUpdate(moveX, jetpack, aim, firing);

            if (reloadQueued) { combatant.StartReload(); reloadQueued = false; }
            if (grenadeQueued) { combatant.ThrowGrenade(); grenadeQueued = false; }
        }
    }

    /// <summary>Bot soldier: hunts enemies it can see, strafes, flies to reach
    /// higher targets, grabs pickups, and throws grenades at grouped enemies.</summary>
    [RequireComponent(typeof(Combatant))]
    public class BotController : MonoBehaviour
    {
        public float Skill = 0.6f; // 0..1 aim and reaction quality

        Combatant combatant;
        Combatant target;
        Vector3 wanderPoint;
        float thinkTimer;
        float strafeTimer;
        float strafeDirection = 1f;
        float burstTimer;
        bool bursting;

        void Awake()
        {
            combatant = GetComponent<Combatant>();
            wanderPoint = transform.position;
        }

        void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying || combatant.Dead) return;

            thinkTimer -= Time.deltaTime;
            if (thinkTimer <= 0f)
            {
                thinkTimer = Random.Range(0.25f, 0.5f);
                target = FindTarget();
                if (target == null && Random.value < 0.5f)
                    wanderPoint = new Vector3(Random.Range(-38f, 38f), 0f, 0f);
                if (target != null && combatant.Grenades > 0 && Random.value < 0.12f * Skill + 0.03f)
                {
                    float distance = Vector3.Distance(transform.position, target.transform.position);
                    if (distance > 6f && distance < 16f)
                    {
                        combatant.AimDirection = ((Vector2)(target.Center - combatant.Center)).normalized;
                        combatant.ThrowGrenade();
                    }
                }
            }

            strafeTimer -= Time.deltaTime;
            if (strafeTimer <= 0f)
            {
                strafeTimer = Random.Range(0.7f, 1.6f);
                strafeDirection = Random.value < 0.5f ? -1f : 1f;
            }

            float moveX = 0f;
            bool jetpack = false;
            Vector2 aim = combatant.AimDirection;
            bool firing = false;

            if (target != null && !target.Dead)
            {
                Vector3 toTarget = target.Center - combatant.Center;
                float distance = toTarget.magnitude;
                float aimError = (1f - Skill) * 5f;
                float errorAngle = Mathf.Sin(Time.time * 2.7f + GetInstanceID()) * aimError;
                aim = (Quaternion.Euler(0f, 0f, errorAngle) * (Vector2)toTarget).normalized;

                bool canSee = HasLineOfSight(target);
                if (distance > 11f) moveX = Mathf.Sign(toTarget.x);
                else if (distance < 5f) moveX = -Mathf.Sign(toTarget.x) * 0.7f;
                else moveX = strafeDirection * 0.65f;

                if (toTarget.y > 2.2f) jetpack = true;
                if (Random.value < 0.004f) jetpack = true; // hop to dodge

                burstTimer -= Time.deltaTime;
                if (burstTimer <= 0f)
                {
                    bursting = !bursting;
                    burstTimer = bursting ? Random.Range(0.35f, 0.9f) : Random.Range(0.25f, 0.8f) * (1.4f - Skill);
                }
                firing = canSee && bursting && distance < combatant.Weapon.Range;
                if (combatant.AmmoInMag <= 0) combatant.StartReload();
            }
            else
            {
                float dx = wanderPoint.x - transform.position.x;
                if (Mathf.Abs(dx) > 1.5f) moveX = Mathf.Sign(dx);
                aim = new Vector2(moveX == 0f ? combatant.AimDirection.x : moveX, 0.08f).normalized;
                if (Random.value < 0.003f) jetpack = true;
            }

            // Capture the Flag: run to the enemy flag, then bring it home.
            if (GameManager.Instance.Mode == GameMode.CaptureFlag)
            {
                Vector3 goal = GameManager.Instance.GetBotFlagGoal(combatant);
                float dx = goal.x - transform.position.x;
                if (Mathf.Abs(dx) > 1.2f) moveX = Mathf.Sign(dx);
                if (goal.y - transform.position.y > 2.5f) jetpack = true;
            }

            combatant.MotorUpdate(moveX, jetpack, aim, firing);
        }

        Combatant FindTarget()
        {
            Combatant best = null;
            float bestDistance = float.MaxValue;
            foreach (Combatant other in GameManager.Instance.Combatants)
            {
                if (other == null || other == combatant || other.Dead) continue;
                if (combatant.Team != TeamId.None && other.Team == combatant.Team) continue;
                float distance = Vector3.Distance(transform.position, other.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = other;
                }
            }
            return best;
        }

        bool HasLineOfSight(Combatant other)
        {
            Vector3 from = combatant.Center;
            Vector3 to = other.Center;
            Vector3 direction = to - from;
            if (Physics.Raycast(from, direction.normalized, out RaycastHit hit, direction.magnitude))
            {
                Combatant hitCombatant = hit.collider.GetComponentInParent<Combatant>();
                return hitCombatant == other;
            }
            return true;
        }
    }
}
