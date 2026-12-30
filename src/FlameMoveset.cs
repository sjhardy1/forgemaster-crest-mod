using System;
using HutongGames.PlayMaker;
using Needleforge.Attacks;
using Needleforge.Data;
using Silksong.FsmUtil;
using UnityEngine;
using Camera = GlobalSettings.Camera;
using DownSlashTypes = HeroControllerConfig.DownSlashTypes;

namespace ForgemasterCrest;

/// <summary>
/// Defines the crest's attacks. In hitboxes, negative X is in front of Hornet; rotation and
/// scale are applied to the hitbox as well as the sprite.
/// </summary>
internal static class FlameMoveset
{
    /// <summary>Outline of the Shaman crescent sprite that the flame waves are made from.</summary>
    private static readonly Vector2[] WaveHitbox =
    [
        new(-0.13f, 1.40f), new(-1.62f, 0.56f), new(-1.88f, -0.50f), new(-1.46f, -1.26f),
        new(-0.43f, -1.50f), new(1.00f, -0.32f), new(0.70f, 1.37f),
    ];

    /// <summary>Keeps the wave from catching on the floor it's travelling over.</summary>
    private static readonly Vector2[] WaveTinkerHitbox =
        [new(-1.5f, 0.5f), new(-1.7f, 0f), new(-1.5f, -0.5f), new(0f, -0.5f), new(0f, 0.5f)];

    /// <summary>Outline of the Hunter dash stab sprite that the lance is made from.</summary>
    private static readonly Vector2[] LanceHitbox =
    [
        new(-3.95f, 0f), new(-3.0f, 0.28f), new(0f, 0.42f), new(0.4f, 0f),
        new(0f, -0.42f), new(-3.0f, -0.28f),
    ];

    /// <summary>Only a placeholder: FlameJet changes it as the jet gets longer.</summary>
    private static readonly Vector2[] JetHitbox = [new(0.2f, 0.5f), new(-1f, 0.5f), new(-1f, -0.5f), new(0.2f, -0.5f)];

    private static readonly Vector2 SideScale = new(1f, 1f);

    /// <summary>Rotated, so X is how tall the wave is and Y is how wide.</summary>
    private static readonly Vector2 UpScale = new(0.9f, 1.75f);

    private static readonly Vector2 DashScale = new(1.5f, 1.2f);

    private static readonly Vector2 EruptionScale = new(2.4f, 1.8f);

    private static readonly Vector2[] PlungeHitbox =
        [new(-2.6f, 0f), new(-1.6f, 0.65f), new(1f, 0.65f), new(1f, -0.65f), new(-1.6f, -0.65f)];

    private static readonly Vector2[] EruptionHitbox =
    [
        new(-2.2f, -0.4f), new(-2.0f, 0.9f), new(-1.1f, 1.8f), new(0f, 2.1f),
        new(1.1f, 1.8f), new(2.0f, 0.9f), new(2.2f, -0.4f),
    ];

    /// <summary>The slam shouldn't clink against terrain, so this is just a speck inside Hornet.</summary>
    private static readonly Vector2[] NoTinkerHitbox = [new(0f, 0.02f), new(0.02f, 0f), new(-0.02f, 0f)];

    private static readonly AnimationCurve WaveCurve =
        new(new Keyframe(0f, 0f, 1.8f, 1.8f), new Keyframe(1f, 1f, 0.46f, 0.46f));

    internal static ChargedAttack.Step Plunge { get; private set; } = null!;

    internal static ChargedAttack.Step Eruption { get; private set; } = null!;

    /// <summary>Not part of the crest's regular moveset: PillarBackflip starts it.</summary>
    internal static Attack Pillar { get; } = new()
    {
        Name = "Forge Pillar",
        AnimLibrary = ForgeAnimations.Effects,
        AnimName = ForgeAnimations.Pillar,
        UseVanillaSound = VanillaCrest.WANDERER,
        Hitbox = JetHitbox,
        TinkerHitbox = NoTinkerHitbox,
        KnockbackMult = 0.5f,
    };

    internal static void Setup(CrestData crest)
    {
        MovesetData moveset = crest.Moveset;

        // The down attack reads its type from the config, so this has to come first.
        moveset.HeroConfig = CreateHeroConfig();

        moveset.Slash = CreateWave("Forge Slash");
        moveset.AltSlash = CreateWave("Forge Slash Alt");
        moveset.WallSlash = CreateWave("Forge Wall Slash", new Vector2(0.6f, 0f));

        moveset.UpSlash = new Attack
        {
            Name = "Forge Up Slash",
            AnimLibrary = ForgeAnimations.Effects,
            AnimName = ForgeAnimations.Wave,
            UseVanillaSound = VanillaCrest.SHAMAN,
            Hitbox = WaveHitbox,
            Position = new Vector2(0f, 0.6f),
            Rotation = Quaternion.Euler(0f, 0f, -90f),
            TravelDistance = new Vector2(0f, 0.5f),
            TravelDuration = 0.16f,
            KnockbackMult = 0.5f,
        };

        moveset.DownSlash = new DownAttack
        {
            Name = "Forge Down Slash",
            AnimLibrary = ForgeAnimations.Effects,
            AnimName = ForgeAnimations.Jet,
            UseVanillaSound = VanillaCrest.WANDERER,
            Hitbox = JetHitbox,
            Position = new Vector2(0f, -0.3f),
            Rotation = Quaternion.Euler(0f, 0f, 90f),
            KnockbackMult = 0.5f,
        };

        moveset.DashSlash = new DashAttack
        {
            Name = "Forge Dash Slash",
            Steps =
            [
                // This kind of step makes Hornet bounce when it hits, like Hunter.
                new DashAttack.Step
                {
                    Name = "Forge Dash Lance",
                    AnimLibrary = ForgeAnimations.Effects,
                    AnimName = ForgeAnimations.DashLance,
                    UseVanillaSound = VanillaCrest.HUNTER,
                    Hitbox = LanceHitbox,
                    Position = new Vector2(0.3f, -0.27f),
                    KnockbackMult = 0.67f,
                },
            ],
        };

        Plunge = new ChargedAttack.Step
        {
            Name = "Forge Plunge",
            AnimLibrary = ForgeAnimations.Effects,
            AnimName = ForgeAnimations.Plunge,
            UseVanillaSound = VanillaCrest.HUNTER,
            Hitbox = PlungeHitbox,
            TinkerHitbox = NoTinkerHitbox,
            Rotation = Quaternion.Euler(0f, 0f, 90f),
            Scale = new Vector2(0.9f, 1.4f),
            StunDamage = 0.5f,
            KnockbackMult = 0.5f,
            SpecialDamageTypes = HeavyStrike.SpecialTypes,
        };
        Eruption = new ChargedAttack.Step
        {
            Name = "Forge Eruption",
            AnimLibrary = ForgeAnimations.Effects,
            AnimName = ForgeAnimations.Shockwave,
            UseVanillaSound = VanillaCrest.BEAST,
            Hitbox = EruptionHitbox,
            TinkerHitbox = NoTinkerHitbox,
            Position = new Vector2(0f, -1.2f),
            KeepWorldPosition = true,
            StunDamage = 1.5f,
            KnockbackMult = 1f,
            CameraShakeIndex = 0,
            ScreenFlashIndex = 0,
            SpecialDamageTypes = HeavyStrike.SpecialTypes,
        };
        moveset.ChargedSlash = new ChargedAttack
        {
            Name = "Forge Slam",
            // ForgeSlam starts the steps itself.
            PlayOnActivation = false,
            PlayStepsInSequence = false,
            ScreenFlashColors = [new Color(1f, 0.55f, 0.2f, 0.35f)],
            Steps = [Plunge, Eruption],
        };

        ApplySettings(moveset);
        moveset.OnInitialized += () => OnInitialized(moveset);
    }

    /// <summary>Also changes attacks that have already been created.</summary>
    private static void ApplySettings(MovesetData moveset)
    {
        // For comparison, Shaman is 0.35 / 0.1 / 0.5 / 0.25 and Hunter 0.35 / 0.15 / 0.41 / 0.205.
        ((HeroConfigNeedleforge)moveset.HeroConfig!).SetAttackFields(
            time: 0.28f, recovery: 0.1f, cooldown: Settings.AttackCooldown.Value,
            quickSpeedMult: 1.5f, quickCooldown: Settings.QuickAttackCooldown.Value);

        foreach (Attack side in new[] { moveset.Slash!, moveset.AltSlash!, moveset.WallSlash! })
        {
            side.DamageMult = Settings.SideDamage.Value;
            side.Scale = SideScale * Settings.SideSize.Value;
            side.TravelDistance = new Vector2(-Settings.SideTravelDistance.Value, 0f);
        }
        // Mirrored, so that it alternates.
        moveset.Slash!.Scale *= new Vector2(1f, -1f);

        moveset.UpSlash!.DamageMult = Settings.UpDamage.Value;
        moveset.UpSlash.Scale = UpScale * Settings.UpSize.Value;

        moveset.DownSlash!.DamageMult = Settings.JetDamage.Value;

        DashAttack.Step lance = moveset.DashSlash!.Steps[0];
        lance.DamageMult = Settings.DashDamage.Value;
        lance.Scale = DashScale * Settings.DashSize.Value;

        Pillar.DamageMult = Settings.PillarDamage.Value;

        Plunge.DamageMult = Settings.SlamDiveDamage.Value;
        Eruption.DamageMult = Settings.SlamEruptionDamage.Value;
        Eruption.Scale = EruptionScale * Settings.SlamEruptionSize.Value;
    }

    private static HeroConfigNeedleforge CreateHeroConfig()
    {
        HeroConfigNeedleforge config = ScriptableObject.CreateInstance<HeroConfigNeedleforge>();
        config.name = ForgemasterCrestPlugin.CrestName;
        config.heroAnimOverrideLib = ForgeAnimations.Hornet;
        config.canBind = true;
        config.SetCanUseAbilities(true);

        config.wallSlashSlowdown = true;

        config.downSlashType = DownSlashTypes.Slash;

        // Hunter's values, but dashing slightly further.
        config.SetDashStabFields(time: 0.14f, speed: -50f, bounceJumpSpeed: 18.6f);

        config.ChargedSlashFsmEdit = AddSlam;
        return config;

        static void AddSlam(PlayMakerFSM fsm, FsmState startState, out FsmState[] endStates)
        {
            startState.AddAction(new ForgeSlam());
            endStates = [startState];
        }
    }

    private static Attack CreateWave(string name, Vector2 position = default) => new()
    {
        Name = name,
        AnimLibrary = ForgeAnimations.Effects,
        AnimName = ForgeAnimations.Wave,
        UseVanillaSound = VanillaCrest.SHAMAN,
        Hitbox = WaveHitbox,
        TinkerHitbox = WaveTinkerHitbox,
        Position = position,
        TravelDuration = 0.17f,
        TravelCurve = WaveCurve,
        TravelRecoilTime = 0.25f,
        KnockbackMult = 0.5f,
    };

    /// <summary>Runs every time a save is loaded, once Hornet and the attack objects exist.</summary>
    private static void OnInitialized(MovesetData moveset)
    {
        try
        {
            Settings.Reload();
            ApplySettings(moveset);

            HeroController hc = HeroController.instance;
            ForgeAnimations.Fill(
                hunter: VanillaReferences.GetLibraryForCrestType(VanillaCrest.HUNTER)!,
                shaman: VanillaReferences.GetLibraryForCrestType(VanillaCrest.SHAMAN)!,
                wanderer: VanillaReferences.GetLibraryForCrestType(VanillaCrest.WANDERER)!);

            hc.gameObject.AddComponent<ForgeShield>();
            hc.gameObject.AddComponent<LavaSwim>();
            DownBlastLift lift = hc.gameObject.AddComponent<DownBlastLift>();

            Enflame(moveset.Slash!, drift: new(5f, 1.5f), perSecond: 170f, size: 0.7f, duration: 0.18f);
            Enflame(moveset.AltSlash!, drift: new(5f, 1.5f), perSecond: 170f, size: 0.7f, duration: 0.18f);
            Enflame(moveset.WallSlash!, drift: new(-5f, 1.5f), perSecond: 170f, size: 0.7f, duration: 0.18f);
            Enflame(moveset.UpSlash!, drift: new(0f, 5f), perSecond: 200f, size: 0.75f, duration: 0.16f);
            AddJet(moveset.DownSlash!, lift);
            Enflame(moveset.DashSlash!.Steps[0], drift: new(6f, 1f), perSecond: 200f, size: 0.65f, duration: 0.25f);
            AddPillar(hc, moveset.DownSlash!.GameObject!.transform.parent);
            Enflame(Plunge, drift: new(0f, 6f), perSecond: 160f, size: 0.9f, duration: 5f);
            Enflame(Eruption, drift: new(0f, 6f), perSecond: 260f, size: 1.2f, duration: 0.28f);

            PrepareSlamStep(Plunge, direction: 270f);
            PrepareSlamStep(Eruption, direction: 90f);
            moveset.ChargedSlash!.CameraShakeProfiles = [Camera.BigShakeQuick];

            SlamSound.Find();
            TorchFilament.Setup(hc);
        }
        catch (Exception e)
        {
            // An exception here would stop every other modded crest from initializing too.
            ForgemasterCrestPlugin.Log.LogError($"Couldn't set up the Forgemaster moveset: {e}");
        }
    }

    /// <param name="growsWithLongNeedle">
    /// False for attacks that make themselves bigger for Long Needle, so they don't grow twice.
    /// </param>
    private static NailAttackBase Enflame(
        AttackBase attack, Vector2 drift, float perSecond, float size, float duration, bool growsWithLongNeedle = true)
    {
        NailAttackBase nailAttack = attack.GameObject!.GetComponent<NailAttackBase>();
        FlameTrail trail = attack.GameObject!.AddComponent<FlameTrail>();
        trail.Configure(attack.Hitbox, drift, perSecond, size, duration);

        // Needleforge turns off the game's own Long Needle scaling, so it's done here instead,
        // the same way the game does it.
        nailAttack.SetLongNeedleHandled();
        Vector3 scale = nailAttack.scale;
        nailAttack.AttackStarting += () =>
        {
            FlameImbuement.Apply(nailAttack);

            Vector3 longNeedleScale = scale;
            if (growsWithLongNeedle)
            {
                Vector2 grow = GlobalSettings.Gameplay.LongNeedleMultiplier;
                if (HeroController.instance.cState.upAttacking)
                    grow = new Vector2(grow.y, grow.x);
                longNeedleScale = new Vector3(scale.x * grow.x, scale.y * grow.y, scale.z);
            }

            // The game applies these right after this event.
            float size = FlameImbuement.SizeMultiplier;
            Vector3 multiplier = new(size, size, 1f);
            nailAttack.scale = Vector3.Scale(scale, multiplier);
            nailAttack.longNeedleScale = Vector3.Scale(longNeedleScale, multiplier);
            trail.Ignite(size * FlameImbuement.LongNeedleMultiplier);
        };
        nailAttack.EndedDamage += _ => trail.Extinguish();
        FireImpact.AddTo(nailAttack);
        return nailAttack;
    }

    private static void AddJet(AttackBase attack, DownBlastLift lift)
    {
        // The next jet can start before the last one has ended, if it was made to take long.
        NailSlash slash = attack.GameObject!.GetComponent<NailSlash>();
        slash.AttackStarting += slash.EnemyDamager.EndDamage;
        Enflame(
            attack, drift: default, perSecond: 170f, size: 0.6f, duration: Settings.JetTravelTime.Value,
            growsWithLongNeedle: false);
        attack.GameObject!.AddComponent<FlameJet>().Setup(
            HeroController.instance, slash, attack.GameObject!.GetComponent<FlameTrail>(), lift);
    }

    private static void AddPillar(HeroController hc, Transform parent)
    {
        // Everything has to be set up before the attack's components wake up.
        GameObject holder = new("Forge Pillar Holder");
        holder.SetActive(false);
        holder.transform.SetParent(parent, worldPositionStays: false);
        GameObject pillar = Pillar.CreateGameObject(holder, hc);

        NailSlash slash = pillar.GetComponent<NailSlash>();
        // Recoiling off enemies would interrupt the backflip.
        slash.dontAddRecoiler = true;
        slash.EnemyDamager.direction = 90f;
        slash.AttackStarting += slash.EnemyDamager.EndDamage;
        pillar.GetComponent<AudioSource>().pitch = 0.8f;
        Enflame(
            Pillar, drift: default, perSecond: 240f, size: 0.8f, duration: Settings.PillarTravelTime.Value,
            growsWithLongNeedle: false);
        pillar.AddComponent<FlamePillar>().Setup(hc, slash, pillar.GetComponent<FlameTrail>());
        holder.SetActive(true);
    }

    /// <param name="direction">Which way enemies are knocked, in degrees.</param>
    private static void PrepareSlamStep(ChargedAttack.Step step, float direction)
    {
        DamageEnemies damager = step.GameObject!.GetComponent<DamageEnemies>();
        damager.direction = direction;
        HeavyStrike.Apply(damager);
        // Recoiling off enemies would interrupt the slam.
        step.GameObject!.GetComponent<NailSlash>().dontAddRecoiler = true;
    }
}
