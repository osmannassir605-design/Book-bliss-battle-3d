using System.Collections.Generic;
using UnityEngine;

namespace BookBlissBattle3D
{
    public enum GameMode { Deathmatch, TeamDeathmatch, CaptureFlag, Survival }
    public enum MapId { GreenValley, SnowCabin, DesertFort, NeonRooftops }

    /// <summary>
    /// Bootstraps the whole game from one empty scene: menu, 3D maps, soldiers,
    /// bots, pickups, flags, HUD and match flow. Open Assets/Scenes/Main.unity
    /// and press Play, or build the APK from the Build menu.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public List<Combatant> Combatants { get; private set; }
        public GameMode Mode { get; private set; }
        public bool IsPlaying { get { return state == State.Playing; } }

        enum State { Menu, Playing, Results }
        State state = State.Menu;

        MapId selectedMap = MapId.GreenValley;
        GameMode selectedMode = GameMode.Deathmatch;
        int botCount = 5;
        int qualityLevel = 1; // 0 Low, 1 Medium, 2 High

        Combatant player;
        PlayerController playerController;
        Camera mainCamera;
        GameObject worldRoot;
        readonly List<Vector3> spawnPoints = new List<Vector3>();
        float matchTimer;
        float cameraShake;
        string centerMessage = "";
        float centerMessageTimer;
        string killFeed = "";
        float killFeedTimer;
        int blueScore;
        int redScore;
        int survivalWave;

        // Capture the Flag state.
        Transform blueFlag;
        Transform redFlag;
        Combatant blueFlagCarrier;
        Combatant redFlagCarrier;
        Vector3 blueFlagHome;
        Vector3 redFlagHome;

        static readonly string[] BotNames =
        {
            "Viper", "Falcon", "Rex", "Shadow", "Blaze", "Storm", "Ghost", "Titan", "Nova", "Ranger"
        };

        void Awake()
        {
            Instance = this;
            Combatants = new List<Combatant>();
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.targetFrameRate = 60;
            SetupCameraAndLight();
            BuildWorld(selectedMap);
            ApplyQuality();
        }

        void SetupCameraAndLight()
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            mainCamera = camGo.AddComponent<Camera>();
            mainCamera.transform.position = new Vector3(0f, 7f, -26f);
            mainCamera.transform.rotation = Quaternion.Euler(9f, 0f, 0f);
            mainCamera.fieldOfView = 52f;
            mainCamera.farClipPlane = 160f;
            camGo.AddComponent<AudioListener>();

            GameObject sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sunGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.55f);
        }

        // ---------------------------------------------------------------- maps

        struct Palette
        {
            public Color Sky, Ground, Platform, Barrier, House, Roof, Tree, Accent;
        }

        Palette PaletteFor(MapId map)
        {
            switch (map)
            {
                case MapId.SnowCabin:
                    return new Palette
                    {
                        Sky = new Color(0.72f, 0.82f, 0.95f), Ground = new Color(0.92f, 0.95f, 1f),
                        Platform = new Color(0.55f, 0.42f, 0.3f), Barrier = new Color(0.75f, 0.85f, 0.95f),
                        House = new Color(0.5f, 0.36f, 0.24f), Roof = new Color(0.95f, 0.97f, 1f),
                        Tree = new Color(0.16f, 0.38f, 0.3f), Accent = new Color(0.35f, 0.65f, 1f)
                    };
                case MapId.DesertFort:
                    return new Palette
                    {
                        Sky = new Color(0.98f, 0.8f, 0.55f), Ground = new Color(0.85f, 0.66f, 0.4f),
                        Platform = new Color(0.72f, 0.52f, 0.32f), Barrier = new Color(0.78f, 0.58f, 0.36f),
                        House = new Color(0.82f, 0.64f, 0.42f), Roof = new Color(0.62f, 0.4f, 0.24f),
                        Tree = new Color(0.3f, 0.55f, 0.3f), Accent = new Color(1f, 0.55f, 0.2f)
                    };
                case MapId.NeonRooftops:
                    return new Palette
                    {
                        Sky = new Color(0.1f, 0.1f, 0.24f), Ground = new Color(0.16f, 0.17f, 0.26f),
                        Platform = new Color(0.22f, 0.24f, 0.38f), Barrier = new Color(0.3f, 0.32f, 0.5f),
                        House = new Color(0.14f, 0.15f, 0.28f), Roof = new Color(0.9f, 0.25f, 0.75f),
                        Tree = new Color(0.1f, 0.8f, 0.75f), Accent = new Color(0.2f, 0.95f, 1f)
                    };
                default: // Green Valley
                    return new Palette
                    {
                        Sky = new Color(0.45f, 0.72f, 0.95f), Ground = new Color(0.35f, 0.62f, 0.3f),
                        Platform = new Color(0.45f, 0.34f, 0.22f), Barrier = new Color(0.55f, 0.5f, 0.46f),
                        House = new Color(0.78f, 0.66f, 0.5f), Roof = new Color(0.65f, 0.28f, 0.2f),
                        Tree = new Color(0.18f, 0.5f, 0.24f), Accent = new Color(1f, 0.8f, 0.25f)
                    };
            }
        }

        static Material Mat(Color color, bool unlit = false)
        {
            Material m = new Material(Shader.Find(unlit ? "Unlit/Color" : "Standard"));
            m.color = color;
            if (!unlit) m.SetFloat("_Glossiness", 0.18f);
            return m;
        }

        GameObject Box(string name, Vector3 position, Vector3 size, Color color,
            bool collider = true, Vector3 euler = default(Vector3))
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(worldRoot.transform, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.transform.rotation = Quaternion.Euler(euler);
            go.GetComponent<Renderer>().material = Mat(color);
            return go;
        }

        void Tree(Vector3 position, Palette palette, float scale)
        {
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(trunk.GetComponent<Collider>());
            trunk.transform.SetParent(worldRoot.transform, false);
            trunk.transform.position = position + Vector3.up * 1.1f * scale;
            trunk.transform.localScale = new Vector3(0.35f, 1.1f, 0.35f) * scale;
            trunk.GetComponent<Renderer>().material = Mat(new Color(0.4f, 0.28f, 0.18f));
            for (int i = 0; i < 3; i++)
            {
                GameObject leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(leaves.GetComponent<Collider>());
                leaves.transform.SetParent(worldRoot.transform, false);
                leaves.transform.position = position + Vector3.up * (2.4f + i * 0.75f) * scale;
                leaves.transform.localScale = Vector3.one * (2.1f - i * 0.45f) * scale;
                leaves.GetComponent<Renderer>().material = Mat(palette.Tree);
            }
        }

        void House(Vector3 position, Palette palette, float width, float height)
        {
            Box("House", position + Vector3.up * height * 0.5f,
                new Vector3(width, height, 3.4f), palette.House, false);
            Box("Roof", position + Vector3.up * (height + 0.55f),
                new Vector3(width + 0.7f, 0.28f, 4f), palette.Roof, false, new Vector3(0f, 0f, 0f));
            Box("Door", position + new Vector3(0f, 0.9f, 1.72f),
                new Vector3(0.9f, 1.8f, 0.08f), new Color(0.3f, 0.2f, 0.14f), false);
            Box("Window", position + new Vector3(-width * 0.28f, height * 0.62f, 1.72f),
                new Vector3(0.8f, 0.8f, 0.08f), palette.Accent, false);
            Box("Window", position + new Vector3(width * 0.28f, height * 0.62f, 1.72f),
                new Vector3(0.8f, 0.8f, 0.08f), palette.Accent, false);
        }

        void BuildWorld(MapId map)
        {
            if (worldRoot != null) Destroy(worldRoot);
            worldRoot = new GameObject("World");
            spawnPoints.Clear();
            Palette palette = PaletteFor(map);
            mainCamera.backgroundColor = palette.Sky;
            RenderSettings.fog = true;
            RenderSettings.fogColor = palette.Sky;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 130f;

            // Ground with a dirt layer under the surface, and arena bounds.
            Box("Ground", new Vector3(0f, -0.55f, 0f), new Vector3(96f, 1.1f, 16f), palette.Ground);
            Box("Dirt", new Vector3(0f, -1.7f, 0f), new Vector3(96f, 1.2f, 16f),
                Color.Lerp(palette.Ground, new Color(0.35f, 0.24f, 0.15f), 0.65f), false);
            Box("WallLeft", new Vector3(-46f, 8f, 0f), new Vector3(1.5f, 18f, 16f), palette.Barrier);
            Box("WallRight", new Vector3(46f, 8f, 0f), new Vector3(1.5f, 18f, 16f), palette.Barrier);

            // Background hills, houses and trees for depth.
            for (int i = 0; i < 7; i++)
            {
                float x = -42f + i * 14f + (map == MapId.DesertFort ? 3f : 0f);
                GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(hill.GetComponent<Collider>());
                hill.transform.SetParent(worldRoot.transform, false);
                hill.transform.position = new Vector3(x, -2.5f, -17f);
                hill.transform.localScale = new Vector3(17f, 9f, 7f);
                hill.GetComponent<Renderer>().material =
                    Mat(Color.Lerp(palette.Ground, palette.Sky, 0.35f));
            }
            House(new Vector3(-30f, 0f, -6.5f), palette, 7f, 4.6f);
            House(new Vector3(2f, 0f, -7.5f), palette, 8.5f, 5.6f);
            House(new Vector3(31f, 0f, -6.5f), palette, 7f, 4.6f);
            Tree(new Vector3(-19f, 0f, -5f), palette, 1.15f);
            Tree(new Vector3(15f, 0f, -5.5f), palette, 1.35f);
            Tree(new Vector3(40f, 0f, -5f), palette, 1f);
            Tree(new Vector3(-41f, 0f, -5f), palette, 1f);

            // Fight platforms: solid from every side, bullets stop on them.
            float[,] platforms;
            switch (map)
            {
                case MapId.SnowCabin:
                    platforms = new float[,]
                    {
                        { -32f, 3.2f, 11f }, { -14f, 6.2f, 10f }, { 0f, 3.6f, 12f },
                        { 14f, 6.2f, 10f }, { 32f, 3.2f, 11f }, { 0f, 9.4f, 9f }
                    };
                    break;
                case MapId.DesertFort:
                    platforms = new float[,]
                    {
                        { -30f, 4f, 12f }, { -8f, 7f, 9f }, { 8f, 7f, 9f },
                        { 30f, 4f, 12f }, { 0f, 10.2f, 10f }, { -20f, 2.2f, 7f }, { 20f, 2.2f, 7f }
                    };
                    break;
                case MapId.NeonRooftops:
                    platforms = new float[,]
                    {
                        { -34f, 5f, 10f }, { -18f, 8.4f, 9f }, { 0f, 5.6f, 12f },
                        { 18f, 8.4f, 9f }, { 34f, 5f, 10f }, { 0f, 11.4f, 8f }
                    };
                    break;
                default:
                    platforms = new float[,]
                    {
                        { -30f, 3.4f, 12f }, { -11f, 6.4f, 10f }, { 7f, 4f, 11f },
                        { 26f, 6.8f, 10f }, { 38f, 3f, 8f }, { -2f, 9.8f, 9f }
                    };
                    break;
            }
            for (int i = 0; i < platforms.GetLength(0); i++)
            {
                float x = platforms[i, 0], y = platforms[i, 1], w = platforms[i, 2];
                Box("Platform", new Vector3(x, y - 0.35f, 0f), new Vector3(w, 0.7f, 5.6f), palette.Platform);
                Box("PlatformTop", new Vector3(x, y + 0.04f, 0f), new Vector3(w, 0.1f, 5.8f), palette.Ground, false);
                spawnPoints.Add(new Vector3(x, y + 0.4f, 0f));
            }

            // Cover barriers and crates on the ground.
            float[] barriers = { -24f, -6f, 12f, 24f };
            foreach (float x in barriers)
                Box("Barrier", new Vector3(x, 0.85f, 0f), new Vector3(2.6f, 1.7f, 2.2f), palette.Barrier);
            float[] crates = { -37f, -16f, 4f, 18f, 37f };
            foreach (float x in crates)
            {
                Box("Crate", new Vector3(x, 0.55f, 0f), new Vector3(1.1f, 1.1f, 1.1f),
                    Color.Lerp(palette.Platform, Color.white, 0.12f));
                Box("Crate", new Vector3(x + 0.4f, 1.6f, 0f), new Vector3(0.9f, 0.9f, 0.9f),
                    palette.Platform);
            }
            // Accent lamps / signs.
            foreach (float x in new[] { -40f, -20f, 0f, 20f, 40f })
            {
                Box("LampPost", new Vector3(x, 1.7f, -3.4f), new Vector3(0.16f, 3.4f, 0.16f),
                    new Color(0.2f, 0.2f, 0.24f), false);
                GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(lamp.GetComponent<Collider>());
                lamp.transform.SetParent(worldRoot.transform, false);
                lamp.transform.position = new Vector3(x, 3.55f, -3.4f);
                lamp.transform.localScale = Vector3.one * 0.42f;
                lamp.GetComponent<Renderer>().material = Mat(palette.Accent, true);
            }

            spawnPoints.Add(new Vector3(-40f, 0.4f, 0f));
            spawnPoints.Add(new Vector3(-20f, 0.4f, 0f));
            spawnPoints.Add(new Vector3(0f, 0.4f, 0f));
            spawnPoints.Add(new Vector3(20f, 0.4f, 0f));
            spawnPoints.Add(new Vector3(40f, 0.4f, 0f));
        }

        // -------------------------------------------------------------- match

        public void StartMatch()
        {
            Mode = selectedMode;
            BuildWorld(selectedMap);
            foreach (Combatant c in Combatants)
                if (c != null) Destroy(c.gameObject);
            Combatants.Clear();
            blueScore = 0;
            redScore = 0;
            survivalWave = 1;
            matchTimer = Mode == GameMode.Survival ? 9999f : 180f;

            bool teamMode = Mode == GameMode.TeamDeathmatch || Mode == GameMode.CaptureFlag;
            Color blue = new Color(0.2f, 0.45f, 1f);
            Color red = new Color(1f, 0.3f, 0.25f);

            player = CharacterFactory.CreateSoldier("You",
                teamMode ? TeamId.Blue : TeamId.None, true, blue);
            playerController = player.gameObject.AddComponent<PlayerController>();
            if (Mode == GameMode.Survival) player.Lives = 1;
            player.transform.position = GetSpawnPoint(player.Team);
            Combatants.Add(player);

            int totalBots = Mode == GameMode.Survival ? Mathf.Min(botCount, 4) : botCount;
            for (int i = 0; i < totalBots; i++)
            {
                TeamId team = TeamId.None;
                Color color = Color.HSVToRGB((i * 0.17f) % 1f, 0.55f, 0.9f);
                if (teamMode)
                {
                    team = i % 2 == 0 ? TeamId.Red : TeamId.Blue;
                    color = team == TeamId.Blue ? blue : red;
                }
                Combatant bot = CharacterFactory.CreateSoldier(
                    BotNames[i % BotNames.Length], team, false, color);
                BotController ai = bot.gameObject.AddComponent<BotController>();
                ai.Skill = Random.Range(0.4f, 0.85f);
                if (Mode == GameMode.Survival) bot.Lives = 1;
                bot.transform.position = GetSpawnPoint(team);
                Combatants.Add(bot);
            }

            SpawnPickups();
            if (Mode == GameMode.CaptureFlag) SpawnFlags();
            state = State.Playing;
            ShowMessage(Mode.ToString());
        }

        void SpawnPickups()
        {
            Vector3[] spots =
            {
                new Vector3(-30f, 4.4f, 0f), new Vector3(0f, 1f, 0f), new Vector3(26f, 7.8f, 0f),
                new Vector3(-11f, 7.4f, 0f), new Vector3(38f, 4f, 0f), new Vector3(-20f, 1f, 0f),
                new Vector3(18f, 1f, 0f), new Vector3(7f, 5f, 0f), new Vector3(-2f, 10.8f, 0f),
                new Vector3(40f, 1f, 0f), new Vector3(-40f, 1f, 0f), new Vector3(12f, 2.6f, 0f),
            };
            PickupKind[] kinds =
            {
                PickupKind.Weapon, PickupKind.Health, PickupKind.Weapon, PickupKind.Armor,
                PickupKind.Grenades, PickupKind.Weapon, PickupKind.Health, PickupKind.Fuel,
                PickupKind.Weapon, PickupKind.Armor, PickupKind.Grenades, PickupKind.Health,
            };
            int[] weaponIds = { 2, 0, 4, 0, 0, 3, 0, 0, 5, 0, 0, 0 };
            Color[] colors =
            {
                new Color(1f, 0.6f, 0.15f), new Color(0.3f, 0.95f, 0.45f), new Color(0.65f, 0.4f, 1f),
                new Color(0.4f, 0.7f, 1f), new Color(0.35f, 0.55f, 0.3f), new Color(1f, 0.35f, 0.3f),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                Pickup pickup = Pickup.Spawn(kinds[i], weaponIds[i], spots[i], colors[i % colors.Length]);
                pickup.transform.SetParent(worldRoot.transform, true);
            }
        }

        Transform MakeFlag(Vector3 home, Color color)
        {
            GameObject flag = new GameObject("Flag");
            flag.transform.SetParent(worldRoot.transform, false);
            flag.transform.position = home;
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pole.GetComponent<Collider>());
            pole.transform.SetParent(flag.transform, false);
            pole.transform.localPosition = Vector3.up * 1.5f;
            pole.transform.localScale = new Vector3(0.09f, 1.5f, 0.09f);
            pole.GetComponent<Renderer>().material = Mat(Color.white);
            GameObject cloth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cloth.GetComponent<Collider>());
            cloth.transform.SetParent(flag.transform, false);
            cloth.transform.localPosition = new Vector3(0.65f, 2.55f, 0f);
            cloth.transform.localScale = new Vector3(1.3f, 0.8f, 0.06f);
            cloth.GetComponent<Renderer>().material = Mat(color, true);
            Box("FlagBase", home + Vector3.up * 0.25f, new Vector3(2.2f, 0.5f, 2.2f), color);
            return flag.transform;
        }

        void SpawnFlags()
        {
            blueFlagHome = new Vector3(-40f, 0.5f, 0f);
            redFlagHome = new Vector3(40f, 0.5f, 0f);
            blueFlag = MakeFlag(blueFlagHome, new Color(0.2f, 0.45f, 1f));
            redFlag = MakeFlag(redFlagHome, new Color(1f, 0.3f, 0.25f));
            blueFlagCarrier = null;
            redFlagCarrier = null;
        }

        public Vector3 GetSpawnPoint(TeamId team)
        {
            if (spawnPoints.Count == 0) return Vector3.up;
            if (team == TeamId.Blue) return new Vector3(-40f, 0.4f, 0f);
            if (team == TeamId.Red) return new Vector3(40f, 0.4f, 0f);
            return spawnPoints[Random.Range(0, spawnPoints.Count)];
        }

        public Vector3 GetBotFlagGoal(Combatant bot)
        {
            if (bot.Team == TeamId.Blue)
                return redFlagCarrier == bot ? blueFlagHome : redFlagHome;
            return blueFlagCarrier == bot ? redFlagHome : blueFlagHome;
        }

        public void OnKill(Combatant attacker, Combatant victim)
        {
            if (attacker != null && attacker != victim) attacker.Kills++;
            killFeed = (attacker != null ? attacker.DisplayName : "Arena") +
                       "  >  " + victim.DisplayName;
            killFeedTimer = 3.5f;
            if (Mode == GameMode.TeamDeathmatch || Mode == GameMode.CaptureFlag)
            {
                if (victim.Team == TeamId.Blue) redScore++;
                else if (victim.Team == TeamId.Red) blueScore++;
            }
            if (blueFlagCarrier == victim) { blueFlagCarrier = null; blueFlag.position = blueFlagHome; }
            if (redFlagCarrier == victim) { redFlagCarrier = null; redFlag.position = redFlagHome; }
            CheckMatchEnd();
        }

        void CheckMatchEnd()
        {
            if (state != State.Playing) return;
            if (Mode == GameMode.Deathmatch && player != null && player.Kills >= 15)
                EndMatch("You win!");
            else if ((Mode == GameMode.TeamDeathmatch || Mode == GameMode.CaptureFlag) &&
                     (blueScore >= 20 || redScore >= 20))
                EndMatch(blueScore > redScore ? "Blue team wins!" : "Red team wins!");
            else if (Mode == GameMode.Survival)
            {
                bool anyBotAlive = false;
                foreach (Combatant c in Combatants)
                    if (c != null && c.IsBot && (!c.Dead || c.Lives > 0)) anyBotAlive = true;
                if (!anyBotAlive) NextSurvivalWave();
                if (player != null && player.Dead && player.Lives == 0)
                    EndMatch("Survived to wave " + survivalWave);
            }
        }

        void NextSurvivalWave()
        {
            survivalWave++;
            ShowMessage("Wave " + survivalWave);
            int count = Mathf.Min(3 + survivalWave, 8);
            for (int i = 0; i < count; i++)
            {
                Combatant bot = CharacterFactory.CreateSoldier(
                    BotNames[Random.Range(0, BotNames.Length)], TeamId.Red, false,
                    Color.HSVToRGB(Random.value, 0.6f, 0.9f));
                BotController ai = bot.gameObject.AddComponent<BotController>();
                ai.Skill = Mathf.Min(0.95f, 0.45f + survivalWave * 0.07f);
                bot.Lives = 1;
                bot.MaxHealth = 100f + survivalWave * 12f;
                bot.Health = bot.MaxHealth;
                bot.transform.position = GetSpawnPoint(TeamId.Red);
                Combatants.Add(bot);
            }
            if (player != null) player.Heal(50f);
        }

        void EndMatch(string message)
        {
            state = State.Results;
            ShowMessage(message);
        }

        public void ShowMessage(string message)
        {
            centerMessage = message;
            centerMessageTimer = 2.6f;
        }

        public void ShakeCamera(float amount)
        {
            cameraShake = Mathf.Max(cameraShake, amount);
        }

        void ApplyQuality()
        {
            // Quality changes effects only, never gameplay. Tuned for mid phones.
            QualitySettings.SetQualityLevel(qualityLevel, true);
            QualitySettings.shadows = qualityLevel == 0 ? ShadowQuality.Disable : ShadowQuality.All;
            QualitySettings.shadowDistance = qualityLevel == 2 ? 70f : 42f;
            QualitySettings.antiAliasing = qualityLevel == 2 ? 4 : qualityLevel == 1 ? 2 : 0;
            QualitySettings.pixelLightCount = qualityLevel == 0 ? 0 : 1;
        }

        void Update()
        {
            if (centerMessageTimer > 0f) centerMessageTimer -= Time.deltaTime;
            if (killFeedTimer > 0f) killFeedTimer -= Time.deltaTime;
            if (state != State.Playing) return;

            if (Mode != GameMode.Survival)
            {
                matchTimer -= Time.deltaTime;
                if (matchTimer <= 0f)
                {
                    if (Mode == GameMode.Deathmatch)
                    {
                        Combatant best = player;
                        foreach (Combatant c in Combatants)
                            if (c != null && best != null && c.Kills > best.Kills) best = c;
                        EndMatch(best == player ? "You win!" : best.DisplayName + " wins");
                    }
                    else
                        EndMatch(blueScore == redScore ? "Draw!" :
                            blueScore > redScore ? "Blue team wins!" : "Red team wins!");
                }
            }
            UpdateFlags();
            CheckMatchEnd();
        }

        void UpdateFlags()
        {
            if (Mode != GameMode.CaptureFlag || blueFlag == null) return;
            if (redFlagCarrier != null && !redFlagCarrier.Dead)
                redFlag.position = redFlagCarrier.transform.position + Vector3.up * 1.6f;
            if (blueFlagCarrier != null && !blueFlagCarrier.Dead)
                blueFlag.position = blueFlagCarrier.transform.position + Vector3.up * 1.6f;

            foreach (Combatant c in Combatants)
            {
                if (c == null || c.Dead) continue;
                if (c.Team == TeamId.Blue)
                {
                    if (redFlagCarrier == null &&
                        Vector3.Distance(c.transform.position, redFlag.position) < 1.6f)
                    {
                        redFlagCarrier = c;
                        ShowMessage(c.DisplayName + " took the red flag");
                    }
                    else if (redFlagCarrier == c &&
                             Vector3.Distance(c.transform.position, blueFlagHome) < 2f)
                    {
                        blueScore += 5;
                        redFlagCarrier = null;
                        redFlag.position = redFlagHome;
                        ShowMessage("Blue captured the flag!");
                    }
                }
                else if (c.Team == TeamId.Red)
                {
                    if (blueFlagCarrier == null &&
                        Vector3.Distance(c.transform.position, blueFlag.position) < 1.6f)
                    {
                        blueFlagCarrier = c;
                        ShowMessage(c.DisplayName + " took the blue flag");
                    }
                    else if (blueFlagCarrier == c &&
                             Vector3.Distance(c.transform.position, redFlagHome) < 2f)
                    {
                        redScore += 5;
                        blueFlagCarrier = null;
                        blueFlag.position = blueFlagHome;
                        ShowMessage("Red captured the flag!");
                    }
                }
            }
        }

        void LateUpdate()
        {
            if (mainCamera == null) return;
            Vector3 focus = player != null && state != State.Menu
                ? player.transform.position : Vector3.zero;
            float targetX = Mathf.Clamp(focus.x * 0.82f, -30f, 30f);
            float targetY = 6.8f + Mathf.Clamp(focus.y * 0.35f, 0f, 3.4f);
            Vector3 desired = new Vector3(targetX, targetY, -26f);
            mainCamera.transform.position = Vector3.Lerp(
                mainCamera.transform.position, desired, Time.deltaTime * 4.5f);
            if (cameraShake > 0f)
            {
                cameraShake = Mathf.MoveTowards(cameraShake, 0f, Time.deltaTime * 1.4f);
                mainCamera.transform.position += Random.insideUnitSphere * cameraShake * 0.35f;
            }
            mainCamera.transform.LookAt(new Vector3(targetX, targetY - 1.6f, 0f));
        }

        // ----------------------------------------------------------------- HUD

        GUIStyle titleStyle, headingStyle, labelStyle, buttonStyle, smallStyle;

        void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            headingStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 21, fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 23, fontStyle = FontStyle.Bold
            };
        }

        void Bar(Rect rect, float fraction, Color color, string text)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.Box(rect, GUIContent.none);
            GUI.color = color;
            GUI.Box(new Rect(rect.x + 2f, rect.y + 2f,
                (rect.width - 4f) * Mathf.Clamp01(fraction), rect.height - 4f), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(rect, text, smallStyle);
        }

        void OnGUI()
        {
            EnsureStyles();
            float scale = Screen.height / 720f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = 720f;

            if (state == State.Menu) DrawMenu(w, h);
            else if (state == State.Playing) DrawHud(w, h);
            else DrawResults(w, h);

            if (centerMessageTimer > 0f)
                GUI.Label(new Rect(0f, h * 0.3f, w, 60f), centerMessage, headingStyle);
        }

        void DrawMenu(float w, float h)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.Box(new Rect(w * 0.5f - 430f, 36f, 860f, 648f), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(0f, 52f, w, 70f), "BOOK BLISS BATTLE 3D", titleStyle);
            GUI.Label(new Rect(0f, 122f, w, 34f),
                "Jetpack arena shooter  -  twin sticks  -  bots  -  grenades", smallStyle);

            float cx = w * 0.5f;
            GUI.Label(new Rect(cx - 390f, 172f, 780f, 32f), "MAP", headingStyle);
            string[] maps = { "Green Valley", "Snow Cabin", "Desert Fort", "Neon Rooftops" };
            for (int i = 0; i < maps.Length; i++)
            {
                GUI.backgroundColor = (int)selectedMap == i ? new Color(0.25f, 0.75f, 0.35f) : Color.white;
                if (GUI.Button(new Rect(cx - 390f + i * 198f, 208f, 188f, 52f), maps[i], buttonStyle))
                {
                    selectedMap = (MapId)i;
                    BuildWorld(selectedMap);
                }
            }

            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(cx - 390f, 278f, 780f, 32f), "MODE", headingStyle);
            string[] modes = { "Deathmatch", "Team Deathmatch", "Capture the Flag", "Survival" };
            for (int i = 0; i < modes.Length; i++)
            {
                GUI.backgroundColor = (int)selectedMode == i ? new Color(0.25f, 0.55f, 0.95f) : Color.white;
                if (GUI.Button(new Rect(cx - 390f + i * 198f, 314f, 188f, 52f), modes[i], buttonStyle))
                    selectedMode = (GameMode)i;
            }

            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(cx - 390f, 386f, 380f, 36f), "Bots: " + botCount, labelStyle);
            if (GUI.Button(new Rect(cx - 180f, 382f, 64f, 46f), "-", buttonStyle))
                botCount = Mathf.Max(1, botCount - 1);
            if (GUI.Button(new Rect(cx - 104f, 382f, 64f, 46f), "+", buttonStyle))
                botCount = Mathf.Min(9, botCount + 1);

            string[] quality = { "Low", "Medium", "High" };
            GUI.Label(new Rect(cx + 40f, 386f, 150f, 36f), "Graphics", labelStyle);
            for (int i = 0; i < 3; i++)
            {
                GUI.backgroundColor = qualityLevel == i ? new Color(0.95f, 0.65f, 0.2f) : Color.white;
                if (GUI.Button(new Rect(cx + 170f + i * 76f, 382f, 70f, 46f), quality[i], buttonStyle))
                {
                    qualityLevel = i;
                    ApplyQuality();
                }
            }

            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.35f);
            if (GUI.Button(new Rect(cx - 210f, 462f, 420f, 84f), "PLAY", buttonStyle))
                StartMatch();
            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(0f, 566f, w, 30f),
                "Left stick: move + push up to fly   |   Right stick: aim + fire", smallStyle);
            GUI.Label(new Rect(0f, 598f, w, 30f),
                "Editor: A/D move, W/Space jetpack, mouse aim + fire, G grenade, R reload, Q weapon",
                smallStyle);
        }

        void DrawHud(float w, float h)
        {
            if (player == null) return;
            Bar(new Rect(24f, 20f, 300f, 30f), player.Health / player.MaxHealth,
                new Color(0.25f, 0.9f, 0.4f),
                "HP " + Mathf.CeilToInt(Mathf.Max(0f, player.Health)) +
                (player.Armor > 0f ? "  Armor " + Mathf.CeilToInt(player.Armor) : ""));
            Bar(new Rect(24f, 56f, 300f, 24f), player.JetpackFuel,
                new Color(0.3f, 0.7f, 1f), "JETPACK");

            string timer = Mode == GameMode.Survival
                ? "Wave " + survivalWave
                : Mathf.Max(0, Mathf.FloorToInt(matchTimer / 60f)) + ":" +
                  Mathf.Max(0, Mathf.FloorToInt(matchTimer % 60f)).ToString("00");
            string score = Mode == GameMode.Deathmatch
                ? "Kills " + player.Kills + " / 15"
                : "Blue " + blueScore + "  -  " + redScore + " Red";
            GUI.Label(new Rect(w * 0.5f - 250f, 14f, 500f, 36f),
                timer + "    " + score, headingStyle);
            if (killFeedTimer > 0f)
                GUI.Label(new Rect(w * 0.5f - 250f, 52f, 500f, 30f), killFeed, smallStyle);

            string weaponText = player.Weapon.Name + "  " +
                (player.Reloading ? "RELOADING" : player.AmmoInMag + " / " + player.Weapon.Magazine) +
                "   Grenades " + player.Grenades;
            GUI.Label(new Rect(w - 430f, 20f, 406f, 36f), weaponText, labelStyle);

            if (GUI.Button(new Rect(w - 150f, 70f, 126f, 56f), "GRENADE", buttonStyle))
                playerController.QueueGrenade();
            if (GUI.Button(new Rect(w - 292f, 70f, 126f, 56f), "RELOAD", buttonStyle))
                playerController.QueueReload();
            if (GUI.Button(new Rect(24f, 96f, 110f, 48f), "MENU", buttonStyle))
            {
                state = State.Menu;
                foreach (Combatant c in Combatants)
                    if (c != null) Destroy(c.gameObject);
                Combatants.Clear();
                BuildWorld(selectedMap);
            }

            if (player.Dead)
                GUI.Label(new Rect(0f, h * 0.42f, w, 50f), "Respawning...", headingStyle);

            DrawStick(playerController.LeftStickActive, playerController.LeftStickOrigin,
                playerController.LeftStick, new Vector2(150f, h - 150f), h);
            DrawStick(playerController.RightStickActive, playerController.RightStickOrigin,
                playerController.RightStick, new Vector2(w - 150f, h - 150f), h);

            // Health bars over bots.
            foreach (Combatant c in Combatants)
            {
                if (c == null || c.IsPlayer || c.Dead) continue;
                Vector3 screen = mainCamera.WorldToScreenPoint(c.transform.position + Vector3.up * 2.25f);
                if (screen.z < 0f) continue;
                float scale = Screen.height / 720f;
                float x = screen.x / scale - 34f;
                float y = h - screen.y / scale;
                Bar(new Rect(x, y, 68f, 9f), c.Health / c.MaxHealth,
                    c.Team == TeamId.Red ? new Color(1f, 0.35f, 0.3f) : new Color(0.4f, 0.9f, 0.5f), "");
            }
        }

        void DrawStick(bool active, Vector2 originPixels, Vector2 value, Vector2 home, float h)
        {
            float scale = Screen.height / 720f;
            Vector2 center = active
                ? new Vector2(originPixels.x / scale, h - originPixels.y / scale)
                : home;
            GUI.color = new Color(1f, 1f, 1f, 0.22f);
            GUI.Box(new Rect(center.x - 72f, center.y - 72f, 144f, 144f), GUIContent.none);
            GUI.color = new Color(1f, 1f, 1f, 0.55f);
            Vector2 knob = center + new Vector2(value.x, -value.y) * 48f;
            GUI.Box(new Rect(knob.x - 34f, knob.y - 34f, 68f, 68f), GUIContent.none);
            GUI.color = Color.white;
        }

        void DrawResults(float w, float h)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.Box(new Rect(w * 0.5f - 360f, 90f, 720f, 500f), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(0f, 120f, w, 60f), centerMessage, titleStyle);

            List<Combatant> ranked = new List<Combatant>(Combatants);
            ranked.Sort((a, b) => b.Kills.CompareTo(a.Kills));
            float y = 210f;
            foreach (Combatant c in ranked)
            {
                if (c == null) continue;
                GUI.Label(new Rect(w * 0.5f - 300f, y, 600f, 34f),
                    c.DisplayName + "    Kills " + c.Kills + "    Deaths " + c.Deaths, labelStyle);
                y += 38f;
                if (y > 450f) break;
            }

            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.35f);
            if (GUI.Button(new Rect(w * 0.5f - 320f, 492f, 300f, 68f), "PLAY AGAIN", buttonStyle))
                StartMatch();
            GUI.backgroundColor = Color.white;
            if (GUI.Button(new Rect(w * 0.5f + 20f, 492f, 300f, 68f), "MENU", buttonStyle))
            {
                state = State.Menu;
                foreach (Combatant c in Combatants)
                    if (c != null) Destroy(c.gameObject);
                Combatants.Clear();
                BuildWorld(selectedMap);
            }
        }
    }
}
