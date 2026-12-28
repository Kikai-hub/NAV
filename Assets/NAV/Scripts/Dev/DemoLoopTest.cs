using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using NAV.Core.Save;
using NAV.Gameplay.AI;
using NAV.Gameplay.Bosses;
using NAV.Gameplay.Building;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Stats;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Demo;
using NAV.Gameplay.Equipment;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using NAV.Gameplay.Survival;
using NAV.UI;
using NAV.World.Encounters;
using NAV.World.Generation;
using NAV.World.TimeOfDay;

namespace NAV.Dev
{
    /// <summary>
    /// The whole demo from the first branch to the copper armour in a player build (2026-12-28): a build started with
    /// <c>-navDemoLoop</c> takes every step of the hints through the game's own systems - pickups, axe and pickaxe blows, a hunt,
    /// the campfire, the bed, the tanning rack, the Leshy, kiln, bloomery and forge - until the demo's last panel opens,
    /// then saves and quits. Every kind of material must first be got the way a player gets it; only then is the rest of the
    /// amount handed out. Lines start with "LOOP", failures with "LOOP FAIL".
    /// </summary>
    public class DemoLoopTest : MonoBehaviour
    {
        private const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

        private readonly HashSet<string> _earned = new();
        private readonly Dictionary<string, int> _errors = new();
        private int _fails;
        private WorldGenerator _world;
        private PlayerMotor _player;
        private PlayerInventory _bag;
        private PlayerCrafting _crafting;
        private PlayerEquipment _hands;
        private PlayerHealth _health;
        private WorldClock _clock;
        private ItemDatabase _items;
        private Dictionary<string, BuildingPieceDefinition> _pieces;
        private Vector3 _home;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Environment.GetCommandLineArgs().Contains("-navDemoLoop") || FindAnyObjectByType<DemoLoopTest>() != null)
            {
                return;
            }

            var host = new GameObject(nameof(DemoLoopTest));
            DontDestroyOnLoad(host);
            host.AddComponent<DemoLoopTest>();
        }

        private static void Log(string text) => Debug.Log("LOOP " + text);

        private void Check(string what, bool ok, string info = "")
        {
            _fails += ok ? 0 : 1;
            Log($"{(ok ? "ok  " : "FAIL")} {what}{(info.Length > 0 ? " | " + info : "")}");
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += Catch;
            yield return Run();
            Application.logMessageReceived -= Catch;
            foreach (KeyValuePair<string, int> error in _errors)
            {
                Check("no errors in the log", false, $"x{error.Value} {error.Key}");
            }

            Log($"DONE, {_fails} fail(s)");
            Application.Quit();
        }

        private void Catch(string message, string trace, LogType type)
        {
            if (type is LogType.Exception or LogType.Error or LogType.Assert)
            {
                string key = message.Split('\n')[0] + " @ " + (trace ?? "").Split('\n')[0];
                _errors[key] = _errors.TryGetValue(key, out int n) ? n + 1 : 1;
            }
        }

        private IEnumerator Until(Func<bool> done, float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end && !done();)
            {
                yield return null;
            }
        }

        private IEnumerator Run()
        {
            MainMenuUIController menu = null;
            yield return Until(() => (menu = FindAnyObjectByType<MainMenuUIController>()) != null, 30f);
            yield return null;
            TestCharacter.Use(fresh: true, keep: false);
            menu.LaunchNewGame("DemoLoop", 20261112);
            yield return Until(() => SceneManager.GetActiveScene().name == "WorldGenTest" && (_world = FindAnyObjectByType<WorldGenerator>()) != null
                && _world.HasCreatureWorld && (_player = FindAnyObjectByType<PlayerMotor>()) != null, 120f);
            if (_player == null)
            {
                Check("the world loads", false);
                yield break;
            }

            // The player's own mouse and keys stay out of it.
            if (!Application.isEditor)
            {
                foreach (var device in UnityEngine.InputSystem.InputSystem.devices.ToArray())
                {
                    UnityEngine.InputSystem.InputSystem.DisableDevice(device);
                }
            }

            yield return new WaitForSecondsRealtime(3f);
            _bag = _player.GetComponent<PlayerInventory>();
            _crafting = _player.GetComponent<PlayerCrafting>();
            _hands = _player.GetComponent<PlayerEquipment>();
            _health = _player.GetComponent<PlayerHealth>();
            _clock = FindAnyObjectByType<WorldClock>();
            var save = FindAnyObjectByType<SaveManager>();
            _items = (ItemDatabase)typeof(SaveManager).GetField("_itemDatabase", Any).GetValue(save);
            var database = typeof(SaveManager).GetField("_buildingPieceDatabase", Any).GetValue(save);
            _pieces = ((List<BuildingPieceDefinition>)typeof(BuildingPieceDatabase).GetField("_pieces", Any).GetValue(database)).Where(p => p != null).ToDictionary(p => p.name);
            _home = _player.transform.position;
            Check("demo mode is on", DemoMode.IsActive);
            FindAnyObjectByType<CreaturePopulation>().enabled = false; // the hunt and the fights are staged below
            _clock.SetTime(_clock.Day, 9f);

            // Branches, stones and whatever else lies about, picked up as with E.
            foreach (string id in new[] { "wood", "Rock", "Flint" })
            {
                yield return PickUp(id);
            }

            Give("wood", 60); Give("Rock", 40); Give("Flint", 12);
            Craft("WoodHammer");
            yield return Cabin();
            yield return AtBench("WoodWorkbenchPiece", new Vector3(0f, 0f, 1.5f));
            Craft("StoneAxe");
            yield return Gather(ToolType.Axe, "StoneAxe", "wood", true);
            // Not every deer has everything: up to six.
            for (int i = 0; i < 6 && !(_earned.Contains("RawMeat") && _earned.Contains("Hide")); i++)
            {
                yield return Hunt("Deer", "RawMeat", "Hide");
            }

            Check("meat and hide from the hunt", _earned.Contains("RawMeat") && _earned.Contains("Hide"));

            // Meat on the campfire, eaten.
            GameObject fire = Build("CampfirePiece", new Vector3(6f, 0f, 0f));
            var spit = fire != null ? Build("CookingRackPiece", new Vector3(6f, 0f, 0f))?.GetComponentInChildren<CookingStation>() : null;
            if (spit != null)
            {
                yield return new WaitForSeconds(1f); // it looks for the fire twice a second
                spit.Interact(_player.gameObject);
                Time.timeScale = 8f;
                yield return Until(() => spit.AnyReady, 40f);
                Time.timeScale = 1f;
                spit.Interact(_player.gameObject);
            }

            Check("meat cooked", Count("CookedMeat") > 0);
            var food = _player.GetComponentInChildren<PlayerFood>();
            int slot = Slot("CookedMeat");
            Check("meat eaten", slot >= 0 && food.TryEatFromSlot(slot) && food.ActiveFoods.Count > 0, $"health up to {_health.MaxHealth:0}");

            // Another beast, another meat; then what grows in the forest and the meadows.
            yield return Hunt("WildBoar", "RawBoarMeat");
            Check("boar meat from the hunt", _earned.Contains("RawBoarMeat"));
            if (spit != null && _earned.Contains("RawBoarMeat"))
            {
                foreach (string raw in new[] { "RawMeat", "Bone" })
                {
                    _bag.Inventory.RemoveItem(_items.Get(raw), Count(raw)); // the spit takes what comes first in the bag
                }

                spit.Interact(_player.gameObject);
                Time.timeScale = 8f;
                yield return Until(() => spit.AnyReady, 40f);
                Time.timeScale = 1f;
                spit.Interact(_player.gameObject);
                slot = Slot("RoastBoarMeat");
                Check("boar roasted and eaten", slot >= 0 && food.TryEatFromSlot(slot), $"health up to {_health.MaxHealth:0}");
            }

            yield return Forage("Mushroom", "ForestBiome");
            yield return Forage("WildStrawberry", "ForestBiome");
            slot = Slot("WildStrawberry");
            Check("strawberries eaten", slot >= 0 && food.TryEatFromSlot(slot) && food.ActiveFoods.Count == 3);
            Check("no cauldron in the demo", !DemoMode.Allows(_pieces["CauldronPiece"]));

            yield return Sleep();

            // Leather.
            yield return Smelt("TanningRackPiece", new Vector3(-2f, 0f, 1.5f), "Leather");
            yield return AtBench(null, new Vector3(0f, 0f, 1.5f));
            Check("tanning rack lifts the workbench", Level("BasicWorkbench") >= 2, $"level {Level("BasicWorkbench")}");

            yield return Leshy();
            yield return AtBench(null, new Vector3(0f, 0f, 1.5f));
            Craft("StonePickaxe");
            yield return Gather(ToolType.Pickaxe, "StonePickaxe", "CopperOre", false);
            Give("wood", 80); Give("Rock", 60);
            yield return Smelt("CharcoalKilnPiece", new Vector3(10f, 0f, 6f), "Charcoal");
            Give("Charcoal", 20); Give("CopperOre", 16);
            yield return Smelt("BloomeryPiece", new Vector3(10f, 0f, -6f), "CopperBar");

            // The forge and the armour.
            yield return AtBench("ForgePiece", new Vector3(0f, 0f, -1.5f));
            foreach (string id in DemoMode.Config.FinaleItems.Select(i => i.Id))
            {
                GiveFor(id);
                Craft(id);
            }

            yield return new WaitForSecondsRealtime(1f);
            var finale = FindAnyObjectByType<DemoFinaleUI>();
            Check("the demo's last panel opens", finale != null && (bool)typeof(DemoFinaleUI).GetField("_open", Any).GetValue(finale));
            save.Autosave();
            Check("saved", SaveSystem.CurrentSaveId != null, SaveSystem.CurrentSaveId);
        }

        // ---- The steps ----

        private IEnumerator PickUp(string id)
        {
            ItemPickup found = FindObjectsByType<ItemPickup>(FindObjectsSortMode.None)
                .Where(p => p.isActiveAndEnabled && p.Definition != null && p.Definition.Id == id)
                .OrderBy(p => (p.transform.position - _player.transform.position).sqrMagnitude).FirstOrDefault();
            if (found == null)
            {
                Check($"{id} lies in the world near the start", false);
                yield break;
            }

            float far = Vector3.Distance(found.transform.position, _home);
            int before = Count(id);
            found.Interact(_player.gameObject);
            yield return null;
            bool got = Count(id) > before;
            if (got) _earned.Add(id);
            Check($"picked up {id}", got, $"nearest {far:0} m from the start");
        }

        /// <summary>Goes to the biome and picks one there.</summary>
        private IEnumerator Forage(string id, string biome)
        {
            Vector3 to = Nearest(biome, 40f);
            to.y = _world.GroundHeight(to.x, to.z) + 0.3f;
            _player.Teleport(to, Quaternion.identity);
            yield return new WaitForSecondsRealtime(4f);
            yield return Until(() => _world.IsSettled, 30f);
            yield return PickUp(id);
            _player.Teleport(_home + Vector3.up * 0.6f, Quaternion.identity);
            yield return new WaitForSecondsRealtime(3f);
        }

        /// <summary>Blows with the tool on the nearest node that gives the item (a tree goes on as trunk and logs).</summary>
        private IEnumerator Gather(ToolType tool, string toolId, string itemId, bool tree)
        {
            Hold(toolId);
            ResourceNode node = null;
            for (int ring = 0; ring < 14 && node == null; ring++)
            {
                node = FindObjectsByType<ResourceNode>(FindObjectsSortMode.None)
                    .Where(n => n.isActiveAndEnabled && n.Definition != null && n.Definition.RequiredTool == tool
                        && (tree ? n.name.Contains("WoodNode") : Gives(n, itemId)))
                    .OrderBy(n => (n.transform.position - _player.transform.position).sqrMagnitude).FirstOrDefault();
                if (node == null)
                {
                    // To the biome that has it, a little further each time.
                    Vector3 to = Nearest("ForestBiome", 200f + ring * 250f);
                    to.y = _world.GroundHeight(to.x, to.z) + 0.3f;
                    _player.Teleport(to, Quaternion.identity);
                    yield return new WaitForSecondsRealtime(4f);
                    yield return Until(() => _world.IsSettled, 30f);
                }
            }

            if (node == null)
            {
                Check($"a source of {itemId} exists", false);
                yield break;
            }

            float far = Vector3.Distance(node.transform.position, _home);
            Vector3 at = node.transform.position;
            _player.Teleport(at + Vector3.right * 2f + Vector3.up * 0.3f, Quaternion.LookRotation(Vector3.left));
            int blows = 0;
            for (float end = Time.realtimeSinceStartup + 45f; Time.realtimeSinceStartup < end && !Loose(itemId, at);)
            {
                foreach (ResourceNode part in FindObjectsByType<ResourceNode>(FindObjectsSortMode.None)
                    .Where(n => n.isActiveAndEnabled && n.Definition != null && n.Definition.RequiredTool == tool && (n.transform.position - at).sqrMagnitude < (tree ? 14f * 14f : 9f)).ToList())
                {
                    if (tree && part != node && part.name.Contains("WoodNode")) continue; // the neighbours stay
                    blows += part.ReceiveMeleeHit(_player.gameObject, _hands.MainHandWeapon) ? 1 : 0;
                }

                yield return new WaitForSeconds(0.3f);
            }

            int got = Collect(itemId, at, 20f);
            if (got > 0) _earned.Add(itemId);
            Check($"{itemId} with the {toolId}", got > 0, $"{got} pcs, {blows} blows, {far:0} m from the start");
            _player.Teleport(_home + Vector3.up * 0.3f, Quaternion.identity);
            yield return new WaitForSecondsRealtime(3f);
        }

        private Vector3 Nearest(string biome, float from)
        {
            for (float radius = from; radius < 9000f; radius += 25f)
            {
                for (int angle = 0; angle < 360; angle += 15)
                {
                    Vector3 p = _home + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                    var found = _world.GetBiomeAt(p);
                    if (found != null && found.name == biome && _world.GroundHeight(p.x, p.z) > _world.SeaHeight + 2f)
                    {
                        Log($"     {biome}: {radius:0} m from the start");
                        return p;
                    }
                }
            }

            return _home;
        }

        private bool Gives(ResourceNode node, string itemId) => DemoMode.Yields(node.gameObject, i => i != null && i.Id == itemId);

        private bool Loose(string itemId, Vector3 near) => FindObjectsByType<ItemPickup>(FindObjectsSortMode.None)
            .Any(p => p.isActiveAndEnabled && p.Definition != null && p.Definition.Id == itemId && ItemPickup.Dropped.Contains(p) && (p.transform.position - near).sqrMagnitude < 400f);

        private int Collect(string itemId, Vector3 near, float radius)
        {
            int before = Count(itemId);
            foreach (ItemPickup drop in ItemPickup.Dropped.Where(p => p != null && p.isActiveAndEnabled && p.Definition != null && p.Definition.Id == itemId
                && (p.transform.position - near).sqrMagnitude < radius * radius).ToList())
            {
                drop.Interact(_player.gameObject);
            }

            return Count(itemId) - before;
        }

        private IEnumerator Hunt(string prefabName, params string[] loot)
        {
            GameObject prefab = Resources.FindObjectsOfTypeAll<Creature>().Select(c => c.gameObject).FirstOrDefault(g => !g.scene.IsValid() && g.name == prefabName);
            Vector3 at = _player.transform.position + _player.transform.forward * 6f;
            if (prefab == null || !UnityEngine.AI.NavMesh.SamplePosition(at, out UnityEngine.AI.NavMeshHit hit, 8f, UnityEngine.AI.NavMesh.AllAreas))
            {
                Check($"a {prefabName} to hunt", false);
                yield break;
            }

            var creature = Instantiate(prefab, hit.position, Quaternion.identity).GetComponent<Creature>();
            yield return new WaitForSeconds(0.5f);
            int blows = 0;
            while (creature != null && creature.IsAlive && blows++ < 60)
            {
                Vector3 way = (creature.transform.position - _player.transform.position).normalized;
                creature.TakeHit(new HitInfo(_hands.MainHandWeapon != null ? _hands.MainHandWeapon.Damage : 10f, DamageType.Slash, _player.transform, creature.transform.position, way));
                yield return new WaitForSeconds(0.2f);
            }

            Vector3 place = creature != null ? creature.transform.position : hit.position;
            yield return new WaitForSeconds(2f);
            foreach (string id in loot)
            {
                int got = Collect(id, place, 25f);
                if (got > 0) _earned.Add(id);
                Log($"     {id} from the {prefabName}: {got} pcs after {blows} blows");
            }
        }

        private IEnumerator Cabin()
        {
            Vector3 at = _home;
            for (int i = 0; i < 40; i++)
            {
                // Level ground without trees for the cabin.
                Vector3 p = _home + Quaternion.Euler(0f, i * 50f, 0f) * Vector3.forward * (i * 4f);
                float h = _world.GroundHeight(p.x, p.z);
                if (h > _world.SeaHeight + 1f && Mathf.Abs(_world.GroundHeight(p.x + 5f, p.z) - h) < 0.8f && Mathf.Abs(_world.GroundHeight(p.x, p.z + 5f) - h) < 0.8f
                    && !Physics.CheckBox(new Vector3(p.x, h + 4f, p.z), new Vector3(5f, 2.5f, 5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                {
                    at = new Vector3(p.x, h, p.z);
                    break;
                }
            }

            _home = at;
            _player.Teleport(_home + new Vector3(0f, 0.6f, -6f), Quaternion.identity);
            yield return new WaitForSecondsRealtime(2f);
            for (int x = -2; x <= 2; x++)
            {
                for (int z = -2; z <= 2; z++)
                {
                    Build("WoodFoundationPiece", new Vector3(x * 2f, 0f, z * 2f), 0.2f);
                    Build("WoodRoofPiece", new Vector3(x * 2f, 0f, z * 2f), 3f);
                }
            }

            foreach (int x in new[] { -2, 2 })
            {
                for (int z = -2; z <= 2; z++) Build("WoodWallPiece", new Vector3(x * 2.4f, 0f, z * 2f), 0.3f);
            }
        }

        private IEnumerator AtBench(string build, Vector3 offset)
        {
            if (build != null)
            {
                Build(build, offset, 0.35f);
            }

            // Walked up to: arriving by teleport inside a trigger does not count as entering it.
            var controller = _player.GetComponent<CharacterController>();
            // From the edge of the floor inwards (its step is too high to climb from the grass).
            _player.Teleport(_home + new Vector3(0f, 0.6f, -30f), Quaternion.identity);
            yield return new WaitForSeconds(0.5f);
            _player.Teleport(_home + new Vector3(0f, 0.8f, -4f), Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            for (float way = 0f; way < 3f; way += 0.06f)
            {
                controller.Move(new Vector3(0f, -0.02f, 0.06f));
                yield return null;
            }

            yield return Until(() => Workbench.AllWorkbenches.Any(b => b != null && _crafting.IsNear(b) && b.UsableTier > 0), 8f);
            foreach (Workbench bench in Workbench.AllWorkbenches.Where(b => b != null && _crafting.IsNear(b)))
            {
                _crafting.LearnStation(bench); // used with E
            }

            Check("a working bench at hand", Workbench.AllWorkbenches.Any(b => b != null && _crafting.IsNear(b) && b.UsableTier > 0),
                string.Join(", ", Workbench.AllWorkbenches.Where(b => b != null).Select(b => $"{b.Definition.name} level {b.UsableTier} roof {b.IsSheltered} near {_crafting.IsNear(b)}")) + $", player at {_player.transform.position - _home}");
        }

        private IEnumerator Sleep()
        {
            var sleep = _player.GetComponentInChildren<PlayerSleep>();
            Give("Hide", 4);
            GameObject bed = Build("WoodBedPiece", new Vector3(2.5f, 0f, 1f), 0.35f);
            _clock.SetTime(_clock.Day, 22.5f);
            int day = _clock.Day;
            foreach (Creature creature in Creature.All.ToList())
            {
                if (creature != null) Destroy(creature.gameObject);
            }

            string said = null;
            sleep.Message += text => said = text;
            yield return new WaitForSeconds(16f); // not right after a fight
            bool lay = bed != null && sleep.TrySleep(bed.GetComponentInChildren<Bed>());
            yield return Until(() => !sleep.IsSleeping, 40f);
            Check("a night slept in the bed", lay && _clock.Day > day && sleep.HasBed, lay ? $"day {day} -> {_clock.Day}, {_clock.Hour:0.0} h" : $"refused: {said}");
            _clock.SetTime(_clock.Day, 9f);
        }

        private IEnumerator Leshy()
        {
            var wrath = FindAnyObjectByType<ForestWrath>();
            Check("the Leshy is awake in spring", !wrath.IsLeshyAsleep);
            Vector3 forest = Nearest("ForestBiome", 20f);
            forest.y = _world.GroundHeight(forest.x, forest.z);

            _player.Teleport(forest + Vector3.up * 0.3f, Quaternion.identity);
            yield return new WaitForSecondsRealtime(6f);
            wrath.AddWrath(1000f);
            wrath.SummonNow();
            LeshyBoss boss = null;
            for (float end = Time.realtimeSinceStartup + 90f; Time.realtimeSinceStartup < end && (boss = FindAnyObjectByType<LeshyBoss>()) == null;)
            {
                _health.Heal(1000f);
                yield return null;
            }

            Check("the angry forest sends the Leshy", boss != null);
            if (boss == null)
            {
                yield break;
            }

            // He fights a while: he has to reach the player and strike.
            var creature = boss.GetComponent<Creature>();
            int struck = 0;
            boss.Struck += (_, _, _) => struck++;
            for (float end = Time.realtimeSinceStartup + 40f; Time.realtimeSinceStartup < end && struck < 2;)
            {
                _health.Heal(1000f);
                yield return null;
            }

            Check("the Leshy fights", struck > 0, $"{struck} blows");
            float health = creature.MaxHealth;
            for (int i = 0; i < 200 && creature != null && creature.IsAlive; i++)
            {
                _health.Heal(1000f);
                creature.TakeHit(new HitInfo(40f, DamageType.Slash, _player.transform, creature.transform.position, Vector3.forward));
                yield return new WaitForSeconds(0.15f);
            }

            Vector3 at = creature != null ? creature.transform.position : _player.transform.position;
            yield return new WaitForSeconds(6f);
            int got = Collect("LeshyHeartwood", at, 40f);
            if (got > 0) _earned.Add("LeshyHeartwood");
            Check("the Leshy falls and leaves heartwood", got > 0, $"{got} pcs, he had {health:0} health");
            _player.Teleport(_home + Vector3.up * 0.6f, Quaternion.identity);
            yield return new WaitForSecondsRealtime(4f);
        }

        private IEnumerator Smelt(string piece, Vector3 offset, string output)
        {
            GameObject built = Build(piece, offset);
            var station = built != null ? built.GetComponentInChildren<ProcessingStation>() : null;
            if (station == null)
            {
                Check($"{piece} works", false, "no station");
                yield break;
            }

            _player.Teleport(built.transform.position + new Vector3(2.5f, 0.5f, 0f), Quaternion.identity);
            station.Interact(_player.gameObject);
            yield return new WaitForSeconds(0.2f);
            Vector3 at = built.transform.position;
            Time.timeScale = 10f;
            yield return Until(() => ItemPickup.Dropped.Any(p => p != null && p.Definition != null && p.Definition.Id == output), 60f);
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.5f);
            int got = Collect(output, at, 12f);
            if (got > 0) _earned.Add(output);
            Check($"{output} out of the {piece}", got > 0, $"{got} pcs");
        }

        // ---- Small things ----

        private int Count(string id) => _bag.Inventory.GetTotalQuantity(_items.Get(id));

        private int Slot(string id)
        {
            for (int i = 0; i < _bag.Inventory.Slots.Count; i++)
            {
                if (!_bag.Inventory.Slots[i].IsEmpty && _bag.Inventory.Slots[i].Definition.Id == id) return i;
            }

            return -1;
        }

        private int Level(string bench) => Workbench.AllWorkbenches.Where(b => b != null && b.Definition != null && b.Definition.name == bench).Select(b => b.UsableTier).DefaultIfEmpty(0).Max();

        /// <summary>More of a thing the run has already got by itself.</summary>
        private void Give(string id, int amount)
        {
            if (!_earned.Contains(id))
            {
                Check($"{id} was got in the game before it is needed", false);
            }

            int missing = amount - Count(id);
            if (missing > 0) _bag.Inventory.AddItem(_items.Get(id), missing);
        }

        private void GiveFor(string id)
        {
            RecipeDefinition recipe = Recipe(id);
            if (recipe == null) return;
            foreach (var ingredient in recipe.Ingredients) Give(ingredient.Item.Id, ingredient.Amount);
        }

        private RecipeDefinition Recipe(string id) => _crafting.KnownRecipes.FirstOrDefault(r => r != null && r.OutputItem != null && r.OutputItem.Id == id && DemoMode.Allows(r));

        private void Craft(string id)
        {
            RecipeDefinition recipe = Recipe(id);
            if (recipe == null)
            {
                Check($"craft {id}", false, "no recipe in the demo");
                return;
            }

            GiveFor(id);
            bool seen = _crafting.IsUnlocked(recipe);
            bool ok = _crafting.TryCraft(recipe);
            Check($"craft {id}", ok && seen, $"station level {_crafting.GetStationLevel(recipe.Station)} of {recipe.RequiredWorkbenchTier}, recipe {(seen ? "open" : "NOT OPEN")}, "
                + string.Join(", ", recipe.Ingredients.Select(i => $"{i.Item.Id} {i.Amount}")));
        }

        private void Hold(string id)
        {
            _hands.Restore(_items.Get(id));
        }

        private GameObject Build(string piece, Vector3 offset, float up = 0f)
        {
            if (!_pieces.TryGetValue(piece, out BuildingPieceDefinition definition) || !DemoMode.Allows(definition))
            {
                Check($"build {piece}", false, "not in the demo");
                return null;
            }

            foreach (var cost in definition.Cost)
            {
                if (!_earned.Contains(cost.Item.Id)) Check($"build {piece}", false, $"needs {cost.Item.Id}, not got yet");
            }

            Vector3 at = _home + offset;
            at.y = up > 0f ? _home.y + up : _world.GroundHeight(at.x, at.z);
            BuildingPiece built = PiecePlacer.Place(definition, at, Quaternion.identity);
            return built != null ? built.gameObject : null;
        }
    }
}
