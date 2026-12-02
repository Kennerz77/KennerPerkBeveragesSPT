using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Items;
using SPTarkov.Server.Core.Services.Modding.Custom;
using Path = System.IO.Path;

namespace PerkBeveragesServer;

/// <summary>Fixed template ids. They share a prefix so the mod's items are easy to spot in any item list.</summary>
internal static class PerkIds
{
    public const string Prefix = "6a7f9e4b0c0a115000000";

    /// <summary>One perk's bottle (item ...b&lt;nn&gt;), its Therapist offer (...a&lt;nn&gt;) and its texts.</summary>
    public record Perk(string Id, string ItemName, string Name, string ShortName, string Description, MongoId Bottle, MongoId Offer, string Background,
        string InRaid, (string type, double value, bool absolute, string skill)[] Buffs);

    /// <param name="background">The inventory cell colour (EFT's names: red, green, yellow, orange, blue, violet, black...)</param>
    /// <param name="sting">A line of the perk's jingle (user, 2026-12-02: the description opens with it, the user's picks)</param>
    /// <param name="colour">The perk drink's own colour: the benefit line is drawn in it (user, 2026-12-02)</param>
    /// <param name="inRaid">What it does in a normal raid, in capitals: "PERK DRINK: {inRaid}, LASTS FOR ONE RAID"</param>
    /// <param name="buffs">The game's own buffs it gives for the raid (shown in the item's effect boxes)</param>
    private static Perk Make(string nn, string id, string name, string shortName, string background, string sting, string colour, string inRaid,
        params (string type, double value, bool absolute, string skill)[] buffs) =>
        new(id, "item_drink_perk_" + id, name, shortName,
            $"\"{sting}\"\n\n<color={colour}><b>PERK DRINK: {inRaid}, LASTS FOR ONE RAID</b></color>\n\nBOTTLE OF {name.ToUpperInvariant()} FROM DR K'S PERK BEVERAGES, ONLY DRINKABLE IN RAID.",
            new MongoId(Prefix + "b" + nn), new MongoId(Prefix + "a" + nn), background, inRaid, buffs);

    /// <summary>Every perk, in the order they were added. Ids are fixed forever (saved profiles hold them).</summary>
    public static readonly Perk[] Perks =
    [
        // Effects in normal raids (user, 2026-11-26; the five below Speed/Stamin/Revive/Mule picked 2026-12-02). The game's own
        // buffs where it has one (they show in the item's effect boxes and work by themselves): Jugg DamageModifier -0.2 (EFT takes
        // damage x (1 + value); enemy headshots aren't reduced), Widow Antidote (user, 2026-12-02: poison immunity, not bleeds:
        // EFT's Perfotoran buff, it clears poisoning and blocks new poisoning and lethal toxins while it lasts). PHD's no fall
        // damage is the client mod's (PerkRaidPhd: EFT has no fall buff). Jingle lines: the user's (2026-12-02), the rest short
        // lines from UnityAssets\Perks\Audio\*_sting.wav (faster-whisper medium.en + large-v3)
        Make("01", "jugg", "Jugger-Nog", "Jugg", "red", "Reach for Jugger-Nog!",
            "#ff5a4a", "EVERY LIMB TAKES 20% LESS DAMAGE", ("DamageModifier", -0.2, false, "")),
        Make("02", "speed", "Speed Cola", "Speed", "green", "Speed Cola speeds up your life!",
            "#5aff6a", "MAG DRILLS +20: FASTER MAG LOADING AND UNLOADING", ("SkillRate", 20, true, "MagDrills")),
        Make("03", "dtap", "Double Tap Root Beer", "2Tap", "yellow", "Reach for the root beer shelf!",
            "#ffb43c", "EVERY WEAPON SKILL +20",
            ("SkillRate", 20, true, "Pistol"), ("SkillRate", 20, true, "Revolver"), ("SkillRate", 20, true, "SMG"), ("SkillRate", 20, true, "Assault"),
            ("SkillRate", 20, true, "Shotgun"), ("SkillRate", 20, true, "Sniper"), ("SkillRate", 20, true, "DMR"), ("SkillRate", 20, true, "LMG"),
            ("SkillRate", 20, true, "HMG")),
        Make("04", "deadshot", "Deadshot Daiquiri", "Deadshot", "black", "Deadshot Daiquiri!",
            "#dfe5df", "RECOIL CONTROL AND AIM DRILLS +20", ("SkillRate", 20, true, "RecoilControl"), ("SkillRate", 20, true, "AimMaster")),
        Make("05", "stamin", "Stamin-Up", "Stamin", "orange", "Sounds like it's Stamin-Up time!",
            "#ffc83c", "MORE STAMINA, AND IT COMES BACK FASTER", ("MaxStamina", 50, true, ""), ("StaminaRate", 1.5, true, "")),
        Make("06", "revive", "Quick Revive", "Revive", "blue", "You need a little Revive?",
            "#5ac8ff", "YOUR HEALTH SLOWLY COMES BACK", ("HealthRate", 0.5, true, "")),
        Make("07", "mule", "Mule Kick", "Mule", "green", "He was el burro!",
            "#7ddc5a", "CARRY 25% MORE WEIGHT BEFORE IT SLOWS YOU DOWN", ("WeightLimit", 0.25, false, "")),
        Make("08", "widow", "Widow's Wine", "Widow", "violet", "With Widow's Wine, you're mine!",
            "#ff4d78", "POISON CAN'T TOUCH YOU", ("Antidote", 0, true, "")),
        Make("09", "phd", "PHD Flopper", "PHD", "violet", "When you dive to prone, it's gonna shake you to the bone!",
            "#b48cff", "NO FALL DAMAGE"),
    ];

    public static IEnumerable<MongoId> AllBottles => Perks.Select(p => p.Bottle);

    /// <summary>A perk bottle's template (...b&lt;nn&gt;; the ...a&lt;nn&gt; offers are never items): kept out of saved profiles (PerkProfileStore).</summary>
    public static bool IsOurs(string? templateId) => templateId != null && templateId.StartsWith(Prefix + "b");

    // Vanilla: the Pevko beer bottle (a glass bottle the bottles are cloned from, model too until ours exists)
    public static readonly MongoId Beer = new("62a09f32621468534a797acb");
    public static readonly MongoId Roubles = new("5449016a4bdc2d6f028b456f");
    public static readonly MongoId Therapist = new("54cb57776803fa99248b456e");

    public const string DrinkParent = "5448e8d64bdc2dce718b4568";

    // Bundle keys: paths under the mod's bundles folder (bundles.json), built by build_bundle.ps1
    public const string BundleFolder = "PerkBeverages";
    public static string LootBundle(string perk) => $"item_perk_bottle_{perk}_loot.bundle";
    public static string HandsBundle(string perk) => $"item_perk_bottle_{perk}_container.bundle";
    public const string HandbookDrinks = "5b47574386f77428ca22b335";
}

/// <summary>
/// Adds the perk bottles. Their only source is the zombies mode's perk machines: they're kept out of random loot, bot gear, quest and daily
/// rewards and the flea market, as the Pack-a-Punch rocks are. Items must exist before profiles load, hence Preload.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.Preload + 1)]
public class PerkItemLoader(
    ISptLogger<PerkItemLoader> logger,
    CustomItemService customItemService,
    TemplateTable templateTable,
    ItemConfig itemConfig,
    RagfairConfig ragfairConfig,
    ItemFilterService itemFilterService,
    GlobalTable globalTable,
    TradersTable tradersTable) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        PerkConfig config = PerkConfig.Load(m => logger.Error(m));
        var added = new List<string>();
        foreach (PerkIds.Perk perk in PerkIds.Perks)
        {
            // Worth nothing anywhere (user, 2026-12-02: "no traders should ever take them or give them 0 value")
            TemplateItem? item = Clone(perk.Bottle, perk.ItemName, 0, perk.Name, perk.ShortName, perk.Description);
            if (item?.Properties == null)
                continue;
            Bottle(item.Properties, perk.Background, AddBuffs(perk));
            UseOwnModels(item.Properties, perk.Id);
            added.Add(perk.Name);
        }
        KeepOutOfTheWorld(PerkIds.AllBottles);
        logger.Success($"[PerkBeverages] Items added: {string.Join(", ", added)}");
        return Task.CompletedTask;
    }

    // A raid's worth of the game's own buffs: an hour (a raid ends well before; nothing carries out of it)
    private const double RaidSeconds = 3600;

    /// <summary>
    /// The perk's game buffs as its own stimulator entry in globals (Buffs_PerkBeverages_&lt;id&gt;), for the item's effect
    /// boxes and their effect in a raid. The client mod blanks them in zombies matches (the zombies perk is the effect
    /// there). Null when the perk has none.
    /// </summary>
    private string? AddBuffs(PerkIds.Perk perk)
    {
        if (perk.Buffs.Length == 0)
            return null;
        Dictionary<string, IEnumerable<Buff>>? table = globalTable.Configuration?.Health?.Effects?.Stimulator?.Buffs;
        if (table == null)
            return null;
        string name = "Buffs_PerkBeverages_" + perk.Id;
        table[name] = perk.Buffs.Select(b => new Buff
        {
            BuffType = b.type, Chance = 1, Delay = 1, Duration = RaidSeconds, Value = b.value, AbsoluteValue = b.absolute, SkillName = b.skill ?? "",
        }).ToList();
        return name;
    }

    /// <summary>A drink like the beer it's cloned from, minus the alcohol: some water, and its perk's game buffs for the raid.</summary>
    private static void Bottle(TemplateItemProperties props, string background, string? buffs)
    {
        props.EffectsHealth = new Dictionary<HealthFactor, EffectsHealthProperties>
        {
            // Every bottle +20 (user, 2026-12-02)
            [HealthFactor.Hydration] = new() { Value = 20 },
        };
        props.EffectsDamage = new Dictionary<DamageEffectType, EffectsDamageProperties>();
        props.StimulatorBuffs = buffs ?? "";
        props.MaxResource = 1;
        // The drink's own length in seconds (cap off, two swigs, the throw): shown on the item. EFT reads it as whole
        // seconds; the client mod times the drink itself (F12 "Bottle: time at mouth")
        props.FoodUseTime = 3; // the client mod shows its PerkStashUse.ShownUseTime (the measured drink) on the item
        props.BackgroundColor = background;
        props.CanSellOnRagfair = false;
        props.CanRequireOnRagfair = false;
    }

    /// <summary>
    /// The the original bottle: its world model (ground, inventory picture) and the hands model with the original's drink. Without the
    /// bundles the clone keeps the beer's models, so the item still works while they're being built.
    /// </summary>
    private void UseOwnModels(TemplateItemProperties props, string perk)
    {
        string dir = Path.Combine(Path.GetDirectoryName(typeof(PerkItemLoader).Assembly.Location)!, "bundles", PerkIds.BundleFolder);
        if (!File.Exists(Path.Combine(dir, PerkIds.LootBundle(perk))) || !File.Exists(Path.Combine(dir, PerkIds.HandsBundle(perk))))
        {
            logger.Warning($"[PerkBeverages] Bottle bundles missing in {dir}; using the beer's models");
            return;
        }
        props.Prefab = new Prefab { Path = $"{PerkIds.BundleFolder}/{PerkIds.LootBundle(perk)}", Rcid = "" };
        props.UsePrefab = new Prefab { Path = $"{PerkIds.BundleFolder}/{PerkIds.HandsBundle(perk)}", Rcid = "" };
    }

    /// <summary>
    /// Zombies mode only: out of random loot, bot gear, quest and daily rewards, and the flea (no trader sells them).
    /// </summary>
    private void KeepOutOfTheWorld(IEnumerable<MongoId> ids)
    {
        List<MongoId> all = ids.ToList();
        foreach (MongoId id in all)
        {
            itemConfig.Blacklist.Add(id);
            itemConfig.LootableItemBlacklist.Add(id);
            itemConfig.RewardItemBlacklist.Add(id);
            ragfairConfig.Dynamic.Blacklist.Custom.Add(id);
        }
        itemFilterService.AddItemToBlacklistCache(all);
        itemFilterService.AddItemToLootableBlacklistCache(all);
        // No trader (Fence included, and any mod trader already loaded) buys them: every trader's "won't buy" list
        int traders = 0;
        foreach (Trader? trader in tradersTable.Values)
        {
            TraderBase? b = trader?.Base;
            if (b == null)
                continue;
            b.ItemsBuyProhibited ??= new ItemBuyData { Category = new HashSet<MongoId>(), IdList = new HashSet<MongoId>() };
            b.ItemsBuyProhibited.IdList ??= new HashSet<MongoId>();
            foreach (MongoId id in all)
                b.ItemsBuyProhibited.IdList.Add(id);
            traders++;
        }
        logger.Info($"[PerkBeverages] Perk bottles: no trader buys them ({traders} traders), worth nothing, never on the flea");
    }

    private TemplateItem? Clone(MongoId id, string name, int price, string locName, string shortName, string description)
    {
        CreateItemResult result = customItemService.CreateItemFromClone(new NewItemFromCloneDetails
        {
            ItemTplToClone = PerkIds.Beer,
            ParentId = PerkIds.DrinkParent,
            NewId = id,
            NewItemName = name,
            AddToHandbook = true,
            HandbookParentId = PerkIds.HandbookDrinks,
            HandbookPriceRoubles = price,
            AddToFleaPriceDb = false, // never on the flea
            AddToWeaponShelf = false,
            Locales = new Dictionary<string, LocaleDetails>
            {
                ["en"] = new() { Name = locName, ShortName = shortName, Description = description },
            },
        });
        if (result.Success != true || !templateTable.Items.TryGetValue(id, out TemplateItem? item))
        {
            logger.Error($"[PerkBeverages] Could not add {name}: {string.Join("; ", result.Errors ?? [])}");
            return null;
        }
        return item;
    }
}

/// <summary>
/// The bottles belong to the Kennerz Zombies mode only (its perk machines): nobody sells them (no trader, no flea) and
/// none may stay in a normal profile. Every server start takes any bottle out of every profile (stash, mail, insurance
/// returns), with anything inside it, so a profile never holds one at rest and removing the mod can't break it.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.SaveCallbacks + 1)]
public class PerkBottleSweep(ISptLogger<PerkBottleSweep> logger, SaveServer saveServer) : IOnLoad
{
    // Off since 2026-11-26: the bottles are Dr. K's Lab rewards for normal raids now (bought, mailed, carried in), so a
    // profile may keep them; the sweep took a bought bottle away on the next server start
    private const bool SweepOn = false;

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        if (!SweepOn)
            return Task.CompletedTask;
        var bottles = new HashSet<MongoId>(PerkIds.AllBottles);
        foreach (var (id, profile) in saveServer.GetProfiles())
        {
            try
            {
                int removed = Sweep(profile.CharacterData?.PmcData?.Inventory?.Items, bottles);
                foreach (var dialogue in profile.DialogueRecords?.Values ?? Enumerable.Empty<Dialogue>())
                    foreach (var message in dialogue?.Messages ?? [])
                        removed += Sweep(message?.Items?.Data, bottles);
                foreach (var package in profile.InsuranceList ?? [])
                    removed += Sweep(package?.Items, bottles);
                if (removed > 0)
                    logger.Info($"[PerkBeverages] Profile {id}: {removed} perk bottle item(s) removed (zombies mode only)");
            }
            catch (Exception e)
            {
                logger.Error($"[PerkBeverages] Removing perk bottles from profile {id} failed: {e.Message}");
            }
        }
        return Task.CompletedTask;
    }

    /// <summary>Takes the bottles (and anything parented to them) out of an item list; returns how many items went.</summary>
    private static int Sweep(List<Item>? items, HashSet<MongoId> bottles)
    {
        if (items == null || items.Count == 0)
            return 0;
        var gone = new HashSet<string>(items.Where(i => bottles.Contains(i.Template)).Select(i => i.Id.ToString()));
        if (gone.Count == 0)
            return 0;
        for (bool grew = true; grew;)
        {
            grew = false;
            foreach (Item item in items)
                if (item.ParentId != null && gone.Contains(item.ParentId) && gone.Add(item.Id.ToString()))
                    grew = true;
        }
        return items.RemoveAll(i => gone.Contains(i.Id.ToString()));
    }
}
