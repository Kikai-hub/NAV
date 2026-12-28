using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using NAV.Core.Save;
using NAV.Core.Settings;
using NAV.Gameplay.AI;
using NAV.Gameplay.Items;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Player;
using NAV.World.Encounters;
using NAV.World.Generation;
using NAV.World.TimeOfDay;
using NAV.World.Weather;

namespace NAV.UI
{
    /// <summary>
    /// The developer console (developer's request 2026-11-10): switched on in Settings >
    /// Controls > Developer, opened and closed with ` (the key under Esc - Ё on a Russian
    /// layout). A band across the top: the output, a line to type in; Enter runs it, Up/Down go
    /// through the last commands, Tab completes a command name, Esc or ` closes. The player's
    /// controls pause while it is open. Errors from the game are printed here too. Commands:
    /// DevConsole.Register (the ones below, and any system's own - the map's "reveal").
    /// </summary>
    public class DevConsoleUI : MonoBehaviour
    {
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _style;
        [SerializeField] private PlayerInputHandler _input;
        [SerializeField] private ItemDatabase _items;
        [Tooltip("What 'spawn' can make (Prefabs/Creatures, Prefabs/Bosses).")]
        [SerializeField] private GameObject[] _creatures = new GameObject[0];
        [SerializeField, Min(10)] private int _maxLines = 200;

        private readonly List<string> _history = new();
        private int _historyIndex;
        private VisualElement _panel;
        private ScrollView _log;
        private TextField _field;
        private PlayerMotor _player;

        /// <summary>Open now (the chat and other keys wait).</summary>
        public static bool IsOpen { get; private set; }

        private void Awake()
        {
            if (_panelSettings == null)
            {
                Debug.LogError($"{nameof(DevConsoleUI)} on '{name}' has no Panel Settings.", this);
                enabled = false;
                return;
            }

            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            document.sortingOrder = 90;
            VisualElement root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            if (_style != null)
            {
                root.styleSheets.Add(_style);
            }

            _panel = new VisualElement(); _panel.AddToClassList(NAV.Core.Localization.Loc.NoLocClass);
            _panel.AddToClassList("console");
            _panel.AddToClassList("console--hidden");
            root.Add(_panel);
            var title = new Label("Developer console - help for the commands, ` or Esc to close");
            title.AddToClassList("console__title");
            _panel.Add(title);
            _log = new ScrollView(ScrollViewMode.Vertical);
            _log.AddToClassList("console__log");
            _panel.Add(_log);
            _field = new TextField();
            _field.AddToClassList("console__input");
            _panel.Add(_field);
            _field.RegisterCallback<KeyDownEvent>(HandleKey, TrickleDown.TrickleDown);

            RegisterCommands();
        }

        private void OnEnable()
        {
            DevConsole.Printed += AddLine;
            Application.logMessageReceived += HandleLog;
        }

        private void OnDisable()
        {
            DevConsole.Printed -= AddLine;
            Application.logMessageReceived -= HandleLog;
            if (IsOpen)
            {
                SetOpen(false);
            }
        }

        private void HandleLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception)
            {
                AddLine("[error] " + message);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.backquoteKey.wasPressedThisFrame)
            {
                if (IsOpen)
                {
                    SetOpen(false);
                }
                else if (GameSettings.Current.DevConsole && NAV.Gameplay.Demo.DemoMode.AllowsDevConsole && !ChatUI.IsTyping && (_input == null || !_input.MenuOpen))
                {
                    SetOpen(true);
                }
            }
            else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame)
            {
                SetOpen(false);
            }
        }

        private void SetOpen(bool open)
        {
            IsOpen = open;
            _panel.EnableInClassList("console--hidden", !open);
            _input?.SetMenuOpen(open);
            _input?.SetTextEntry(open);
            if (open)
            {
                _field.value = string.Empty;
                // The ` that opened it lands in the field a moment later - clear it then.
                _field.schedule.Execute(() =>
                {
                    _field.value = _field.value.Replace("`", string.Empty).Replace("ё", string.Empty).Replace("Ё", string.Empty);
                    _field.Focus();
                }).StartingIn(30);
            }
            else
            {
                _field.Blur();
            }
        }

        private void HandleKey(KeyDownEvent evt)
        {
            switch (evt.keyCode)
            {
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    string line = _field.value.Replace("`", string.Empty);
                    _field.value = string.Empty;
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        _history.Add(line);
                        _historyIndex = _history.Count;
                        DevConsole.Execute(line);
                    }

                    evt.StopPropagation();
                    // Enter ends the field's editing; a plain Focus() on the already focused field
                    // would not start it again, and the next command would be typed into nothing.
                    _field.schedule.Execute(() =>
                    {
                        _field.Blur();
                        _field.Focus();
                    });
                    break;
                case KeyCode.UpArrow:
                    if (_history.Count > 0)
                    {
                        _historyIndex = Mathf.Max(0, _historyIndex - 1);
                        SetField(_history[_historyIndex]);
                    }

                    evt.StopPropagation();
                    break;
                case KeyCode.DownArrow:
                    _historyIndex = Mathf.Min(_history.Count, _historyIndex + 1);
                    SetField(_historyIndex < _history.Count ? _history[_historyIndex] : string.Empty);
                    evt.StopPropagation();
                    break;
                case KeyCode.Tab:
                    string[] matches = DevConsole.Complete(_field.value.Trim()).ToArray();
                    if (matches.Length == 1)
                    {
                        SetField(matches[0] + " ");
                    }
                    else if (matches.Length > 1)
                    {
                        AddLine(string.Join("  ", matches));
                    }

                    evt.StopPropagation();
                    break;
            }
        }

        private void SetField(string text)
        {
            _field.value = text;
            _field.schedule.Execute(() => _field.SelectRange(text.Length, text.Length));
        }

        private void AddLine(string text)
        {
            if (_log == null)
            {
                return;
            }

            foreach (string part in text.Split('\n'))
            {
                var label = new Label(part);
                label.AddToClassList("console__line");
                if (part.StartsWith("> "))
                {
                    label.AddToClassList("console__line--command");
                }
                else if (part.StartsWith("[error]") || part.StartsWith("Error") || part.StartsWith("Unknown"))
                {
                    label.AddToClassList("console__line--error");
                }

                _log.Add(label);
            }

            while (_log.contentContainer.childCount > _maxLines)
            {
                _log.contentContainer.RemoveAt(0);
            }

            _log.schedule.Execute(() => _log.scrollOffset = new Vector2(0f, float.MaxValue));
        }

        // ---------------------------------------------------------------- commands

        private PlayerMotor Player => _player != null ? _player : _player = FindAnyObjectByType<PlayerMotor>();

        private void RegisterCommands()
        {
            DevConsole.Register("help", "help [command]", "Lists the commands, or tells about one.", args =>
            {
                if (args.Length > 0)
                {
                    DevConsole.Command one = DevConsole.All.FirstOrDefault(c => string.Equals(c.Name, args[0], StringComparison.OrdinalIgnoreCase));
                    return one != null ? $"{one.Usage} - {one.Help}" : $"No command '{args[0]}'.";
                }

                return string.Join("\n", DevConsole.All.Select(c => $"{c.Usage}  -  {c.Help}"));
            });
            StatConsoleCommands.Register(() => Player);
            HousingConsoleCommands.Register(() => Player);
            BuildingConsoleCommands.Register(() => Player);
            SkillConsoleCommands.Register(() => Player);
            StoryConsoleCommands.Register(() => Player);
            EncounterConsoleCommands.Register(() => Player);
            DevConsole.Register("clear", "clear", "Clears the console.", _ =>
            {
                _log.Clear();
                return null;
            });
            DevConsole.Register("give", "give <itemId> [count]", "Puts items into the inventory (items lists the ids).", args =>
            {
                if (args.Length == 0)
                {
                    throw new ArgumentException("Which item?");
                }

                ItemDefinition item = FindItem(args[0]);
                if (item == null)
                {
                    return $"No item '{args[0]}'. Try: items {args[0]}";
                }

                int count = Mathf.Max(1, DevConsole.Int(args, 1, 1));
                int left = Player.GetComponent<PlayerInventory>().Inventory.AddItem(item, count);
                return $"Gave {count - left} {item.DisplayName} ({item.Id}){(left > 0 ? $" - {left} did not fit" : string.Empty)}.";
            });
            DevConsole.Register("items", "items [filter]", "Lists item ids (containing the filter).", args =>
            {
                string filter = args.Length > 0 ? args[0] : string.Empty;
                IEnumerable<ItemDefinition> all = _items != null ? _items.Items : Enumerable.Empty<ItemDefinition>();
                var found = all.Where(i => i != null && (i.Id.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                    || i.DisplayName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)).Select(i => $"{i.Id} ({i.DisplayName})").ToList();
                return found.Count == 0 ? "Nothing." : string.Join(", ", found.Take(80)) + (found.Count > 80 ? $" ... and {found.Count - 80} more" : string.Empty);
            });
            DevConsole.Register("heal", "heal", "Full health.", _ =>
            {
                var health = Player.GetComponent<PlayerHealth>();
                health.SetHealth(health.MaxHealth);
                return "Healed.";
            });
            DevConsole.Register("god", "god", "No damage on/off.", _ =>
            {
                var health = Player.GetComponent<PlayerHealth>();
                health.Invulnerable = !health.Invulnerable;
                return health.Invulnerable ? "God mode ON." : "God mode off.";
            });
            DevConsole.Register("pos", "pos", "Where the player is (and the biome).", _ =>
            {
                Vector3 p = Player.transform.position;
                var world = FindAnyObjectByType<WorldGenerator>();
                var biome = world != null ? world.GetBiomeAt(p) : null;
                return $"x {p.x:F1}  y {p.y:F1}  z {p.z:F1}  {(biome != null ? biome.name : string.Empty)}";
            });
            DevConsole.Register("tp", "tp <x> <z> | tp <x> <y> <z> | tp spawn", "Teleports the player (onto the ground for x z).", args =>
            {
                var world = FindAnyObjectByType<WorldGenerator>();
                Vector3 target;
                if (args.Length == 1 && args[0].Equals("spawn", StringComparison.OrdinalIgnoreCase))
                {
                    if (world == null || !world.HasSpawnPoint)
                    {
                        return "No spawn point.";
                    }

                    target = world.SpawnPoint;
                }
                else if (args.Length >= 3)
                {
                    target = new Vector3(DevConsole.Float(args, 0, "x"), DevConsole.Float(args, 1, "y"), DevConsole.Float(args, 2, "z"));
                }
                else
                {
                    float x = DevConsole.Float(args, 0, "x");
                    float z = DevConsole.Float(args, 1, "z");
                    target = new Vector3(x, world != null ? world.GroundHeight(x, z) + 0.5f : Player.transform.position.y, z);
                }

                Player.Teleport(target, Player.transform.rotation);
                return $"Teleported to {target.x:F0} {target.y:F0} {target.z:F0}.";
            });
            DevConsole.Register("time", "time <hour> [day]", "Sets the time of day (0-24).", args =>
            {
                var clock = FindAnyObjectByType<WorldClock>();
                if (clock == null)
                {
                    return "No clock.";
                }

                float hour = Mathf.Repeat(DevConsole.Float(args, 0, "the hour"), 24f);
                int day = DevConsole.Int(args, 1, clock.Day);
                clock.SetTime(day, hour);
                return $"Day {day}, {Mathf.FloorToInt(hour):00}:{Mathf.FloorToInt(hour % 1f * 60f):00}.";
            });
            DevConsole.Register("weather", "weather [id]", "Lists the weathers, or switches to one now.", args =>
            {
                var weather = FindAnyObjectByType<WeatherSystem>();
                if (weather == null)
                {
                    return "No weather system.";
                }

                if (args.Length == 0)
                {
                    return "Now: " + (weather.Current != null ? weather.Current.Id : "-") + ". All: " + string.Join(", ", weather.Weathers.Where(w => w != null).Select(w => w.Id));
                }

                WeatherDefinition found = weather.Weathers.FirstOrDefault(w => w != null && string.Equals(w.Id, args[0], StringComparison.OrdinalIgnoreCase));
                if (found == null)
                {
                    return $"No weather '{args[0]}'.";
                }

                weather.SetWeather(found, false);
                return $"Weather: {found.Id}.";
            });
            DevConsole.Register("timescale", "timescale <x>", "Game speed (1 = normal).", args =>
            {
                Time.timeScale = Mathf.Clamp(DevConsole.Float(args, 0, "the speed"), 0f, 20f);
                return $"Time scale {Time.timeScale:0.##}.";
            });
            DevConsole.Register("spawn", "spawn <creature> [count]", "Spawns creatures in front of the player (no name = the list).", args =>
            {
                if (args.Length == 0)
                {
                    return "Creatures: " + string.Join(", ", _creatures.Where(c => c != null).Select(c => c.name));
                }

                GameObject prefab = _creatures.FirstOrDefault(c => c != null && c.name.StartsWith(args[0], StringComparison.OrdinalIgnoreCase));
                if (prefab == null)
                {
                    return $"No creature '{args[0]}'. Type spawn for the list.";
                }

                int count = Mathf.Clamp(DevConsole.Int(args, 1, 1), 1, 20);
                int made = 0;
                for (int i = 0; i < count; i++)
                {
                    Vector3 around = Player.transform.position + Player.transform.forward * 8f + new Vector3(UnityEngine.Random.Range(-3f, 3f), 0f, UnityEngine.Random.Range(-3f, 3f));
                    if (NavMesh.SamplePosition(around, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                    {
                        Instantiate(prefab, hit.position, Quaternion.LookRotation(-Player.transform.forward));
                        made++;
                    }
                }

                return made > 0 ? $"Spawned {made} {prefab.name}." : "No NavMesh in front of the player.";
            });
            DevConsole.Register("killall", "killall [radius]", "Kills the creatures around the player (default 40 m).", args =>
            {
                float radius = args.Length > 0 ? DevConsole.Float(args, 0, "the radius") : 40f;
                int killed = 0;
                foreach (Creature creature in Creature.All.ToList())
                {
                    if (creature != null && creature.IsAlive && Vector3.Distance(creature.transform.position, Player.transform.position) <= radius)
                    {
                        creature.TakeDamage(creature.MaxHealth * 10f);
                        killed++;
                    }
                }

                return $"Killed {killed}.";
            });
            DevConsole.Register("leshy", "leshy [angry|peaceful]", "Brings the Leshy now (angry by default).", args =>
            {
                var wrath = FindAnyObjectByType<ForestWrath>();
                if (wrath == null)
                {
                    return "No ForestWrath here.";
                }

                bool peaceful = args.Length > 0 && args[0].StartsWith("p", StringComparison.OrdinalIgnoreCase);
                wrath.AddWrath(peaceful ? -wrath.Wrath : 24f - wrath.Wrath);
                wrath.SummonNow();
                return peaceful ? "A peaceful Leshy is coming (the omen first)." : "An angry Leshy is coming (the omen first).";
            });
            DevConsole.Register("wrath", "wrath [value]", "Shows or sets the forest's wrath.", args =>
            {
                var wrath = FindAnyObjectByType<ForestWrath>();
                if (wrath == null)
                {
                    return "No ForestWrath here.";
                }

                if (args.Length > 0)
                {
                    wrath.AddWrath(DevConsole.Float(args, 0, "the wrath") - wrath.Wrath);
                }

                return $"Wrath {wrath.Wrath:F1}, Leshy killed {wrath.Defeats} times, cooldown {wrath.CooldownSeconds:F0} s.";
            });
            DevConsole.Register("season", "season [next|spring|summer|autumn|winter]", "Shows the season or plays the year forward to the next one / to the start of the named one.", args =>
            {
                var seasons = NAV.World.Seasons.SeasonSystem.Instance;
                if (seasons == null || !seasons.IsReady)
                {
                    return "No seasons in this world.";
                }

                if (args.Length > 0)
                {
                    string target = args[0].ToLowerInvariant();
                    if (target == "next")
                    {
                        seasons.SkipToNextSeason();
                    }
                    else
                    {
                        if (!Enum.TryParse(target, true, out NAV.World.Seasons.Season wanted))
                        {
                            return "Unknown season: next, spring, summer, autumn or winter.";
                        }

                        for (int i = 0; i < 4 && seasons.CurrentSeason != wanted; i++)
                        {
                            seasons.SkipToNextSeason();
                        }
                    }
                }

                var wrath = FindAnyObjectByType<ForestWrath>();
                string leshy = wrath != null && wrath.IsLeshyAsleep ? ", the Leshy sleeps" : "";
                return $"{seasons.CurrentSeason}, day {seasons.DayOfSeason} of the season (day of year {seasons.DayOfYear:F1}){leshy}.";
            });
            DevConsole.Register("snow", "snow [0..1]", "Shows how much snow lies, or lays that much now (it melts back to what the season allows).", args =>
            {
                var snow = NAV.World.Weather.SnowCover.Instance;
                if (snow == null)
                {
                    return "No snow system in this world.";
                }

                if (args.Length > 0)
                {
                    snow.SetCover(DevConsole.Float(args, 0, "the cover"));
                }

                return $"Snow cover {snow.Cover:F2}.";
            });
            DevConsole.Register("herbs", "herbs [regrow]", "Picked wild herbs waiting to grow back; regrow - all of them now.", args =>
            {
                var regrowth = NAV.World.Plants.PlantRegrowth.Instance;
                if (regrowth == null)
                {
                    return "No PlantRegrowth in this world (NAV > Settlement > Set Up Herbs).";
                }

                if (args.Length > 0 && args[0].ToLowerInvariant() == "regrow")
                {
                    return $"{regrowth.RegrowAllNow()} herb(s) grow back now.";
                }

                return $"{regrowth.WaitingCount} picked herb(s) waiting to grow back.";
            });

            DevConsole.Register("jobs", "jobs", "What each resident's job is doing now (VILLAGE_PLAN V8).", _ =>
            {
                var npcs = NAV.Gameplay.Npc.NpcManager.Instance;
                if (npcs == null || npcs.Residents.Count == 0)
                {
                    return "No residents.";
                }

                var text = new System.Text.StringBuilder();
                foreach (var actor in npcs.Residents)
                {
                    if (actor == null)
                    {
                        continue;
                    }

                    var brain = actor.GetComponent<NAV.Gameplay.Npc.NpcBrain>();
                    var job = brain.Job;
                    text.AppendLine($"{actor.name}: {brain.Activity}/{brain.State} - {(job != null ? job.Status : "no job")}");
                }

                return text.ToString().TrimEnd();
            });

            DevConsole.Register("npc", "npc [spawn <id>|home|work|hit <dmg>|revive]", "Village residents: lists them; spawns one in front of you; gives the nearest one the nearest bed as home / your spot as work; hurts or revives the nearest one.", args =>
            {
                var npcs = NAV.Gameplay.Npc.NpcManager.Instance;
                if (npcs == null)
                {
                    return "No residents system in this world.";
                }

                if (Player == null)
                {
                    return "No player.";
                }

                string action = args.Length > 0 ? args[0].ToLowerInvariant() : string.Empty;
                Vector3 here = Player.transform.position;
                if (action == "spawn")
                {
                    string id = args.Length > 1 ? args[1] : (npcs.Definitions.Count > 0 && npcs.Definitions[0] != null ? npcs.Definitions[0].Id : string.Empty);
                    var definition = npcs.DefinitionById(id);
                    if (definition == null)
                    {
                        return "Definitions: " + string.Join(", ", npcs.Definitions.Where(d => d != null).Select(d => d.Id)) + ".";
                    }

                    npcs.Spawn(definition, here + Player.transform.forward * 2.5f, Player.transform.eulerAngles.y + 180f);
                }
                else if (action.Length > 0)
                {
                    var actor = npcs.Nearest(here);
                    if (actor == null)
                    {
                        return "No residents.";
                    }

                    var brain = actor.GetComponent<NAV.Gameplay.Npc.NpcBrain>();
                    switch (action)
                    {
                        case "home":
                            var bed = NAV.Gameplay.Building.Bed.FindNear(here, 30f);
                            if (bed == null)
                            {
                                return "No bed within 30 m.";
                            }

                            brain.HomePosition = bed.transform.position;
                            break;
                        case "work":
                            brain.WorkPosition = here;
                            break;
                        case "hit":
                            actor.TakeDamage(args.Length > 1 ? DevConsole.Float(args, 1, "the damage") : 30f);
                            actor.ReactToHit((actor.transform.position - here).normalized);
                            break;
                        case "revive":
                            if (!actor.Recover(actor.MaxHealth * 0.3f))
                            {
                                return $"{actor.name} is not down.";
                            }

                            break;
                        default:
                            return "Unknown: npc, npc spawn <id>, npc home, npc work, npc hit <dmg>, npc revive.";
                    }
                }

                if (npcs.Residents.Count == 0)
                {
                    return "No residents.";
                }

                var lines = new List<string>();
                foreach (var actor in npcs.Residents)
                {
                    if (actor == null)
                    {
                        continue;
                    }

                    var brain = actor.GetComponent<NAV.Gameplay.Npc.NpcBrain>();
                    string down = actor.State == NAV.Gameplay.Npc.NpcLifeState.Downed ? $", {actor.BleedOutHoursLeft:F1} h to save" : "";
                    lines.Add($"{actor.name}: {actor.State} {actor.CurrentHealth:F0}/{actor.MaxHealth:F0} hp{down}, {brain.State} ({brain.Activity}), " +
                        $"{(brain.IsHomeless ? "homeless" : "has home")}, {(brain.WorkPosition.HasValue ? "has work" : "no work")}, " +
                        $"{Vector3.Distance(here, actor.transform.position):F0} m{(actor.gameObject.activeSelf ? "" : ", away")}");
                }

                return string.Join("\n", lines);
            });
            DevConsole.Register("tree","tree [plant <species>|grow <days>]", "Planted trees: shows them, plants one in front of you (ignores the rules) or makes every planted tree this many growing days older.", args =>
            {
                var growth = NAV.World.Trees.TreeGrowthSystem.Instance;
                if (growth == null)
                {
                    return "No tree growth in this world.";
                }

                string action = args.Length > 0 ? args[0].ToLowerInvariant() : string.Empty;
                if (action == "plant")
                {
                    string id = args.Length > 1 ? args[1] : string.Empty;
                    NAV.World.Trees.TreeSpeciesDefinition species = null;
                    var names = new List<string>();
                    foreach (var candidate in growth.Species)
                    {
                        if (candidate == null)
                        {
                            continue;
                        }

                        names.Add(candidate.Id);
                        if (string.Equals(candidate.Id, id, StringComparison.OrdinalIgnoreCase))
                        {
                            species = candidate;
                        }
                    }

                    if (species == null || Player == null)
                    {
                        return "Species: " + string.Join(", ", names) + ".";
                    }

                    var world = FindAnyObjectByType<NAV.World.Generation.WorldGenerator>();
                    Vector3 spot = Player.transform.position + Player.transform.forward * 3f;
                    if (world != null)
                    {
                        spot.y = world.GroundHeight(spot.x, spot.z);
                    }

                    growth.Plant(species, spot, UnityEngine.Random.Range(0f, 360f));
                }
                else if (action == "grow")
                {
                    growth.GrowAll(DevConsole.Float(args, 1, "the days"));
                }
                else if (action.Length > 0)
                {
                    return "Unknown: tree, tree plant <species>, tree grow <days>.";
                }

                return growth.Describe();
            });
            DevConsole.Register("village","village [found|level N|reset]", "The player's village: shows it, founds one around you (no seat needed, it starts dormant), sets its level (the fence moves) or removes it.", args =>
            {
                var village = NAV.Gameplay.Settlements.Settlement.Instance;
                if (village == null)
                {
                    return "No village system in this world.";
                }

                string action = args.Length > 0 ? args[0].ToLowerInvariant() : string.Empty;
                if (action == "found")
                {
                    if (Player == null)
                    {
                        return "No player.";
                    }

                    if (village.IsFounded)
                    {
                        return "The village is already founded - 'village reset' first.";
                    }

                    village.DebugFoundAt(Player.transform.position, Player.transform.eulerAngles.y);
                }
                else if (action == "level")
                {
                    if (!village.IsFounded)
                    {
                        return "No village yet.";
                    }

                    village.SetLevel(DevConsole.Int(args, 1, village.Level + 1));
                }
                else if (action == "reset")
                {
                    village.Abandon();
                    return "The village is removed.";
                }
                else if (action.Length > 0)
                {
                    return "Unknown: village, village found, village level N, village reset.";
                }

                if (!village.IsFounded)
                {
                    return "No village yet: build the chief's seat in your house.";
                }

                string seat = village.IsDormant ? "dormant (no chief's seat)" : $"seat at {village.Seat.transform.position:F0}";
                return $"Village level {village.Level}, radius {village.Radius:F0} m, centre {village.Centre:F0}, {seat}, fence {village.Fence.PostCount} parts / {village.Fence.GateCount} gates.";
            });
            DevConsole.Register("seed", "seed","The world's seed.", _ => $"Seed {SaveSystem.CurrentSeed}, world '{SaveSystem.CurrentWorldName}'.");
        }

        private ItemDefinition FindItem(string id)
        {
            if (_items == null)
            {
                return null;
            }

            return _items.Items.FirstOrDefault(i => i != null && string.Equals(i.Id, id, StringComparison.OrdinalIgnoreCase))
                ?? _items.Items.FirstOrDefault(i => i != null && string.Equals(i.DisplayName.Replace(" ", string.Empty), id, StringComparison.OrdinalIgnoreCase));
        }
    }
}
