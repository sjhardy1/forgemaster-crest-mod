using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ForgemasterCrest;

/// <summary>
/// The fight in the first room of the chapel. The room it's a copy of has one already, but with
/// other enemies. Those that it's missing are taken from another fight in the Deep Docks.
/// </summary>
internal static class ChapelGauntlet
{
    private const string BattleName = "Battle Scene";

    private const string Shoveller = "Dock Worker";
    private const string Sifter = "Shield Dockworker";
    private const string FlintstoneFlyer = "Dock Flyer";
    private const string FlintflameFlyer = "Dock Bomber";
    private const string DeepDiver = "Dock Charger";

    /// <summary>They break through the ceiling from here.</summary>
    private const float Above = 34.4f;

    /// <param name="delay">In seconds.</param>
    /// <param name="remaining">The next wave starts once this many enemies are left.</param>
    private readonly struct Wave(float delay, int remaining, params (string Enemy, float X, float Y)[] enemies)
    {
        internal readonly float Delay = delay;
        internal readonly int Remaining = remaining;
        internal readonly (string Enemy, float X, float Y)[] Enemies = enemies;
    }

    /// <summary>The middle of the arena is at x = 24.5.</summary>
    private static readonly Wave[] Waves =
    [
        new(0.5f, 1, (Shoveller, 25.7f, 21.7f)),
        new(0f, 0, (FlintstoneFlyer, 18.9f, Above), (FlintstoneFlyer, 30.9f, Above)),
        new(1f, 0, (FlintflameFlyer, 24.5f, Above), (FlintstoneFlyer, 32f, Above)),
        new(1f, 0, (Sifter, 29.7f, 21.1f), (FlintstoneFlyer, 17.5f, Above), (FlintstoneFlyer, 31.5f, Above)),
        new(2f, 0, (DeepDiver, 24.5f, Above)),
    ];

    /// <summary>How many to take from the other fight.</summary>
    private static readonly Dictionary<string, int> Missing = new()
    {
        [FlintflameFlyer] = 1,
        [DeepDiver] = 1,
        [FlintstoneFlyer] = 2,
    };

    private static readonly SceneDonor Donor = new("Dock_03c");
    private static readonly List<GameObject> Taken = [];

    internal static bool IsLoaded => Taken.Count > 0;

    internal static bool IsBeaten(string roomName) =>
        SceneData.instance.PersistentBools.TryGetValue(roomName, BattleName, out PersistentItemData<bool> beaten)
        && beaten.Value;

    internal static IEnumerator Load()
    {
        Release();
        return Donor.Load(TakeEnemies);
    }

    private static void TakeEnemies(Scene scene)
    {
        // Only those that are part of the fight know how to wait for it and make an entrance.
        foreach (IGrouping<string, HealthManager> enemies in Chapel.InScene<HealthManager>(scene)
                     .Where(enemy => enemy.gameObject.activeInHierarchy && enemy.GetComponentInParent<BattleWave>())
                     .GroupBy(enemy => KindOf(enemy.gameObject)).ToArray())
        {
            if (!Missing.TryGetValue(enemies.Key, out int count))
                continue;
            foreach (HealthManager enemy in enemies.Take(count))
            {
                // Or the game would save whether they're dead.
                foreach (PersistentBoolItem persistent in enemy.GetComponentsInChildren<PersistentBoolItem>(true))
                    Object.DestroyImmediate(persistent);
                SceneDonor.Keep(enemy.gameObject);
                Taken.Add(enemy.gameObject);
            }
        }
    }

    /// <summary>Has to run before the fight has started existing, meaning Unity's Start.</summary>
    internal static void Place(Scene scene)
    {
        BattleScene? battle = Chapel.InScene<BattleScene>(scene).FirstOrDefault(battle => battle.name == BattleName);
        if (!battle)
        {
            ForgemasterCrestPlugin.Log.LogError("Couldn't find the fight.");
            return;
        }

        List<GameObject> unused =
            [.. battle!.waves.SelectMany(wave => wave.transform.Cast<Transform>()).Select(enemy => enemy.gameObject)];
        foreach (GameObject enemy in Taken)
        {
            SceneDonor.Move(enemy, scene);
            unused.Add(enemy);
        }
        Taken.Clear();

        Dictionary<string, GameObject> used = [];
        int count = 0;
        foreach (Wave plan in Waves)
        {
            List<GameObject> enemies = [];
            foreach ((string kind, float x, float y) in plan.Enemies)
            {
                GameObject? enemy = unused.Find(enemy => KindOf(enemy) == kind);
                if (enemy)
                {
                    unused.Remove(enemy!);
                }
                else if (used.TryGetValue(kind, out GameObject original))
                {
                    enemy = Object.Instantiate(original, original.transform.parent);
                    enemy.name = kind;
                }
                else
                {
                    ForgemasterCrestPlugin.Log.LogWarning($"There's no {kind} for the fight.");
                    continue;
                }
                used[kind] = enemy!;
                enemy!.transform.position = new Vector3(x, y, enemy.transform.position.z);
                enemies.Add(enemy);
            }
            if (enemies.Count == 0)
                continue;

            BattleWave wave = battle.waves[count++];
            wave.startDelay = plan.Delay;
            wave.remainingEnemyToEnd = plan.Remaining;
            foreach (GameObject enemy in enemies)
            {
                enemy.transform.SetParent(wave.transform, worldPositionStays: true);
                enemy.SetActive(true);
            }
        }

        foreach (GameObject enemy in unused)
            Object.DestroyImmediate(enemy);
        foreach (BattleWave wave in battle.waves.Skip(count))
            Object.DestroyImmediate(wave.gameObject);
        battle.waves.RemoveRange(count, battle.waves.Count - count);

        // Both have looked for their enemies by now, so make them do it again.
        foreach (BattleWave wave in battle.waves)
        {
            wave.enemies = wave.GetComponentsInChildren<BattleSceneEnemy>();
            wave.childCount = -1;
            wave.Init(battle);
        }
        battle.initialisables = battle.GetComponentsInChildren<IInitialisable>(includeInactive: true);
        foreach (IInitialisable initialisable in battle.initialisables)
            initialisable.OnAwake();
    }

    /// <summary>For when the arena has been unloaded.</summary>
    internal static void Release()
    {
        foreach (GameObject enemy in Taken)
        {
            if (enemy)
                Object.Destroy(enemy);
        }
        Taken.Clear();
        Donor.Release();
    }

    /// <summary>The name without the number that copies have.</summary>
    private static string KindOf(GameObject enemy)
    {
        int number = enemy.name.IndexOf(" (", System.StringComparison.Ordinal);
        return number < 0 ? enemy.name : enemy.name[..number];
    }
}
