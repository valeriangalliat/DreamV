using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using GTA;
using GTA.Math;
using GTA.Native;

public sealed class AmmuNation : Script
{
    // Script references below use the Legacy 1.0.3889.0 decompilation. Function numbers
    // and line numbers refer to gunclub_shop.c unless range_modern.c is named.
    // https://github.com/calamity-inc/GTA-V-Decompiled-Scripts/tree/593b204719dbeb519418390523f1ba8e4942d8d6/decompiled_scripts

    // Crate model, XYZ positions and rounded headings from AddonWeapons2:
    // https://github.com/sruckstar/AddonWeapons2/blob/39da663330c4ae2b338cc22da3ae37458d0bf76d/AddonWeapons2/Weapons/AmmoShopManager.cs#L21-L58
    static readonly float[,] Stores = {
        {19.04f,-1103.96f,29.24f,-19}, {814.0817f,-2159.347f,29.04f,0},
        {1691.051f,3756.589f,34.14f,47}, {253.34f,-45.93f,69.27754f,71},
        {846.4512f,-1033.26f,27.63f,0}, {-333.0135f,6080.67f,30.89f,45},
        {-666.3039f,-935.6205f,21.26f,0}, {-1305.119f,-390.2967f,36.12f,75},
        {-1120.622f,2695.518f,17.99f,41}, {-3173.297f,1083.793f,20.28f,65},
        {2572.105f,294.635f,108.17f,0}
    };
    // Store texture dictionary and sprite (gunclub_shop.c L52967).
    const string Banner = "shopui_title_gunclub";
    const int Rows = 9;
    // GET_WEAPON_HUD_STATS field order, see ReadStats.
    static readonly string[] StatNames = { "Damage", "Fire rate", "Capacity", "Accuracy", "Range" };

    sealed class Item
    {
        public WeaponHash Hash;
        public string Name, DescriptionLabel;
        public int Price = -1, Pack, AmmoPrice, StartingAmmo;
        public Dictionary<uint, int> SpecialPacks;
        public bool Dlc;
        public bool IsMk2 { get { return SpecialPacks != null; } }
        public string[] Tints;
        public int[] TintBits;
        // Prices, ownership bits and default replacements. GTA determines compatibility.
        public readonly Dictionary<uint, Accessory> Parts = new Dictionary<uint, Accessory>();
    }

    sealed class Category
    {
        public string Name;
        public WeaponGroup Group;
        public List<Item> Items = new List<Item>();
        public Category(WeaponGroup group, string name)
        {
            Group = group;
            Name = name;
        }
    }

    readonly List<Category> categories = new List<Category> {
        new Category(WeaponGroup.Melee, "Melee"),
        new Category(WeaponGroup.Pistol, "Pistols"),
        new Category(WeaponGroup.SMG, "Submachine guns"),
        new Category(WeaponGroup.Shotgun, "Shotguns"),
        new Category(WeaponGroup.AssaultRifle, "Assault rifles"),
        new Category(WeaponGroup.MG, "Machine guns"),
        new Category(WeaponGroup.Sniper, "Sniper rifles"),
        new Category(WeaponGroup.Heavy, "Heavy weapons"),
        new Category(WeaponGroup.Thrown, "Throwables"),
        new Category(WeaponGroup.PetrolCan, "Equipment")
    };

    enum Page { Closed, Groups, Weapons, Options, Tints, CamoColours }
    Page page;
    readonly int[] selection = new int[6];
    int Index { get { return selection[(int)page]; } set { selection[(int)page] = value; } }
    Category Group { get { return categories[selection[(int)Page.Groups]]; } }
    Item Selected { get { return Group.Items[selection[(int)Page.Weapons]]; } }
    Ped customer;
    Prop crate, displayRifle, preview;
    Model displayModel;
    bool requestingRifle;
    Camera camera;
    WeaponAsset? previewAsset;
    Model? crateModel, packModel;
    readonly List<WeaponComponentHash> previewParts = new List<WeaponComponentHash>();
    readonly List<WeaponComponentHash> fittedParts = new List<WeaponComponentHash>();
    readonly HashSet<WeaponComponentHash> rootParts = new HashSet<WeaponComponentHash>();
    readonly Dictionary<WeaponComponentHash, Model> componentModels = new Dictionary<WeaponComponentHash, Model>();
    int previewTint, previewColour;
    uint previewCamo, previewSlide;
    bool restoreCustomer, catalogReady;
    int previewDeadline, until;
    string message;
    int[] stats;
    readonly List<Offer> offers = new List<Offer>();
    sealed class Offer
    {
        public string Name, Status;
        public int Cost;
        public Func<bool> Apply;
        public WeaponComponent TrialPart;
        public Offer(string name, string status, int cost, Func<bool> apply)
        {
            Name = name;
            Status = status;
            Cost = cost;
            Apply = apply;
        }
    }

    public AmmuNation()
    {
        receiptPath = Path.Combine(Path.GetDirectoryName(Filename), "AmmuNation.owned");
        Tick += OnTick;
        Aborted += delegate { Cleanup(); };
    }

    sealed class Accessory
    {
        public int Price = -1, Bit = -1;
        public bool Standard, Camo;
        public uint Slide;
        public string Name;
    }

    readonly Dictionary<WeaponHash, Item> products = new Dictionary<WeaponHash, Item>();

    Item Product(WeaponHash hash)
    {
        Item item;
        if (!products.TryGetValue(hash, out item))
            products.Add(hash, item = new Item { Hash = hash });
        return item;
    }

    void Stock(WeaponHash hash, int price, int ammo, int pack)
    {
        Item item = Product(hash);
        item.Price = price;
        item.AmmoPrice = ammo;
        item.Pack = pack;
    }

    void Part(WeaponHash hash, uint component, int bit, int price)
    {
        var parts = Product(hash).Parts;
        Accessory part;
        if (!parts.TryGetValue(component, out part)) parts.Add(component, part = new Accessory());
        part.Bit = bit;
        // func_166 and func_167 multiply Story base prices by 2.5 and round before discounts.
        if (price >= 0) part.Price = (price * 5 + 1) / 2;
        if (price == 0) part.Standard = true;
    }

    // Extras use final shelf prices, without the Story Mode base price multiplier.
    void Extra(WeaponHash weapon, uint hash, string name, int price)
    {
        var parts = Product(weapon).Parts;
        Accessory part;
        if (!parts.TryGetValue(hash, out part)) parts.Add(hash, part = new Accessory());
        part.Name = name;
        if (part.Price <= 0) part.Price = price;
    }

    // func_240 supplies Mk II units. At L88387, func_805 exempts specialty clips from doubling.
    void Mk2(WeaponHash hash, string model, int unit, int special, int tracer)
    {
        Item item;
        if (!products.TryGetValue(hash, out item)) return;
        item.Pack = 2 * unit;
        item.SpecialPacks = new Dictionary<uint, int>();
        // The DLC shop only lists the frame. The two pistols have matching slide components.
        string prefix = "COMPONENT_" + model + "_MK2_";
        for (int i = 1; i <= 12; i++)
        {
            string suffix = i == 12 ? "VARMOD_XM3" : i == 11 ? "CAMO_IND_01" :
                i == 1 ? "CAMO" : "CAMO_" + i.ToString("00", CultureInfo.InvariantCulture);
            Accessory part;
            if (!item.Parts.TryGetValue(Function.Call<uint>(Hash.GET_HASH_KEY, prefix + suffix), out part)) continue;
            part.Camo = i != 12;
            uint slide = Function.Call<uint>(Hash.GET_HASH_KEY, prefix + suffix + "_SLIDE");
            if (TakesComponent(hash, slide)) part.Slide = slide;
        }
        foreach (string kind in new[] { "FMJ", "HOLLOWPOINT", "ARMORPIERCING", "EXPLOSIVE", "INCENDIARY", "TRACER" })
        {
            uint clip = Function.Call<uint>(Hash.GET_HASH_KEY, "COMPONENT_" + model + "_MK2_CLIP_" + kind);
            if (TakesComponent(hash, clip))
                item.SpecialPacks.Add(clip, kind == "TRACER" ? tracer : special);
        }
    }

    static int StartingAmmo(WeaponHash hash, int pack, WeaponGroup group)
    {
        if (group == WeaponGroup.Thrown || pack == 0) return 1;
        if (group == WeaponGroup.PetrolCan || group == WeaponGroup.FireExtinguisher) return pack;

        // L86772 grants four shop units. L88386-L88395 and func_804 define the refill
        // multipliers, including the Machine Pistol's 24-round unit (L30928).
        switch (hash)
        {
            case WeaponHash.Pistol50:
            case WeaponHash.SNSPistol:
            case WeaponHash.HeavyPistol:
            case WeaponHash.VintagePistol:
            case WeaponHash.FlareGun:
            case WeaponHash.Revolver:
            case WeaponHash.CeramicPistol:
            case WeaponHash.Railgun:
                return pack * 4;
            case WeaponHash.MachinePistol:
                return 24 * 4; // The 36-round refill is one and a half units.
            default:
                return pack * 2;
        }
    }

    void ApplyStockData()
    {
        // Weapon and ammo prices from the single-player branch of func_219 (L35247-L35536).
        // Refill counts use the units passed to func_245 and the rules at L88386-L88395.
        Stock(WeaponHash.MicroSMG, 850, 20, 32);
        Stock(WeaponHash.SMG, 1300, 38, 60);
        Stock(WeaponHash.SawnOffShotgun, 300, 8, 16);
        Stock(WeaponHash.PumpShotgun, 550, 8, 16);
        Stock(WeaponHash.AssaultShotgun, 1500, 8, 16);
        Stock(WeaponHash.AssaultRifle, 1400, 36, 60);
        Stock(WeaponHash.CarbineRifle, 2100, 36, 60);
        Stock(WeaponHash.AdvancedRifle, 3500, 36, 60);
        Stock(WeaponHash.SniperRifle, 5000, 48, 20);
        Stock(WeaponHash.HeavySniper, 9500, 29, 12);
        Stock(WeaponHash.MG, 3000, 50, 108);
        Stock(WeaponHash.CombatMG, 3700, 92, 200);
        Stock(WeaponHash.RPG, 6500, 100, 2);
        Stock(WeaponHash.GrenadeLauncher, 8100, 50, 20);
        Stock(WeaponHash.Minigun, 15000, 50, 100);
        Stock(WeaponHash.Knife, 100, 100, 0);
        Stock(WeaponHash.Nightstick, 100, 100, 0);
        Stock(WeaponHash.StunGun, 100, 50, 0);
        Stock(WeaponHash.APPistol, 1000, 25, 36);
        Stock(WeaponHash.CombatPistol, 600, 19, 24);
        Stock(WeaponHash.Pistol, 350, 19, 24);
        Stock(WeaponHash.SmokeGrenade, 150, 150, 1);
        Stock(WeaponHash.Grenade, 150, 150, 1);
        Stock(WeaponHash.StickyBomb, 400, 400, 1);
        Stock(WeaponHash.PetrolCan, 25, 25, 5000);
        Stock(WeaponHash.AssaultSMG, 0, 38, 60);
        Stock(WeaponHash.BullpupShotgun, 1250, 8, 16);
        Stock(WeaponHash.Pistol50, 4000, 19, 24);
        Stock(WeaponHash.Hammer, 500, 0, 0);
        Stock(WeaponHash.SpecialCarbine, 14750, 108, 60);
        Stock(WeaponHash.BullpupRifle, 14500, 108, 60);
        Stock(WeaponHash.Railgun, 250000, 100, 1);
        Stock(WeaponHash.Hatchet, 750, 0, 0);
        Stock(WeaponHash.HomingLauncher, 15500, 400, 2);
        Stock(WeaponHash.ProximityMine, 750, 750, 1);
        Stock(WeaponHash.KnuckleDuster, 7500, 0, 0);
        Stock(WeaponHash.MarksmanPistol, 4350, 5, 2);
        Stock(WeaponHash.CombatPDW, 11750, 113, 60);
        Stock(WeaponHash.Machete, 8900, 0, 0);
        Stock(WeaponHash.MachinePistol, 6250, 85, 36);

        // Custom prices. The extinguisher refill uses WEAPON_FIREEXTINGUISHER.DefaultMaxAmmoSp:
        // https://github.com/DurtyFree/gta-v-data-dumps/blob/master/weapons.json
        Stock(WeaponHash.FireExtinguisher, 50, 25, 2000);
        Stock(WeaponHash.GolfClub, 100, 0, 0);
        Stock(WeaponHash.Crowbar, 100, 0, 0);
        Stock(WeaponHash.Bat, 100, 0, 0);
        Stock(WeaponHash.Snowball, 1, 1, 1);
        Stock(WeaponHash.Ball, 5, 5, 1);
        Stock(WeaponHash.Molotov, 100, 100, 1);
        Stock(WeaponHash.Flare, 25, 25, 1);
        Stock(WeaponHash.BZGas, 150, 150, 1);

        // Double-Action and Snowball Launcher use twice the units at L30657 and L34880.
        // The two ray guns use Online tunables (L34716, L34856). We match Combat MG
        // and Minigun pack sizes respectively. Rechargeable weapons get no refills.
        Product(WeaponHash.DoubleActionRevolver).Pack = 6;
        Product(WeaponHash.UnholyHellbringer).Pack = 200;
        Product(WeaponHash.Widowmaker).Pack = 100;
        Product(WeaponHash.UpNAtomizer).Pack = 0;
        Product(WeaponHash.SnowballLauncher).Pack = 20;
        Product(WeaponHash.StunGunMultiplayer).Pack = 0;

        Mk2(WeaponHash.PistolMk2, "PISTOL", 12, 8, 12);
        Mk2(WeaponHash.SNSPistolMk2, "SNSPISTOL", 12, 6, 6);
        Mk2(WeaponHash.RevolverMk2, "REVOLVER", 12, 6, 6);
        Mk2(WeaponHash.SMGMk2, "SMG", 30, 20, 30);
        Mk2(WeaponHash.AssaultrifleMk2, "ASSAULTRIFLE", 30, 20, 30);
        Mk2(WeaponHash.CarbineRifleMk2, "CARBINERIFLE", 30, 20, 30);
        Mk2(WeaponHash.SpecialCarbineMk2, "SPECIALCARBINE", 30, 20, 30);
        Mk2(WeaponHash.BullpupRifleMk2, "BULLPUPRIFLE", 30, 20, 30);
        Mk2(WeaponHash.CombatMGMk2, "COMBATMG", 100, 80, 100);
        Mk2(WeaponHash.HeavySniperMk2, "HEAVYSNIPER", 6, 4, 4);
        Mk2(WeaponHash.MarksmanRifleMk2, "MARKSMANRIFLE", 16, 5, 8);
        Mk2(WeaponHash.PumpShotgunMk2, "PUMPSHOTGUN", 8, 8, 8);

        // For each non-default tint i, TintBits[i - 1] = func_499(func_513(weapon, i, 0)).
        // Example: green Pistol -> purchase ID 76 (L67227) -> bit 67 (L61499).
        // Machine Pistol and Compact Rifle share bit 397 (L62779, L62807).
        // Use receipts for these (-1) and for indices beyond the Story stat banks.
        Product(WeaponHash.Pistol).TintBits = new[] { 67, 7, 127, 47, 107, 87, 27 };
        Product(WeaponHash.CombatPistol).TintBits = new[] { 68, 8, 128, 48, 108, 88, 28 };
        Product(WeaponHash.APPistol).TintBits = new[] { 69, 9, 129, 49, 109, 89, 29 };
        Product(WeaponHash.MicroSMG).TintBits = new[] { 70, 10, 130, 50, 110, 90, 30 };
        Product(WeaponHash.SMG).TintBits = new[] { 71, 11, 131, 51, 111, 91, 31 };
        Product(WeaponHash.AssaultRifle).TintBits = new[] { 72, 12, 132, 52, 112, 92, 32 };
        Product(WeaponHash.CarbineRifle).TintBits = new[] { 73, 13, 133, 53, 113, 93, 33 };
        Product(WeaponHash.SpecialCarbine).TintBits = new[] { 195, 189, 190, 191, 192, 193, 194 };
        Product(WeaponHash.SNSPistol).TintBits = new[] { 223, 217, 218, 219, 220, 221, 222 };
        Product(WeaponHash.AdvancedRifle).TintBits = new[] { 74, 14, 134, 54, 114, 94, 34 };
        Product(WeaponHash.MG).TintBits = new[] { 75, 15, 135, 55, 115, 95, 35 };
        Product(WeaponHash.CombatMG).TintBits = new[] { 76, 16, 136, 56, 116, 96, 36 };
        Product(WeaponHash.SawnOffShotgun).TintBits = new[] { 78, 18, 138, 58, 118, 98, 38 };
        Product(WeaponHash.PumpShotgun).TintBits = new[] { 77, 17, 137, 57, 117, 97, 37 };
        Product(WeaponHash.AssaultShotgun).TintBits = new[] { 79, 19, 139, 59, 119, 99, 39 };
        Product(WeaponHash.SniperRifle).TintBits = new[] { 82, 22, 142, 62, 122, 102, 42 };
        Product(WeaponHash.HeavySniper).TintBits = new[] { 83, 23, 143, 63, 123, 103, 43 };
        Product(WeaponHash.GrenadeLauncher).TintBits = new[] { 84, 24, 144, 64, 124, 104, 44 };
        Product(WeaponHash.Minigun).TintBits = new[] { 86, 26, 146, 66, 126, 106, 46 };
        Product(WeaponHash.RPG).TintBits = new[] { 85, 25, 145, 65, 125, 105, 45 };
        Product(WeaponHash.Pistol50).TintBits = new[] { 187, 160, 161, 162, 163, 164, 165 };
        Product(WeaponHash.AssaultSMG).TintBits = new[] { 185, 172, 173, 174, 175, 176, 177 };
        Product(WeaponHash.BullpupShotgun).TintBits = new[] { 202, 196, 197, 198, 199, 200, 201 };
        Product(WeaponHash.HeavyPistol).TintBits = new[] { 216, 210, 211, 212, 213, 214, 215 };
        Product(WeaponHash.BullpupRifle).TintBits = new[] { 209, 203, 204, 205, 206, 207, 208 };
        Product(WeaponHash.Gusenberg).TintBits = new[] { 237, 231, 232, 233, 234, 235, 236 };
        Product(WeaponHash.VintagePistol).TintBits = new[] { 230, 224, 225, 226, 227, 228, 229 };
        Product(WeaponHash.Musket).TintBits = new[] { 244, 238, 239, 240, 241, 242, 243 };
        Product(WeaponHash.Firework).TintBits = new[] { 272, 266, 267, 268, 269, 270, 271 };
        Product(WeaponHash.HeavyShotgun).TintBits = new[] { 323, 317, 318, 319, 320, 321, 322 };
        Product(WeaponHash.MarksmanRifle).TintBits = new[] { 330, 324, 325, 326, 327, 328, 329 };
        Product(WeaponHash.HomingLauncher).TintBits = new[] { 376, 370, 371, 372, 373, 374, 375 };
        Product(WeaponHash.Railgun).TintBits = new[] { 364, 358, 359, 360, 361, 362, 363 };
        Product(WeaponHash.MarksmanPistol).TintBits = new[] { 390, 384, 385, 386, 387, 388, 389 };
        Product(WeaponHash.CombatPDW).TintBits = new[] { 383, 377, 378, 379, 380, 381, 382 };
        Product(WeaponHash.MachinePistol).TintBits = new[] { -1, 405, 406, 407, 408, 409, 410 };

        Product(WeaponHash.CompactRifle).TintBits = new[] { -1, 391, 392, 393, 394, 395, 396 };
        Product(WeaponHash.DoubleBarrelShotgun).TintBits = new[] { 404, 398, 399, 400, 401, 402, 403 };
        Product(WeaponHash.Revolver).TintBits = new[] { 412, 413, 414, 415 };

        // Each hash is joaat("component_" + the name in the trailing comment).
        // func_55 maps (component, weapon) to a purchase bit. -1 uses a receipt.
        // Positive base prices come from func_166. We make standard replacements free (0).
        // A price of -1 retains the DLC price if present. Extra fills gaps below.
        Part(WeaponHash.Pistol, 0xFED0FD71, 1, 0); // pistol_clip_01
        Part(WeaponHash.Pistol, 0xED265A1C, 2, 155); // pistol_clip_02
        Part(WeaponHash.Pistol, 0x359B7AAE, 3, 189); // at_pi_flsh
        Part(WeaponHash.Pistol, 0x65EA7EBB, 4, 729); // at_pi_supp_02
        Part(WeaponHash.CombatPistol, 0x0721B079, 5, 0); // combatpistol_clip_01
        Part(WeaponHash.CombatPistol, 0xD67B4F2D, 6, 159); // combatpistol_clip_02
        Part(WeaponHash.CombatPistol, 0x359B7AAE, 7, 189); // at_pi_flsh
        Part(WeaponHash.CombatPistol, 0xC304849A, 8, 735); // at_pi_supp
        Part(WeaponHash.APPistol, 0x31C4B22A, 11, 0); // appistol_clip_01
        Part(WeaponHash.APPistol, 0x249A17D5, 12, 165); // appistol_clip_02
        Part(WeaponHash.APPistol, 0x359B7AAE, 13, 185); // at_pi_flsh
        Part(WeaponHash.APPistol, 0xC304849A, 14, 730); // at_pi_supp
        Part(WeaponHash.MicroSMG, 0xCB48AEF0, 15, 0); // microsmg_clip_01
        Part(WeaponHash.MicroSMG, 0x10E6BA2B, 16, 137); // microsmg_clip_02
        Part(WeaponHash.MicroSMG, 0x359B7AAE, 17, 190); // at_pi_flsh
        Part(WeaponHash.MicroSMG, 0x9D2FBF29, 18, 549); // at_scope_macro
        Part(WeaponHash.MicroSMG, 0xA73D4664, 19, 775); // at_ar_supp_02
        Part(WeaponHash.SMG, 0x26574997, 22, 0); // smg_clip_01
        Part(WeaponHash.SMG, 0x350966FB, 23, 134); // smg_clip_02
        Part(WeaponHash.SMG, 0x7BC4CDDC, 24, 210); // at_ar_flsh
        Part(WeaponHash.SMG, 0x3CC6BA57, 25, 549); // at_scope_macro_02
        Part(WeaponHash.SMG, 0xC304849A, 26, 815); // at_pi_supp
        Part(WeaponHash.AssaultRifle, 0xBE5EEA16, 27, 0); // assaultrifle_clip_01
        Part(WeaponHash.AssaultRifle, 0xB1214F9B, 28, 129); // assaultrifle_clip_02
        Part(WeaponHash.AssaultRifle, 0x0C164F53, 29, 159); // at_ar_afgrip
        Part(WeaponHash.AssaultRifle, 0x7BC4CDDC, 30, 189); // at_ar_flsh
        Part(WeaponHash.AssaultRifle, 0x9D2FBF29, 31, 565); // at_scope_macro
        Part(WeaponHash.AssaultRifle, 0xA73D4664, 32, 810); // at_ar_supp_02
        Part(WeaponHash.CarbineRifle, 0x9FBE33EC, 33, 0); // carbinerifle_clip_01
        Part(WeaponHash.CarbineRifle, 0x91109691, 34, 105); // carbinerifle_clip_02
        Part(WeaponHash.CarbineRifle, 0x0C164F53, 36, 132); // at_ar_afgrip
        Part(WeaponHash.CarbineRifle, 0x7BC4CDDC, 37, 150); // at_ar_flsh
        Part(WeaponHash.CarbineRifle, 0xA0D89C42, 38, 450); // at_scope_medium
        Part(WeaponHash.CarbineRifle, 0x837445AA, 39, 815); // at_ar_supp
        Part(WeaponHash.AdvancedRifle, 0xFA8FA10F, 44, 0); // advancedrifle_clip_01
        Part(WeaponHash.AdvancedRifle, 0x8EC1C979, 45, 124); // advancedrifle_clip_02
        Part(WeaponHash.AdvancedRifle, 0x7BC4CDDC, 47, 159); // at_ar_flsh
        Part(WeaponHash.AdvancedRifle, 0xAA2C45B4, 48, 450); // at_scope_small
        Part(WeaponHash.AdvancedRifle, 0x837445AA, 49, 812); // at_ar_supp
        Part(WeaponHash.MG, 0xF434EF84, 50, 0); // mg_clip_01
        Part(WeaponHash.MG, 0x82158B47, 51, 145); // mg_clip_02
        Part(WeaponHash.MG, 0x3C00AFED, 52, 450); // at_scope_small_02
        Part(WeaponHash.CombatMG, 0xE1FFB34A, 53, 0); // combatmg_clip_01
        Part(WeaponHash.CombatMG, 0xD6C59CD6, 54, 126); // combatmg_clip_02
        Part(WeaponHash.CombatMG, 0x0C164F53, 55, 129); // at_ar_afgrip
        Part(WeaponHash.CombatMG, 0xA0D89C42, 56, 559); // at_scope_medium
        Part(WeaponHash.PumpShotgun, 0xE608B35E, 59, 975); // at_sr_supp
        Part(WeaponHash.PumpShotgun, 0x7BC4CDDC, 60, 189); // at_ar_flsh
        Part(WeaponHash.AssaultShotgun, 0x94E81BC7, 64, 0); // assaultshotgun_clip_01
        Part(WeaponHash.AssaultShotgun, 0x86BD7F72, 65, 139); // assaultshotgun_clip_02
        Part(WeaponHash.AssaultShotgun, 0x0C164F53, 66, 150); // at_ar_afgrip
        Part(WeaponHash.AssaultShotgun, 0x7BC4CDDC, 67, 225); // at_ar_flsh
        Part(WeaponHash.AssaultShotgun, 0x837445AA, 68, 899); // at_ar_supp
        Part(WeaponHash.SniperRifle, 0x9BC64089, 69, 0); // sniperrifle_clip_01
        Part(WeaponHash.SniperRifle, 0xD2443DDC, 70, 0); // at_scope_large
        Part(WeaponHash.SniperRifle, 0xBC54DA77, 71, 975); // at_scope_max
        Part(WeaponHash.SniperRifle, 0xA73D4664, 72, 920); // at_ar_supp_02
        Part(WeaponHash.HeavySniper, 0x476F52F4, 76, 0); // heavysniper_clip_01
        Part(WeaponHash.HeavySniper, 0xBC54DA77, 77, 999); // at_scope_max
        Part(WeaponHash.GrenadeLauncher, 0x0C164F53, 78, 128); // at_ar_afgrip
        Part(WeaponHash.GrenadeLauncher, 0x7BC4CDDC, 79, 185); // at_ar_flsh
        Part(WeaponHash.GrenadeLauncher, 0xAA2C45B4, 80, 525); // at_scope_small
        Part(WeaponHash.Minigun, 0xC8DE6F06, 81, 0); // minigun_clip_01
        Part(WeaponHash.HeavySniper, 0xD2443DDC, 82, 0); // at_scope_large
        Part(WeaponHash.AssaultSMG, 0x8D1307B0, 83, 0); // assaultsmg_clip_01
        Part(WeaponHash.AssaultSMG, 0xBB46E417, 84, 9700); // assaultsmg_clip_02
        Part(WeaponHash.AssaultSMG, 0x7BC4CDDC, 85, 2275); // at_ar_flsh
        Part(WeaponHash.AssaultSMG, 0x9D2FBF29, 86, 10875); // at_scope_macro
        Part(WeaponHash.AssaultSMG, 0xA73D4664, 87, 12400); // at_ar_supp_02
        Part(WeaponHash.BullpupShotgun, 0x0C164F53, 88, 4100); // at_ar_afgrip
        Part(WeaponHash.BullpupShotgun, 0x7BC4CDDC, 89, 2300); // at_ar_flsh
        Part(WeaponHash.BullpupShotgun, 0xA73D4664, 90, 12450); // at_ar_supp_02
        Part(WeaponHash.Pistol50, 0x2297BE19, 91, 0); // pistol50_clip_01
        Part(WeaponHash.Pistol50, 0xD9D3AC92, 92, 9500); // pistol50_clip_02
        Part(WeaponHash.Pistol50, 0x359B7AAE, 93, 2000); // at_pi_flsh
        Part(WeaponHash.Pistol50, 0xA73D4664, 94, 12250); // at_ar_supp_02
        Part(WeaponHash.SpecialCarbine, 0x7C8BD10E, 112, 9975); // specialcarbine_clip_02
        Part(WeaponHash.SpecialCarbine, 0x0C164F53, 113, -1); // at_ar_afgrip
        Part(WeaponHash.SpecialCarbine, 0x7BC4CDDC, 114, 2525); // at_ar_flsh
        Part(WeaponHash.SpecialCarbine, 0xA0D89C42, 115, 11550); // at_scope_medium
        Part(WeaponHash.SpecialCarbine, 0xA73D4664, 116, 12500); // at_ar_supp_02
        Part(WeaponHash.SNSPistol, 0x7B0033B3, 118, 9150); // snspistol_clip_02
        Part(WeaponHash.HeavyPistol, 0x64F9C62B, 122, 3680); // heavypistol_clip_02
        Part(WeaponHash.HeavyPistol, 0x359B7AAE, 123, 710); // at_pi_flsh
        Part(WeaponHash.HeavyPistol, 0xC304849A, 124, 4800); // at_pi_supp
        Part(WeaponHash.Gusenberg, 0xEAC8C270, 126, -1); // gusenberg_clip_02
        Part(WeaponHash.BullpupRifle, 0x7BC4CDDC, 127, 2575); // at_ar_flsh
        Part(WeaponHash.BullpupRifle, 0x837445AA, 128, -1); // at_ar_supp
        Part(WeaponHash.BullpupRifle, 0xAA2C45B4, 129, -1); // at_scope_small
        Part(WeaponHash.BullpupRifle, 0x0C164F53, 130, 4275); // at_ar_afgrip
        Part(WeaponHash.BullpupRifle, 0xB3688B0F, 132, 9950); // bullpuprifle_clip_02
        Part(WeaponHash.VintagePistol, 0x33BA12E8, 134, -1); // vintagepistol_clip_02
        Part(WeaponHash.VintagePistol, 0xC304849A, 136, -1); // at_pi_supp
        Part(WeaponHash.MarksmanRifle, 0xCCFD2AC5, 139, 3612); // marksmanrifle_clip_02
        Part(WeaponHash.HeavyShotgun, 0x971CF6FD, 140, -1); // heavyshotgun_clip_02
        Part(WeaponHash.MarksmanRifle, 0x7BC4CDDC, 142, 1020); // at_ar_flsh
        Part(WeaponHash.MarksmanRifle, 0x837445AA, 143, 5000); // at_ar_supp
        Part(WeaponHash.MarksmanRifle, 0x0C164F53, 144, 1760); // at_ar_afgrip
        Part(WeaponHash.HeavyShotgun, 0x7BC4CDDC, 145, -1); // at_ar_flsh
        Part(WeaponHash.HeavyShotgun, 0xA73D4664, 146, -1); // at_ar_supp_02
        Part(WeaponHash.HeavyShotgun, 0x0C164F53, 147, -1); // at_ar_afgrip
        Part(WeaponHash.MarksmanPistol, 0xCB9E41ED, 148, 0); // marksmanpistol_clip_01
        Part(WeaponHash.CombatPDW, 0x334A5203, 150, -1); // combatpdw_clip_02
        Part(WeaponHash.CombatPDW, 0x7BC4CDDC, 151, -1); // at_ar_flsh
        Part(WeaponHash.CombatPDW, 0xAA2C45B4, 152, -1); // at_scope_small
        Part(WeaponHash.CombatPDW, 0x0C164F53, 153, -1); // at_ar_afgrip
        Part(WeaponHash.KnuckleDuster, 0xC613F685, 154, 4900); // knuckle_varmod_pimp
        Part(WeaponHash.KnuckleDuster, 0xEED9FD63, 155, 5600); // knuckle_varmod_ballas
        Part(WeaponHash.KnuckleDuster, 0x50910C31, 156, 5500); // knuckle_varmod_dollar
        Part(WeaponHash.KnuckleDuster, 0x9761D9DC, 157, 5200); // knuckle_varmod_diamond
        Part(WeaponHash.KnuckleDuster, 0x7DECFE30, 158, 4600); // knuckle_varmod_hate
        Part(WeaponHash.KnuckleDuster, 0x3F4E8AA6, 159, 4700); // knuckle_varmod_love
        Part(WeaponHash.KnuckleDuster, 0x08B808BB, 160, 4800); // knuckle_varmod_player
        Part(WeaponHash.KnuckleDuster, 0xE28BABEF, 161, 4300); // knuckle_varmod_king
        Part(WeaponHash.KnuckleDuster, 0x7AF3F785, 162, 4000); // knuckle_varmod_vagos
        Part(WeaponHash.AdvancedRifle, 0x377CD377, 163, 16500); // advancedrifle_varmod_luxe
        Part(WeaponHash.APPistol, 0x9B76C72C, 164, 15800); // appistol_varmod_luxe
        Part(WeaponHash.AssaultRifle, 0x4EAD7533, 165, 14400); // assaultrifle_varmod_luxe
        Part(WeaponHash.CarbineRifle, 0xD89B9658, 168, 17900); // carbinerifle_varmod_luxe
        Part(WeaponHash.HeavyPistol, 0x7A6A7B7B, 171, 12000); // heavypistol_varmod_luxe
        Part(WeaponHash.MarksmanRifle, 0x161E9241, 172, 17200); // marksmanrifle_varmod_luxe
        Part(WeaponHash.MicroSMG, 0x487AAE09, 174, 15100); // microsmg_varmod_luxe
        Part(WeaponHash.Pistol, 0xD7391086, 175, 18600); // pistol_varmod_luxe
        Part(WeaponHash.Pistol50, 0x77B8AB2F, 176, 20000); // pistol50_varmod_luxe
        Part(WeaponHash.SawnOffShotgun, 0x85A64DF9, 178, 13700); // sawnoffshotgun_varmod_luxe
        Part(WeaponHash.SMG, 0x27872C90, 179, 19300); // smg_varmod_luxe
        Part(WeaponHash.SniperRifle, 0x4032B5E7, 180, 13000); // sniperrifle_varmod_luxe
        Part(WeaponHash.MachinePistol, 0xC304849A, 183, 4840); // at_pi_supp
        Part(WeaponHash.MachinePistol, 0xB92C6979, 185, 3680); // machinepistol_clip_02
        Part(WeaponHash.CombatPistol, 0xC6654D72, 186, 14500); // combatpistol_varmod_lowrider
        Part(WeaponHash.MG, 0xD6DABABE, 187, 15600); // mg_varmod_lowrider
        Part(WeaponHash.CombatMG, 0x92FECCDD, 188, 14000); // combatmg_varmod_lowrider
        Part(WeaponHash.AssaultSMG, 0x278C78AF, 189, 17600); // assaultsmg_varmod_lowrider
        Part(WeaponHash.SpecialCarbine, 0x730154F2, 190, 18000); // specialcarbine_varmod_lowrider
        Part(WeaponHash.SNSPistol, 0x8033ECAF, 191, 13900); // snspistol_varmod_lowrider
        Part(WeaponHash.BullpupRifle, 0xA857BC78, 192, 16600); // bullpuprifle_varmod_low
        Part(WeaponHash.PumpShotgun, 0xA2D79DDB, 193, 16900); // pumpshotgun_varmod_lowrider
        Part(WeaponHash.SwitchBlade, 0x5B3E7DB6, 194, -1); // switchblade_varmod_var1
        Part(WeaponHash.SwitchBlade, 0xE7939662, 195, -1); // switchblade_varmod_var2
        Part(WeaponHash.Revolver, 0x16EE3040, 197, -1); // revolver_varmod_boss
        Part(WeaponHash.Revolver, 0x9493B80D, 198, -1); // revolver_varmod_goon
        Part(WeaponHash.CompactRifle, 0x59FF9BF8, 200, -1); // compactrifle_clip_02
        Part(WeaponHash.AssaultRifle, 0xDBF0A53D, 201, -1); // assaultrifle_clip_03
        Part(WeaponHash.CarbineRifle, 0xBA62E935, 202, -1); // carbinerifle_clip_03
        Part(WeaponHash.CompactRifle, 0xC607740E, 204, -1); // compactrifle_clip_03
        Part(WeaponHash.SMG, 0x79C77076, 207, -1); // smg_clip_03
        Part(WeaponHash.MiniSMG, 0x937ED0B7, 210, -1); // minismg_clip_02
        Part(WeaponHash.PistolMk2, 0x5ED6C128, 218, -1); // pistol_mk2_clip_02
        Part(WeaponHash.PistolMk2, 0x4F37DF2A, 219, -1); // pistol_mk2_clip_fmj
        Part(WeaponHash.PistolMk2, 0x85FEA109, 220, -1); // pistol_mk2_clip_hollowpoint
        Part(WeaponHash.PistolMk2, 0x2BBD7A3A, 221, -1); // pistol_mk2_clip_incendiary
        Part(WeaponHash.PistolMk2, 0x25CAAEAF, 222, -1); // pistol_mk2_clip_tracer
        Part(WeaponHash.PistolMk2, 0x43FD595B, 223, -1); // at_pi_flsh_02
        Part(WeaponHash.CombatPDW, 0x6EB8C8DB, 203, -1); // combatpdw_clip_03
        Part(WeaponHash.HeavyShotgun, 0x88C7DA53, 205, -1); // heavyshotgun_clip_03
        Part(WeaponHash.MachinePistol, 0xA9E9CAF4, 206, -1); // machinepistol_clip_03
        Part(WeaponHash.SpecialCarbine, 0x6B59AEAA, 208, -1); // specialcarbine_clip_03

        // Other DLC drums cost $22,950–27,500. Match the Service Carbine for the extended clip.
        Extra(WeaponHash.SMG, 0x79C77076, "Drum Magazine", 24000);
        Extra(WeaponHash.AssaultRifle, 0xDBF0A53D, "Drum Magazine", 26000);
        Extra(WeaponHash.CarbineRifle, 0xBA62E935, "Box Magazine", 27000);
        Extra(WeaponHash.BattleRifle, 0x1D7E2EEA, "Extended Clip", 150);

        // Legacy 3889 accepts these event finishes but omits them from the DLC shop.
        // Names and hashes: DurtyFree/gta-v-data-dumps weapons.json and GTA Online event rewards.
        Extra(WeaponHash.StunGunMultiplayer, 0x9C1BB7F7, "Bottom Dollar Bail Enforcement", 1000);
        Extra(WeaponHash.APPistol, 0x62CF4F46, "Record A", 1000);
        Extra(WeaponHash.CombatPistol, 0x537CD6DE, "Snowman", 1000);
        Extra(WeaponHash.MicroSMG, 0x77F23831, "Organics", 1000);
        Extra(WeaponHash.MicroSMG, 0xA29CDCD2, "Dildodude Camo", 1000);
        Extra(WeaponHash.MicroSMG, 0x64FC7BD6, "Employee of the Month", 1000);
        Extra(WeaponHash.CarbineRifle, 0x5FB24D6A, "Suede Bucks", 1000);
        Extra(WeaponHash.PumpShotgun, 0xF18E7235, "Bone", 1000);
        Extra(WeaponHash.PumpShotgun, 0x13B9376B, "Dildodude Camo", 1000);
        Extra(WeaponHash.HeavySniper, 0x0D3A08EC, "Santa's Helper", 1000);
        Extra(WeaponHash.SpecialCarbine, 0x120A66F8, "Skull Santa", 1000);
        Extra(WeaponHash.RPG, 0xB614EC80, "Uncle T", 1000);
        Extra(WeaponHash.Knife, 0x1615CCD3, "Eyes", 1000);
        Extra(WeaponHash.Knife, 0x4227D6AD, "Spatter", 1000);
        Extra(WeaponHash.Knife, 0x7A83C764, "Flames", 1000);
        Extra(WeaponHash.Knife, 0x64C49BE6, "Lightning", 1000);
        Extra(WeaponHash.Knife, 0x9EA58FAB, "Pills", 1000);
        Extra(WeaponHash.Knife, 0xA8E3A427, "Snakeskin", 1000);
        Extra(WeaponHash.Knife, 0x96797F47, "Lucha Libre", 1000);
        Extra(WeaponHash.Knife, 0x853ADCCA, "Trippy", 1000);
        Extra(WeaponHash.Knife, 0xB3B4B9C1, "Tequilya", 1000);
        Extra(WeaponHash.Knife, 0xC8FDE453, "Orang-O-Tang", 1000);
        Extra(WeaponHash.Bat, 0x2AB07663, "Blagueurs", 1000);
        Extra(WeaponHash.Bat, 0x1A998E71, "Spatter", 1000);
        Extra(WeaponHash.Bat, 0x3E52D5E3, "Bullet Holes", 1000);
        Extra(WeaponHash.Bat, 0x4FA5F889, "Burger Shot", 1000);
        Extra(WeaponHash.Bat, 0xE1669C0C, "Cluckin' Bell", 1000);
        Extra(WeaponHash.Bat, 0xE550A3E0, "Fatal Incursion", 1000);
        Extra(WeaponHash.Bat, 0xF71B4775, "Lucha Libre", 1000);
        Extra(WeaponHash.Bat, 0x09F0ED20, "Trippy", 1000);
        Extra(WeaponHash.Bat, 0x7B4E4FBD, "Tie-Dye", 1000);
        Extra(WeaponHash.Bat, 0x68FCAB1A, "Wall", 1000);
    }

    // range_modern.c func_422 maps challenge IDs to stat names. func_699 gives each
    // challenge's bronze, silver and gold thresholds in that ID order.
    static readonly string[] RangeNames = { "PIST", "SMG", "SG", "AR", "LMG", "HVY" };
    static readonly int[,] Goals = {
        {1400,2000,2800}, {2000,10000,20000}, {650,3000,15000},
        {4000,6000,12000}, {1250,2500,7500}, {3000,5000,10000},
        {22,32,46}, {290,590,700}, {14,18,23},
        {2500,3550,7550}, {4750,7500,17500}, {1000,3000,5000},
        {4500,5500,7500}, {5500,12000,40000}, {7500,19000,32000},
        {10000,25000,50000}, {15000,30000,45000}, {20000,40000,70000}
    };
    readonly int[] discounts = new int[7];
    int protagonist;

    // func_145 and func_146 map guns to challenges. Indices here follow RangeNames.
    static int RangeFor(WeaponHash hash)
    {
        switch (hash)
        {
            case WeaponHash.Pistol: case WeaponHash.CombatPistol: case WeaponHash.APPistol: return 0;
            case WeaponHash.MicroSMG: case WeaponHash.SMG: return 1;
            case WeaponHash.SawnOffShotgun: case WeaponHash.PumpShotgun: case WeaponHash.AssaultShotgun: return 2;
            case WeaponHash.AssaultRifle: case WeaponHash.CarbineRifle: case WeaponHash.AdvancedRifle: return 3;
            case WeaponHash.MG: case WeaponHash.CombatMG: return 4;
            case WeaponHash.Minigun: return 5;
            default: return 6; // All other weapons require medals across all six categories.
        }
    }

    static bool ReadStat(uint stat, out int value)
    {
        using (var result = new OutputArgument())
        {
            bool ok = Function.Call<bool>(Hash.STAT_GET_INT, stat, result, -1);
            value = ok ? result.GetResult<int>() : 0;
            return ok;
        }
    }

    // Protagonist indices and TOTAL_CASH keys follow SHVDN Player.Money:
    // https://github.com/scripthookvdotnet/scripthookvdotnet/blob/2c3acbfbb141bfc37bc9346167d7173cdce153de/source/scripting_v3/GTA/Player.cs#L79-L128
    uint Stat(string suffix)
    {
        return Function.Call<uint>(Hash.GET_HASH_KEY, "SP" + protagonist + "_" + suffix);
    }

    // Reconstruct the minimum medal from high scores. Story rates from func_220 (L37125).
    void RefreshDiscounts()
    {
        discounts[6] = 25;
        for (int group = 0; group < RangeNames.Length; group++)
        {
            int rate = 25;
            for (int challenge = 0; challenge < 3; challenge++)
            {
                int score, row = group * 3 + challenge;
                if (!ReadStat(Stat("MG_RANGE_" + RangeNames[group] + (challenge + 1) + "_HISCORE"), out score))
                {
                    rate = 0;
                    break;
                }
                rate = Math.Min(rate, score >= Goals[row,2] ? 25 : score >= Goals[row,1] ? 15 :
                    score >= Goals[row,0] ? 10 : 0);
            }
            discounts[group] = rate;
            discounts[6] = Math.Min(discounts[6], rate);
        }
    }

    int Price(Item item, int amount)
    {
        return (int)(((long)amount * (100 - discounts[RangeFor(item.Hash)]) + 50) / 100);
    }

    static string Cash(int amount)
    {
        return "$" + amount.ToString("N0", CultureInfo.InvariantCulture);
    }

    // Native record sizes and byte offsets for DlcWeaponData and DlcWeaponComponentData:
    // https://github.com/scripthookvdotnet/scripthookvdotnet/blob/2c3acbfbb141bfc37bc9346167d7173cdce153de/source/scripting_v3/GTA/Weapons/DlcWeaponData.cs
    Dictionary<WeaponHash, string> ReadDlc(Hash countNative, Hash dataNative)
    {
        var labels = new Dictionary<WeaponHash, string>();
        const int header = 7 * 8, length = 64;
        IntPtr data = Marshal.AllocHGlobal(header + 4 * length);
        try
        {
            int count = Function.Call<int>(countNative);
            for (int i = 0; i < count; i++)
            {
                if (!Function.Call<bool>(dataNative, i, data))
                {
                    // An incomplete SP list cannot establish that a weapon is Online-only.
                    if (dataNative == Hash.GET_DLC_WEAPON_DATA_SP) { labels.Clear(); break; }
                    continue;
                }
                WeaponHash hash = (WeaponHash)Marshal.ReadInt32(data, 8);
                string label = Marshal.PtrToStringAnsi(IntPtr.Add(data, header + length), length);
                int end = label.IndexOf('\0');
                labels[hash] = end > 0 ? label.Substring(0, end) : null;
                // The SP list has different indices. Only use it for membership.
                if (dataNative != Hash.GET_DLC_WEAPON_DATA) continue;
                Item item = Product(hash);
                item.Dlc = true;
                int price = Marshal.ReadInt32(data, 24);
                item.Price = price > 0 ? price : -1;
                item.AmmoPrice = Marshal.ReadInt32(data, 32);
                int clip = Marshal.ReadInt32(data, 48);
                // Our default is two clips. The largest clip observed on Legacy 3889 is 15000 (WT_RAYMINIGUN).
                item.Pack = clip > 0 && clip <= 15000 ? 2 * clip : 0;
                int parts = Function.Call<int>(Hash.GET_NUM_DLC_WEAPON_COMPONENTS, i);
                for (int j = 0; j < parts; j++)
                {
                    if (!Function.Call<bool>(Hash.GET_DLC_WEAPON_COMPONENT_DATA, i, j, data)) continue;
                    uint component = (uint)Marshal.ReadInt32(data, 24);
                    item.Parts[component] = new Accessory {
                        Standard = Marshal.ReadInt32(data, 8) != 0,
                        Price = Marshal.ReadInt32(data, 40)
                    };
                }
            }
        }
        finally { Marshal.FreeHGlobal(data); }
        return labels;
    }

    static string DescriptionLabel(string name, string label)
    {
        if (label != null && Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, label)) return label;
        if (string.IsNullOrEmpty(name) || !name.StartsWith("WT_")) return null;
        if (Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, name + "_DESC")) return name + "_DESC";
        label = "WTD_" + name.Substring(3);
        return Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, label) ? label : null;
    }

    static void MarkOnlineVariants(IEnumerable<Item> items, ICollection<WeaponHash> story)
    {
        // Base weapons are absent from both DLC lists. An incomplete SP list is ambiguous.
        if (story.Count == 0) return;
        foreach (var group in items.GroupBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            if (!group.Any(item => !item.Dlc || story.Contains(item.Hash))) continue;
            foreach (Item item in group)
                if (item.Dlc && !story.Contains(item.Hash)) item.Name += " (Online)";
        }
    }

    void BuildCatalog()
    {
        // Combine the running game’s DLC catalogue with Story Mode stock.
        var descriptions = ReadDlc(Hash.GET_NUM_DLC_WEAPONS, Hash.GET_DLC_WEAPON_DATA);
        var story = ReadDlc(Hash.GET_NUM_DLC_WEAPONS_SP, Hash.GET_DLC_WEAPON_DATA_SP);
        ApplyStockData();
        Category equipment = categories.Find(c => c.Group == WeaponGroup.PetrolCan);
        // Parachute price L35248, labels L38807 and L60808, display prop L5538.
        equipment.Items.Add(new Item {
            Hash = WeaponHash.Parachute, Price = 100,
            Name = Game.GetLocalizedString("WT_PARA"),
            DescriptionLabel = Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, "WTD_PARA") ? "WTD_PARA" : null
        });
        foreach (Item item in products.Values)
        {
            WeaponHash hash = item.Hash;
            if (item.Price < 0 || hash == WeaponHash.Parachute) continue;
            if (hash == WeaponHash.Unarmed || !Function.Call<bool>(Hash.IS_WEAPON_VALID, (uint)hash)) continue;
            // Legacy 3889 registers WEAPON_STRICKLER and its model, but Rockstar only
            // ships the playable PC rifle on Enhanced (Newswire 9k3545a9717113).
            if ((uint)hash == 0x8DBEA147) continue;
            Model model = new Model(Function.Call<int>(Hash.GET_WEAPONTYPE_MODEL, (uint)hash));
            if (!model.IsValid || !model.IsInCdImage) continue;
            WeaponGroup group = (WeaponGroup)Function.Call<uint>(Hash.GET_WEAPONTYPE_GROUP, (uint)hash);
            if (group == WeaponGroup.Unarmed) group = WeaponGroup.Melee;
            if (group == WeaponGroup.Stungun) group = WeaponGroup.Pistol;
            Category category = categories.Find(c => c.Group == group) ?? equipment;
            string key = Weapon.GetDisplayNameFromHash(hash);
            if (string.IsNullOrEmpty(key) || key == "WT_INVALID") continue;
            string name = Weapon.GetHumanNameFromHash(hash);
            if (string.IsNullOrWhiteSpace(name) || name == "NULL" || name == "WT_INVALID" || name == key) continue;
            string description;
            descriptions.TryGetValue(hash, out description);
            item.Name = name;
            item.DescriptionLabel = DescriptionLabel(key, description);
            if (group == WeaponGroup.Thrown) item.Pack = 1;
            else if (group == WeaponGroup.Melee || item.AmmoPrice <= 0) item.Pack = 0;
            item.StartingAmmo = StartingAmmo(hash, item.Pack, group);
            item.Tints = TintLabels(item, group);
            category.Items.Add(item);
        }
        categories.RemoveAll(c => c.Items.Count == 0);
        MarkOnlineVariants(categories.SelectMany(c => c.Items), story.Keys);
        foreach (Category c in categories)
            c.Items.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        catalogReady = true;
    }

    void OnTick(object sender, EventArgs e)
    {
        try { UpdateShop(); }
        catch { Cleanup(); throw; }
    }

    void UpdateShop()
    {
        Ped ped = Game.Player.Character;
        if (ped == null || !ped.Exists() || ped.IsDead || Game.IsCutsceneActive ||
            Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
        {
            Cleanup();
            return;
        }
        Vector3 pos = ped.Position;
        if (crate == null || !crate.Exists())
        {
            if (page != Page.Closed) Close();
            RemoveDisplayRifle();
            Interval = 350;
            for (int i = 0; i < Stores.GetLength(0); i++)
            {
                Vector3 location = new Vector3(Stores[i,0], Stores[i,1], Stores[i,2]);
                if (pos.DistanceTo(location) > 10f) continue;
                if (!crateModel.HasValue)
                {
                    crateModel = new Model("prop_box_ammo03a_set2");
                    crateModel.Value.Request();
                }
                if (!crateModel.Value.IsLoaded) return;
                crate = Prop.Create(crateModel.Value, location, new Vector3(0, 0, Stores[i,3]), false, false);
                if (crate != null && crate.Exists())
                {
                    Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, crate);
                    crate.IsPositionFrozen = true;
                }
                break;
            }
            ReleaseCrateModel();
            return;
        }
        float distance = pos.DistanceTo(crate.Position);
        if (distance > 15f) { Cleanup(); return; }
        UpdateDisplayRifle();
        Interval = distance > 3f ? 150 : 0;
        if (distance > 1.65f || Game.IsPaused || !Game.Player.CanControlCharacter ||
            ped.IsInVehicle() || (customer != null && ped.Handle != customer.Handle))
        {
            Close();
            return;
        }
        PedHash modelHash = (PedHash)ped.Model.Hash;
        if (modelHash != PedHash.Michael && modelHash != PedHash.Franklin &&
            modelHash != PedHash.Trevor)
        {
            Close();
            return;
        }
        if (camera != null && (!camera.Exists() ||
            Function.Call<int>(Hash.GET_RENDERING_CAM) != camera.Handle))
        {
            Close();
            return;
        }
        // Context, pause, frontend and cellphone control IDs: https://docs.fivem.net/docs/game-references/controls/
        if (page == Page.Closed)
        {
            if (!Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_RENDERING) ||
                Function.Call<bool>(Hash.IS_MOBILE_PHONE_CALL_ONGOING)) return;
            GTA.UI.Screen.ShowHelpTextThisFrame("Press ~INPUT_CONTEXT~ to browse weapons.");
            if (!Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 51)) return;
            if (!catalogReady) BuildCatalog();
            customer = ped;
            protagonist = modelHash == PedHash.Michael ? 0 : modelHash == PedHash.Franklin ? 1 : 2;
            RefreshDiscounts();
            LoadReceipts();
            Array.Clear(selection, 0, selection.Length);
            page = Page.Groups;
            Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, Banner, false);
            return;
        }
        Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
        // Keep P/Start for pause. Escape also maps to Cancel, so leave alternate pause (200) disabled.
        Function.Call(Hash.ENABLE_CONTROL_ACTION, 0, 199, true);
        if (Pressed(202) || Pressed(177))
        {
            Back();
            if (page == Page.Closed) return;
        }
        else if (Pressed(172) || Pressed(188)) Move(-1);
        else if (Pressed(173) || Pressed(187)) Move(1);
        else if (Pressed(201) || Pressed(176)) Accept();
        UpdatePreview();
        Draw();
    }

    static bool Pressed(int id)
    {
        return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, id);
    }

    void Close()
    {
        if (page == Page.Closed) return;
        StopPreview();
        Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, Banner);
        customer = null;
        page = Page.Closed;
        message = null;
        offers.Clear();
    }

    void UpdateDisplayRifle()
    {
        if (displayRifle != null && displayRifle.Exists()) return;
        if (!requestingRifle)
        {
            displayModel = new Model(Function.Call<int>(Hash.GET_WEAPONTYPE_MODEL, (uint)WeaponHash.CarbineRifleMk2));
            displayModel.Request();
            requestingRifle = true;
        }
        if (!displayModel.IsLoaded) return;

        // Roll the rifle onto its side. Local Y becomes vertical after the 90 degree rotation.
        Vector3 min, max, rifleMin, rifleMax;
        crate.Model.GetDimensions(out min, out max);
        displayModel.GetDimensions(out rifleMin, out rifleMax);
        Vector3 lid = crate.GetOffsetPosition(new Vector3((min.X + max.X) / 2, (min.Y + max.Y) / 2,
            max.Z - rifleMin.Y + 0.006f));
        float heading = crate.Heading + (max.X - min.X >= max.Y - min.Y ? 12f : 78f);
        displayRifle = Prop.CreateNoOffset(displayModel, lid, new Vector3(90f, 0f, heading), false);
        displayModel.MarkAsNoLongerNeeded();
        requestingRifle = false;
        if (displayRifle == null || !displayRifle.Exists()) return;
        displayRifle.IsCollisionEnabled = false;
        displayRifle.IsPositionFrozen = true;
    }

    void RemoveDisplayRifle()
    {
        if (requestingRifle) displayModel.MarkAsNoLongerNeeded();
        requestingRifle = false;
        if (displayRifle != null && displayRifle.Exists()) displayRifle.Delete();
        displayRifle = null;
    }

    void ReleaseCrateModel()
    {
        if (crateModel.HasValue) crateModel.Value.MarkAsNoLongerNeeded();
        crateModel = null;
    }

    void Cleanup()
    {
        ReleaseCrateModel();
        Close();
        RemoveDisplayRifle();
        if (crate != null && crate.Exists()) crate.Delete();
        crate = null;
    }

    int Count
    {
        get
        {
            if (page == Page.Groups) return categories.Count;
            if (page == Page.Weapons) return Group.Items.Count;
            return offers.Count;
        }
    }

    void Move(int delta)
    {
        Index = (Index + delta + Count) % Count;
        message = null;
        if (page == Page.Weapons) SelectPreview();
        else if (page != Page.Groups) PreparePreview();
    }

    void Back()
    {
        message = null;
        if (page == Page.Groups) Close();
        else if (page == Page.Weapons) { StopPreview(); page = Page.Groups; }
        else if (page == Page.Options) { page = Page.Weapons; PreparePreview(); }
        else { page = Page.Options; BuildOffers(); }
    }

    void Accept()
    {
        message = null;
        if (page == Page.Groups || page == Page.Weapons)
        {
            page = page == Page.Groups ? Page.Weapons : Page.Options;
            Index = 0;
            if (page == Page.Weapons) SelectPreview();
            else BuildOffers();
            return;
        }
        Offer offer = offers[Index];
        if (offer.Apply == null || offer.Cost < 0) return;
        if (offer.Cost == 0)
        {
            if (!offer.Apply()) Notify("Unavailable.");
        }
        else Purchase(offer);
        BuildOffers();
    }

    static bool SetCash(uint stat, int value)
    {
        int actual;
        return Function.Call<bool>(Hash.STAT_SET_INT, stat, value, true) &&
            ReadStat(stat, out actual) && actual == value;
    }

    void Purchase(Offer offer)
    {
        uint cash = Stat("TOTAL_CASH");
        int balance;
        if (!ReadStat(cash, out balance)) { Notify("Balance unavailable."); return; }
        if (offer.Cost > balance) { Notify("Insufficient funds."); return; }

        // Verify payment before delivery. Refund only our own debit on failure.
        int debited = balance - offer.Cost;
        bool delivered = false;
        try
        {
            if (SetCash(cash, debited)) delivered = offer.Apply();
        }
        finally
        {
            if (!delivered)
            {
                int actual;
                bool restored = ReadStat(cash, out actual) &&
                    (actual == balance || (actual == debited && SetCash(cash, balance)));
                Notify(restored ? "Unavailable. No charge." : "Check balance. Payment error.");
            }
        }
        if (delivered) Notify("Purchased for " + Cash(offer.Cost));
    }

    void Notify(string text)
    {
        message = text;
        until = Game.GameTime + 2400;
    }

    void BuildOffers()
    {
        offers.Clear();
        Item item = Selected;
        WeaponHash hash = item.Hash;
        if (hash == WeaponHash.Parachute)
        {
            offers.Add(HasParachute() ? new Offer("Parachute", "Owned", 0, null) :
                new Offer("Buy parachute", null, Price(item, item.Price), BuyParachute));
        }
        else if (!customer.Weapons.HasWeapon(hash))
        {
            page = Page.Options;
            offers.Add(new Offer("Buy weapon", null, Price(item, item.Price), delegate {
                if (customer.Weapons.HasWeapon(hash)) return false;
                customer.Weapons.Give(hash, item.StartingAmmo, false, true);
                return customer.Weapons.HasWeapon(hash);
            }));
        }
        else
        {
            Weapon weapon = customer.Weapons[hash];
            if (page == Page.CamoColours)
            {
                uint camo = ActiveCamo();
                if (camo != 0) AddColours(camo);
                else { page = Page.Options; BuildOffers(); return; }
            }
            else if (page == Page.Tints)
            {
                for (int i = 0; i < item.Tints.Length; i++) AddTint(weapon, i);
            }
            else
            {
                AddAmmo(weapon);
                if (item.Tints.Length > 1)
                    offers.Add(new Offer("Tints", ">", 0, delegate { page = Page.Tints; Index = 0; return true; }));
                if (ActiveCamo() != 0)
                    offers.Add(new Offer("Camo Colours", ">", 0, delegate { page = Page.CamoColours; Index = 0; return true; }));
                AddParts(weapon, item);
            }
        }
        if (offers.Count == 0)
        {
            page = Page.Weapons;
            if (message == null) Notify("No upgrades available.");
        }
        Index = Math.Max(0, Math.Min(Index, Count - 1));
        PreparePreview();
    }

    bool HasParachute()
    {
        return Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, customer, (uint)WeaponHash.Parachute, false);
    }

    bool BuyParachute()
    {
        if (HasParachute()) return false;
        // L86679-L86750 sets the pack, smoke and canopy defaults and tests reserve IDs
        // 288..301. func_499 maps them to bits 281..294 (bank 8 bits 25..31, bank 9 bits 0..6).
        int low, high, style;
        if (!ReadStat(Stat("WEAP_TINT_PURCH_8"), out low) ||
            !ReadStat(Stat("WEAP_TINT_PURCH_9"), out high)) return false;
        bool reserve = ((uint)low >> 25) != 0 || (high & 0x7f) != 0;
        if (!ReadStat(Stat("PARACHUTE_CURRENT_TINT"), out style)) style = 5;

        Function.Call(Hash.GIVE_WEAPON_TO_PED, customer, (uint)WeaponHash.Parachute, 1, false, false);
        if (!HasParachute()) return false;
        // func_917 records purchase ID 13 (L86683), mapped to bit 157 by func_499 (L61859).
        if (Ownership(true, 0, 157, true) != true)
        {
            Function.Call(Hash.REMOVE_WEAPON_FROM_PED, customer, (uint)WeaponHash.Parachute);
            return false;
        }

        int player = Game.Player.Handle;
        Function.Call(Hash.SET_PLAYER_PARACHUTE_PACK_TINT_INDEX, player, 0);
        Function.Call(Hash.CLEAR_PLAYER_PARACHUTE_MODEL_OVERRIDE, player);
        Function.Call(Hash.CLEAR_PLAYER_PARACHUTE_VARIATION_OVERRIDE, player);
        Function.Call(Hash.SET_PLAYER_PARACHUTE_SMOKE_TRAIL_COLOR, player, 255, 255, 255);
        Function.Call(Hash.SET_PLAYER_CAN_LEAVE_PARACHUTE_SMOKE_TRAIL, player, false);

        // func_907 maps styles 0..17 to canopy models and local tint indices for both chutes.
        if (style < 0 || style > 17) style = 0;
        string canopy = style < 14 ? "lts_p_para_pilot2_sp_s" :
            style < 17 ? "tr_prop_tr_para_sp_s_01a" : "reh_prop_reh_para_sp_s_01a";
        int tint = style < 14 ? style : style < 17 ? style - 13 : 1;
        uint model = Function.Call<uint>(Hash.GET_HASH_KEY, canopy);
        Function.Call(Hash.SET_PLAYER_PARACHUTE_TINT_INDEX, player, tint);
        Function.Call(Hash.SET_PLAYER_PARACHUTE_MODEL_OVERRIDE, player, model);
        if (reserve)
        {
            Function.Call(Hash.SET_PLAYER_HAS_RESERVE_PARACHUTE, player);
            Function.Call(Hash.SET_PLAYER_RESERVE_PARACHUTE_TINT_INDEX, player, tint);
            Function.Call(Hash.SET_PLAYER_RESERVE_PARACHUTE_MODEL_OVERRIDE, player, model);
        }
        return true;
    }

    uint AmmoType(WeaponHash weapon)
    {
        // Mk II magazine behaviour: https://github.com/citizenfx/natives/blob/master/WEAPON/GetPedAmmoTypeFromWeapon.md
        return Function.Call<uint>(Hash.GET_PED_AMMO_TYPE_FROM_WEAPON, customer, (uint)weapon);
    }

    void AddAmmo(Weapon weapon)
    {
        int pack = Selected.Pack;
        if (pack == 0) return;
        WeaponHash hash = weapon.Hash;
        uint type = AmmoType(hash);
        if (type == 0) return;
        int maximum;
        using (var result = new OutputArgument())
        {
            if (!Function.Call<bool>(Hash.GET_MAX_AMMO_BY_TYPE, customer, type, result)) return;
            maximum = result.GetResult<int>();
        }
        if (maximum <= 0) return;
        if (Selected.IsMk2)
        {
            foreach (var clip in Selected.SpecialPacks)
            {
                if (!Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, customer, (uint)hash, clip.Key)) continue;
                pack = clip.Value;
                break;
            }
        }
        int before = Function.Call<int>(Hash.GET_PED_AMMO_BY_TYPE, customer, type);
        int amount = Math.Min(pack, maximum - before);
        if (amount <= 0)
        {
            offers.Add(new Offer("Ammunition", "Full", 0, null));
            return;
        }
        // L88385-L88436 passes the full pack price to checkout. We cap delivery at the ammo limit.
        int cost = Price(Selected, Group.Group == WeaponGroup.Thrown ? Selected.Price : Selected.AmmoPrice);
        offers.Add(new Offer("Ammo +" + amount + " (" + before + ")", null, cost, delegate {
            if (!customer.Weapons.HasWeapon(hash) || AmmoType(hash) != type ||
                Function.Call<int>(Hash.GET_PED_AMMO_BY_TYPE, customer, type) != before) return false;
            Function.Call(Hash.SET_PED_AMMO_BY_TYPE, customer, type, before + amount);
            int after = Function.Call<int>(Hash.GET_PED_AMMO_BY_TYPE, customer, type);
            if (after == before + amount) return true;
            if (after != before) Function.Call(Hash.SET_PED_AMMO_BY_TYPE, customer, type, before);
            return false;
        }));
    }

    static bool UsablePartName(string name)
    {
        long number;
        return !string.IsNullOrWhiteSpace(name) && name != "NULL" && name != "WCT_INVALID" &&
            name != "WT_INVALID" && !string.Equals(name, "Invalid", StringComparison.OrdinalIgnoreCase) &&
            !long.TryParse(name, out number);
    }

    static string PartName(WeaponComponent part)
    {
        string name = part.LocalizedName;
        if (UsablePartName(name)) return name;
        // SHVDN's DisplayName also searches the weapon's DLC shop component labels.
        string key = part.DisplayName;
        if (UsablePartName(key))
        {
            name = Game.GetLocalizedString(key);
            if (UsablePartName(name) && name != key) return name;
        }
        string fallback = Enum.GetName(typeof(WeaponComponentHash), part.ComponentHash);
        return UsablePartName(fallback) ? Regex.Replace(fallback, "([a-z])([A-Z])", "$1 $2") : null;
    }

    // One append-only receipt per purchase without an unambiguous Story Mode stat.
    readonly HashSet<string> receipts = new HashSet<string>();
    readonly string receiptPath;
    bool receiptsReady;

    void LoadReceipts()
    {
        receiptsReady = false;
        try
        {
            receipts.Clear();
            receipts.UnionWith(File.ReadAllLines(receiptPath));
            receiptsReady = true;
        }
        catch (FileNotFoundException) { receiptsReady = true; }
        catch (IOException) { Notify("Purchase history unavailable."); }
        catch (UnauthorizedAccessException) { Notify("Purchase history unavailable."); }
    }

    // Returns null when ownership cannot be established. Never charge on a failed read.
    bool? Ownership(bool tint, uint variant, int bit, bool purchase)
    {
        if (bit >= 0)
        {
            // func_500/918 use 13 tint stats and func_524/963 use 7 addon stats, each 32 bits.
            if (bit >= (tint ? 416 : 224)) return null;
            uint stat = Stat((tint ? "WEAP_TINT_PURCH_" : "WEAP_ADDON_PURCH_") + bit / 32);
            int flags, mask = 1 << (bit % 32);
            if (!ReadStat(stat, out flags)) return null;
            if ((flags & mask) != 0) return true;
            if (!purchase) return false;
            return Function.Call<bool>(Hash.STAT_SET_INT, stat, flags | mask, true);
        }
        if (!receiptsReady) return null;
        string key = protagonist + " " + ((uint)Selected.Hash).ToString("X8") +
            (tint ? " tint " : " part ") + variant.ToString("X8");
        if (receipts.Contains(key)) return true;
        if (!purchase) return false;
        try
        {
            File.AppendAllText(receiptPath, key + Environment.NewLine);
            receipts.Add(key);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    // Recheck ownership before fitting, then persist only a successful paid change.
    Offer Upgrade(string label, bool tint, uint variant, int bit, int price, Func<bool> apply, Action undo)
    {
        bool? owned = price == 0 ? true : Ownership(tint, variant, bit, false);
        if (!owned.HasValue) return new Offer(label, "Unavailable", 0, null);
        int cost = owned.Value ? 0 : Price(Selected, price);
        return new Offer(label, cost == 0 ? (tint ? "Apply" : "Fit") : null, cost, delegate {
            if (cost > 0 && Ownership(tint, variant, bit, false) != false) return false;
            bool committed = false;
            try
            {
                committed = apply() && (cost == 0 || Ownership(tint, variant, bit, true) == true);
                return committed;
            }
            finally { if (!committed) undo(); }
        });
    }

    static bool TakesComponent(WeaponHash weapon, uint component)
    {
        return Function.Call<bool>(Hash.DOES_WEAPON_TAKE_WEAPON_COMPONENT, (uint)weapon, component);
    }

    static IEnumerable<WeaponComponent> CompatibleParts(Weapon weapon)
    {
        for (int i = 0; i < weapon.Components.Count; i++)
        {
            WeaponComponent part = weapon.Components[i];
            // Mk II weapons are sold separately. The upgrade marker can even be active on a base gun.
            if (part == null || part.ComponentHash == WeaponComponentHash.GunrunMk2Upgrade) continue;
            // The Carbine Rifle rail cover attaches but glitches visually on Legacy 3889.
            if (part.ComponentHash == WeaponComponentHash.AtRailCover01) continue;
            if (TakesComponent(weapon.Hash, (uint)part.ComponentHash)) yield return part;
        }
    }

    void AddParts(Weapon weapon, Item item)
    {
        // Slides are fitted with their frames. Keep them out of the list of separate purchases.
        var slides = item.Parts.Values.Where(data => data.Slide != 0).Select(data => data.Slide).ToList();
        var parts = CompatibleParts(weapon).Where(part => !slides.Contains((uint)part.ComponentHash)).ToList();
        var slots = parts.ToLookup(part => part.AttachmentPoint);
        foreach (var slot in slots)
        {
            var missing = slot.Where(part => !item.Parts.ContainsKey((uint)part.ComponentHash)).ToList();
            if (missing.Count == 0) continue;

            // SHVDN exposes no default flag outside the DLC catalog. On Legacy 3889 the
            // missing defaults were 23 magazines and the handheld flashlight's built-in light.
            foreach (var part in missing)
                item.Parts.Add((uint)part.ComponentHash, new Accessory());
            bool clip = slot.Key == WeaponAttachmentPoint.Clip || slot.Key == WeaponAttachmentPoint.Clip2;
            if (missing.Count == 1 && (clip || slot.Key == WeaponAttachmentPoint.Flash) &&
                !slot.Any(part => item.Parts[(uint)part.ComponentHash].Standard))
            {
                Accessory original = item.Parts[(uint)missing[0].ComponentHash];
                original.Standard = true;
                if (clip) original.Name = "Default Clip";
            }
        }
        foreach (var part in parts)
        {
            Accessory data = item.Parts[(uint)part.ComponentHash];
            if (data.Standard && slots[part.AttachmentPoint].Count() == 1) continue;
            AddPart(weapon, part, data);
        }
    }

    WeaponComponent MatchingPart(Weapon weapon, WeaponComponent target, bool standard)
    {
        foreach (WeaponComponent other in CompatibleParts(weapon))
        {
            if (other.ComponentHash == target.ComponentHash ||
                other.AttachmentPoint != target.AttachmentPoint) continue;
            Accessory data;
            if (standard ? Selected.Parts.TryGetValue((uint)other.ComponentHash, out data) && data.Standard
                         : other.Active) return other;
        }
        return null;
    }

    void AddPart(Weapon weapon, WeaponComponent part, Accessory data)
    {
        uint hash = (uint)part.ComponentHash;
        string label = data.Name ?? PartName(part) ?? "Attachment " + hash.ToString("X8");
        WeaponComponent slide = data.Slide == 0 ? null : weapon.Components[(WeaponComponentHash)data.Slide];
        if (part.Active)
        {
            if (data.Standard) { offers.Add(new Offer(label, "Fitted", 0, null)); return; }
            offers.Add(new Offer(label, "Remove", 0, delegate {
                WeaponComponent original = MatchingPart(weapon, part, true);
                if (original != null) original.Active = true;
                else part.Active = false;
                if (part.Active) return false;
                if (slide == null || !slide.Active) return true;
                slide.Active = false;
                if (!slide.Active) return true;
                part.Active = true;
                return false;
            }));
            return;
        }
        WeaponComponent previous = null, previousSlide = null;
        int price = data.Standard ? 0 : data.Price < 0 ? 1000 : data.Price;
        Offer offer = Upgrade(label, false, hash, data.Bit, price,
            delegate {
                previous = MatchingPart(weapon, part, false);
                if (slide != null) previousSlide = slide.Active ? slide : MatchingPart(weapon, slide, false);
                part.Active = true;
                if (slide != null && part.Active) slide.Active = true;
                return part.Active && (slide == null || slide.Active);
            },
            delegate {
                part.Active = false;
                if (slide != null) slide.Active = false;
                if (previous != null) previous.Active = true;
                if (previousSlide != null) previousSlide.Active = true;
            });
        offer.TrialPart = part;
        offers.Add(offer);
    }

    uint ActiveCamo()
    {
        if (Selected.IsMk2)
            foreach (var part in Selected.Parts)
                if (part.Value.Camo && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, customer,
                    (uint)Selected.Hash, part.Key)) return part.Key;
        return 0;
    }

    int Colour(uint component)
    {
        return Function.Call<int>(Hash.GET_PED_WEAPON_COMPONENT_TINT_INDEX, customer, (uint)Selected.Hash, component);
    }

    void SetColour(uint component, int colour)
    {
        Function.Call(Hash.SET_PED_WEAPON_COMPONENT_TINT_INDEX, customer, (uint)Selected.Hash, component, colour);
    }

    void AddColours(uint camo)
    {
        uint slide = Selected.Parts[camo].Slide;
        if (slide != 0 && !Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, customer, (uint)Selected.Hash, slide))
            slide = 0;
        int current = Colour(camo), slideColour = slide == 0 ? current : Colour(slide);
        for (int i = 0; i < Selected.Tints.Length; i++)
        {
            int colour = i;
            bool applied = current == colour && slideColour == colour;
            offers.Add(new Offer(Selected.Tints[i], applied ? "Applied" : "Apply", 0, delegate {
                if (ActiveCamo() != camo) return false;
                SetColour(camo, colour);
                if (slide != 0) SetColour(slide, colour);
                if (Colour(camo) == colour && (slide == 0 || Colour(slide) == colour)) return true;
                SetColour(camo, current);
                if (slide != 0) SetColour(slide, slideColour);
                return false;
            }));
        }
    }

    // GET_WEAPON_TINT_COUNT reports 33 on Mk II weapons. ENT and AddonWeapons both use 0–31.
    // The crate also omits melee, throwable and equipment tints as a group.
    static string[] TintLabels(Item item, WeaponGroup group)
    {
        WeaponHash hash = item.Hash;
        if (group == WeaponGroup.Melee || group == WeaponGroup.Thrown ||
            group == WeaponGroup.PetrolCan || group == WeaponGroup.FireExtinguisher)
            return Array.Empty<string>();

        bool ray = hash == WeaponHash.UpNAtomizer || hash == WeaponHash.UnholyHellbringer ||
            hash == WeaponHash.Widowmaker;
        string prefix = item.IsMk2 ? "WCT_TINT_" : ray ? "RWT_TINT" : "WM_TINT";
        int count = Math.Min(Function.Call<int>(Hash.GET_WEAPON_TINT_COUNT, (uint)hash),
            item.IsMk2 ? 32 : ray ? 7 : OriginalTints.Length);
        var labels = new List<string>();
        for (int i = 0; i < count; i++)
        {
            string key = prefix + i;
            string label = Game.GetLocalizedString(key);
            if (string.IsNullOrWhiteSpace(label) || label == "NULL" || label == key) label = "Tint " + i;
            labels.Add(label);
        }
        return labels.ToArray();
    }

    // func_143 (L16688-L16908) gives the Mk II flat price and standard/DLC prices
    // in menu order. These arrays use native tint indices. We restore index 0 for free
    // and use DLC pricing for ray weapons whose prices are Online tunables (L16531).
    static readonly int[] OriginalTints = { 0, 200, 1000, 800, 100, 600, 400, 1500 };
    static readonly int[] DlcTints = { 0, 5250, 10000, 7500, 5000, 5750, 5500, 12500 };

    void AddTint(Weapon weapon, int index)
    {
        string label = Selected.Tints[index];
        int previous = (int)weapon.Tint;
        if (previous == index) { offers.Add(new Offer(label, "Applied", 0, null)); return; }
        int[] bits = Selected.TintBits;
        int bit = bits != null && index > 0 && index <= bits.Length ? bits[index - 1] : -1;
        int price = index == 0 ? 0 : Selected.IsMk2 ? 5000 :
            (Selected.Dlc ? DlcTints : OriginalTints)[index];
        offers.Add(Upgrade(label, true, (uint)index, bit, price,
            delegate { weapon.Tint = (WeaponTint)index; return (int)weapon.Tint == index; },
            delegate { weapon.Tint = (WeaponTint)previous; }));
    }

    void SelectPreview()
    {
        bool parachute = Selected.Hash == WeaponHash.Parachute;
        stats = parachute ? null : ReadStats(Selected.Hash);
        ClearPreviewObject();
        ReleasePreviewAsset();
        if (parachute)
        {
            Model pack = new Model("p_parachute_s_shop");
            pack.Request();
            packModel = pack;
            previewDeadline = Game.GameTime + 2000;
            return;
        }
        WeaponAsset asset = (uint)Selected.Hash;
        asset.Request();
        previewAsset = asset;
        PreparePreview();
    }

    void PreparePreview()
    {
        if (!previewAsset.HasValue) return;
        previewParts.Clear();
        previewTint = 0;
        previewCamo = previewSlide = 0;
        if (customer.Weapons.HasWeapon(Selected.Hash))
        {
            Weapon weapon = customer.Weapons[Selected.Hash];
            WeaponComponent swap = page == Page.Options ? offers[Index].TrialPart : null;
            previewTint = page == Page.Tints ? Index : (int)weapon.Tint;
            uint slide = swap == null ? 0 : Selected.Parts[(uint)swap.ComponentHash].Slide;
            WeaponComponent trialSlide = slide == 0 ? null : weapon.Components[(WeaponComponentHash)slide];
            for (int i = 0; i < weapon.Components.Count; i++)
            {
                WeaponComponent part = weapon.Components[i];
                if (part == null || !part.Active) continue;
                if (swap != null && part.AttachmentPoint == swap.AttachmentPoint) continue;
                if (trialSlide != null && part.AttachmentPoint == trialSlide.AttachmentPoint) continue;
                if (!AddPreviewPart(part) && Selected.Parts.ContainsKey((uint)part.ComponentHash))
                {
                    PreviewFailed("Component unavailable.");
                    return;
                }
            }
            if ((swap != null && !AddPreviewPart(swap)) || (trialSlide != null && !AddPreviewPart(trialSlide)))
            {
                PreviewFailed("Component unavailable.");
                return;
            }
            uint camo = ActiveCamo();
            if (camo != 0 && previewParts.Contains((WeaponComponentHash)camo))
            {
                previewCamo = camo;
                previewSlide = Selected.Parts[camo].Slide;
                previewColour = page == Page.CamoColours ? Index : Colour(camo);
            }
        }
        previewDeadline = Game.GameTime + 2000;
    }

    bool AddPreviewPart(WeaponComponent part)
    {
        WeaponComponentHash hash = part.ComponentHash;
        Model model;
        if (!componentModels.TryGetValue(hash, out model))
        {
            model = new Model(Function.Call<int>(Hash.GET_WEAPON_COMPONENT_TYPE_MODEL, (uint)hash));
            // gunclub_shop func_100 only streams components with a separate model.
            // A built-in clip without a display model must not hide the whole weapon.
            if (!model.IsValid || !model.IsInCdImage)
            {
                Accessory data;
                return part.AttachmentPoint != WeaponAttachmentPoint.GunRoot &&
                    Selected.Parts.TryGetValue((uint)hash, out data) && data.Standard;
            }
            componentModels.Add(hash, model);
            model.Request();
        }
        else if (!model.IsLoaded) model.Request();
        if (part.AttachmentPoint == WeaponAttachmentPoint.GunRoot) rootParts.Add(hash);
        previewParts.Add(hash);
        return true;
    }

    static int[] ReadStats(WeaponHash hash)
    {
        // Five byte percentages aligned to 8-byte slots:
        // https://github.com/citizenfx/natives/blob/master/WEAPON/GetWeaponHudStats.md
        IntPtr buffer = Marshal.AllocHGlobal(5 * 8);
        try
        {
            if (!Function.Call<bool>(Hash.GET_WEAPON_HUD_STATS, (uint)hash, buffer)) return null;
            int[] values = new int[5];
            for (int i = 0; i < values.Length; i++)
                values[i] = Math.Min(100, (int)Marshal.ReadByte(buffer, i * 8));
            return values;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    Vector3 PreviewCenter { get { return crate.Position + new Vector3(0, 0, 1.05f); } }

    void PreviewFailed(string reason)
    {
        previewDeadline = 0;
        ClearPreviewObject();
        Notify(reason);
    }

    void UpdatePreview()
    {
        if (!previewAsset.HasValue && !packModel.HasValue) return;
        if (previewDeadline != 0)
        {
            if (packModel.HasValue ? packModel.Value.IsLoaded :
                previewAsset.Value.IsLoaded && previewParts.TrueForAll(hash => componentModels[hash].IsLoaded))
            {
                previewDeadline = 0;
                ApplyPreview();
            }
            else if (Game.GameTime >= previewDeadline)
            {
                PreviewFailed(previewAsset.HasValue && previewAsset.Value.IsLoaded ?
                    "Component load timed out." : "Preview load timed out.");
            }
        }
        if (preview != null && preview.Exists())
            preview.Heading = (Game.GameTime * 0.025f) % 360f;
    }

    void ApplyPreview()
    {
        // gunclub_shop 100/102/158: camo uses the base model. Recreate model-changing
        // finishes so a gun_root model is never detached from a live display weapon.
        bool camo = Selected.IsMk2 || Selected.Hash == WeaponHash.HeavyRifle;
        var finish = camo ? 0 : previewParts.Find(rootParts.Contains);
        bool changeModel = !camo && finish != fittedParts.Find(rootParts.Contains);
        if (preview == null || !preview.Exists() || changeModel)
        {
            Vector3 pos = PreviewCenter;
            Prop next;
            if (packModel.HasValue)
                next = Prop.CreateNoOffset(packModel.Value, pos, false);
            else
            {
                int model = finish == 0 ? 0 : componentModels[finish].Hash;
                int handle = Function.Call<int>(Hash.CREATE_WEAPON_OBJECT,
                    (uint)Selected.Hash, 0, pos.X, pos.Y, pos.Z, true, 1f, model, false, false);
                next = handle == 0 ? null : Entity.FromHandle(handle) as Prop;
            }
            if (next == null || !next.Exists()) { PreviewFailed("Could not create display object."); return; }
            if (preview != null && preview.Exists())
            {
                next.Heading = preview.Heading;
                preview.Delete();
            }
            preview = next;
            fittedParts.Clear();
            preview.IsCollisionEnabled = false;
            preview.IsPositionFrozen = true;
            if (camera == null || !camera.Exists()) StartPreviewCamera();
        }
        else
        {
            foreach (var part in fittedParts.Except(previewParts))
                Function.Call(Hash.REMOVE_WEAPON_COMPONENT_FROM_WEAPON_OBJECT, preview.Handle, (uint)part);
        }
        if (packModel.HasValue) return;
        foreach (var part in previewParts.Except(fittedParts))
        {
            if (part == finish && Function.Call<bool>(Hash.HAS_WEAPON_GOT_WEAPON_COMPONENT, preview.Handle, (uint)part))
                continue;
            Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_WEAPON_OBJECT, preview.Handle, (uint)part);
        }
        fittedParts.Clear();
        fittedParts.AddRange(previewParts);
        Function.Call(Hash.SET_WEAPON_OBJECT_TINT_INDEX, preview.Handle, previewTint);
        if (previewCamo != 0 && previewColour >= 0)
        {
            Function.Call(Hash.SET_WEAPON_OBJECT_COMPONENT_TINT_INDEX, preview.Handle, previewCamo, previewColour);
            if (previewSlide != 0 && previewParts.Contains((WeaponComponentHash)previewSlide))
                Function.Call(Hash.SET_WEAPON_OBJECT_COMPONENT_TINT_INDEX, preview.Handle, previewSlide, previewColour);
        }
        preview.PositionNoOffset = PreviewCenter;
    }

    void StartPreviewCamera()
    {
        if (!Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_RENDERING)) return;
        // Look from the aisle across the crate, just as the player approached it.
        Vector3 center = PreviewCenter;
        Vector3 aisle = customer.Position - center;
        aisle.Z = 0;
        if (aisle.Length() < 0.1f) aisle = -crate.ForwardVector;
        aisle.Normalize();
        Vector3 right = new Vector3(-aisle.Y, aisle.X, 0);
        Vector3 lens = center + aisle * 0.95f + new Vector3(0, 0, 0.22f);
        camera = Camera.Create("DEFAULT_SCRIPTED_CAMERA", lens, Vector3.Zero, 52f, true);
        if (camera == null || !camera.Exists()) { camera = null; return; }
        camera.PointAt(center - right * 0.30f);
        restoreCustomer = customer.IsVisible;
        if (restoreCustomer) customer.IsVisible = false;
        ScriptCameraDirector.StartRendering();
    }

    void ClearPreviewObject()
    {
        if (preview != null && preview.Exists()) preview.Delete();
        preview = null;
        fittedParts.Clear();
        previewParts.Clear();
        foreach (Model model in componentModels.Values) model.MarkAsNoLongerNeeded();
        componentModels.Clear();
        rootParts.Clear();
    }

    void StopPreviewCamera()
    {
        if (restoreCustomer && customer != null && customer.Exists()) customer.IsVisible = true;
        restoreCustomer = false;
        if (camera != null && camera.Exists())
        {
            if (Function.Call<int>(Hash.GET_RENDERING_CAM) == camera.Handle) ScriptCameraDirector.StopRendering(false);
            camera.Delete();
        }
        camera = null;
    }

    void StopPreview()
    {
        StopPreviewCamera();
        ClearPreviewObject();
        ReleasePreviewAsset();
        stats = null;
    }

    void ReleasePreviewAsset()
    {
        if (previewAsset.HasValue) previewAsset.Value.MarkAsNoLongerNeeded();
        if (packModel.HasValue) packModel.Value.MarkAsNoLongerNeeded();
        previewAsset = null;
        packModel = null;
        previewDeadline = 0;
    }

    // Normalized screen coordinates, with the panel width adjusted for ultrawide displays.
    float left, width;
    const float Line = 0.037f;
    // Pass the label directly to GTA so long localized text is not truncated by STRING.
    void DescriptionStyle(float size)
    {
        Function.Call(Hash.SET_TEXT_FONT, 0);
        Function.Call(Hash.SET_TEXT_SCALE, 0f, size);
        Function.Call(Hash.SET_TEXT_COLOUR, 225, 227, 230, 255);
        Function.Call(Hash.SET_TEXT_JUSTIFICATION, 1);
        Function.Call(Hash.SET_TEXT_WRAP, left + width * 0.03f, left + width * 0.97f);
    }

    void Draw()
    {
        float aspect = Function.Call<float>(Hash.GET_ASPECT_RATIO, false);
        width = Math.Min(0.44f, 0.52f / aspect);
        left = 0.025f + (1f - Function.Call<float>(Hash.GET_SAFE_ZONE_SIZE)) / 2;
        float y = 0.066f;
        if (Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, Banner))
            Function.Call(Hash.DRAW_SPRITE, Banner, Banner, left + width / 2, y + 0.065f,
                width, 0.13f, 0f, 255, 255, 255, 255, false, 0);
        else
        {
            Rect(left, y, width, 0.13f, 157, 22, 24, 255);
            Text("AMMU-NATION", left + width * 0.08f, y + 0.025f, 0.8f, false, false);
        }
        y += 0.13f;
        string heading = page == Page.Groups ? "Weapons" : page == Page.Weapons ? Group.Name :
            page == Page.Tints ? "Tints" : page == Page.CamoColours ? "Camo Colours" : Selected.Name;
        Row(y, heading.ToUpperInvariant(), (Index + 1) + " / " + Count, false, true);
        y += Line;
        string description = page == Page.Groups ? null : Selected.DescriptionLabel;
        float descriptionHeight = 0f;
        float textX = left + width * 0.03f;
        const float fontSize = 0.30f;
        if (description != null)
        {
            DescriptionStyle(fontSize);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_GET_NUMBER_OF_LINES_FOR_STRING, description);
            int lines = Function.Call<int>(Hash.END_TEXT_COMMAND_GET_NUMBER_OF_LINES_FOR_STRING, textX, y);
            descriptionHeight = Math.Max(1, lines) * 0.028f + 0.016f;
        }
        float fixedHeight = y + 0.003f + descriptionHeight + (stats == null ? 0 : 0.15f) + Line * 2;
        int rows = Math.Max(1, Math.Min(Rows, (int)((0.95f - fixedHeight) / Line)));
        int first = Math.Max(0, Math.Min(Index - rows / 2, Count - rows));
        for (int i = first; i < Math.Min(Count, first + rows); i++)
        {
            string name, status;
            if (page == Page.Groups)
            {
                name = categories[i].Name;
                status = categories[i].Items.Count + "  >";
            }
            else if (page == Page.Weapons)
            {
                Item item = Group.Items[i];
                name = item.Name;
                bool owned = item.Hash == WeaponHash.Parachute ? HasParachute() : customer.Weapons.HasWeapon(item.Hash);
                status = owned ? "Owned" : Cash(Price(item, item.Price));
            }
            else
            {
                name = offers[i].Name;
                status = offers[i].Status ?? Cash(offers[i].Cost);
            }
            Row(y, name, status, i == Index, false);
            y += Line;
        }
        Rect(left, y, width, 0.003f, 207, 40, 41, 255);
        y += 0.003f;
        if (description != null)
        {
            Rect(left, y, width, descriptionHeight, 12, 15, 19, 235);
            DescriptionStyle(fontSize);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, description);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, textX, y + 0.006f, 0);
            y += descriptionHeight;
        }
        if (stats != null && page != Page.Groups)
        {
            for (int i = 0; i < stats.Length; i++)
            {
                Rect(left, y, width, 0.03f, 12, 15, 19, 220);
                Text(StatNames[i], left + width * 0.03f, y, 0.295f, false, false);
                float x = left + width * 0.41f;
                Rect(x, y + 0.011f, width * 0.55f, 0.008f, 75, 78, 80, 255);
                Rect(x, y + 0.011f, width * 0.55f * stats[i] / 100, 0.008f, 238, 238, 235, 255);
                y += 0.03f;
            }
        }
        int balance;
        Row(y, message != null && Game.GameTime < until ? message : "Available funds",
            ReadStat(Stat("TOTAL_CASH"), out balance) ? Cash(balance) : "Unavailable", false, true);
        y += Line;
        Rect(left, y, width, Line, 12, 15, 19, 224);
        bool keyboard = Function.Call<bool>(Hash.IS_USING_KEYBOARD_AND_MOUSE, 0);
        Text(keyboard ? "Arrows   Browse      Enter   Select      Esc   Back" :
            "D-pad   Browse          A   Select          B   Back",
            left + width * 0.03f, y + 0.003f, 0.285f, false, false);
    }

    void Row(float y, string label, string value, bool active, bool solid)
    {
        if (active) Rect(left, y, width, Line, 245, 245, 242, 255);
        else Rect(left, y, width, Line, 12, 15, 19, solid ? 255 : 210);
        if (label.Length > 30)
        {
            string suffix = label.EndsWith(" (Online)") ? "... (Online)" : "...";
            label = label.Substring(0, 30 - suffix.Length) + suffix;
        }
        Text(label, left + width * 0.03f, y + 0.002f, label.Length > 22 ? 0.285f : 0.335f, active, false);
        Text(value, left + width * 0.97f, y + 0.002f, 0.325f, active, true);
    }

    static void Rect(float x, float y, float w, float h, int r, int g, int b, int a)
    {
        Function.Call(Hash.DRAW_RECT, x + w/2, y + h/2, w, h, r, g, b, a, false);
    }

    static void Text(string text, float x, float y, float size, bool dark, bool right)
    {
        int color = dark ? 15 : 245;
        Function.Call(Hash.SET_TEXT_FONT, 0);
        Function.Call(Hash.SET_TEXT_SCALE, 0f, size);
        Function.Call(Hash.SET_TEXT_COLOUR, color, color, color, 255);
        Function.Call(Hash.SET_TEXT_JUSTIFICATION, right ? 2 : 1);
        Function.Call(Hash.SET_TEXT_WRAP, 0f, right ? x : 1f);
        Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
        Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text);
        Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y, 0);
    }
}
