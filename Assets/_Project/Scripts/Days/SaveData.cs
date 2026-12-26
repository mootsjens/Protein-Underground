using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Days
{
    /// <summary>Everything the host saves at the end of a day (JSON through JsonUtility).</summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>
        /// 2: decrees and muscle (milestone 7). 3: reputation, Big Ron's loan and upgrades (0.1.8). 4: hired runners and the wage tin (0.1.9).
        /// 5: the bench shelf (0.1.10). 6: the crates are gone (0.1.12): crate wrappers in older saves become store-bought packaging.
        /// 7: Ron's Plan (0.1.13); an older save with any reputation has the first four steps done.
        /// 8: furniture poses (0.1.16); an older save has none, so everything stands where the scene puts it.
        /// 9: the lock-up (0.1.17): an older save with progress owns the garage, with everything where it stood in it
        /// (<see cref="Base.HideoutRules.Migrate"/>).
        /// 12: homemade powder (0.1.23): the crew's brand and the grade of each tub; older saves have neither.
        /// 13: more recipes at the blender (0.1.24): which ones the crew has made; older saves have made none.
        /// 14: special orders and daily demand (0.1.25): accepted special orders, and the seed the day's trends are drawn from;
        /// older saves have no special orders, the first one can come straight away, and they draw a new seed.
        /// 15: the crew's own prices on Flexlist (0.1.26); older saves have none, so everything is at the normal price.
        /// 16: Pump Dust (0.1.27): the dose in each stack and how hooked each customer is; older saves have neither.
        /// 17: more additives (0.1.28): which one is in each stack, and when each place to find them fills up again; in older saves
        /// there are none and every place is full.
        /// 18: raids (0.1.30): the Ministry's case, the next raid day, what Nigel has been paid, the loose floorboards and the dirty blender;
        /// older saves start with none of it.
        /// 19: crew posters: which billboards the crew pasted over and when the painters come; older saves have none up.
        /// 20: steroids: how far the crew is into the old book's story (the lab itself is an upgrade like any other).
        /// Version 21 adds the crew's relationship and recent encounters with each buyer.
        /// 22: autosave (mid-day saves): where each player stood, whether they left mid-search or mid-chase, and every accepted order
        /// (not only special ones) with its Pump Dust and peptides. Older saves have no positions, so everyone wakes at their spawn.
        /// 23: why the Ministry enacted each active decree (in the same order as ActiveDecrees); older saves get a quiet reason.
        /// 24: the last day each active decree is in force (0: until pushed out), for decrees with a set length.
        /// 25: snitch boxes and block wardens: tips waiting in boxes, smashed boxes, and paid-off wardens.
        /// 26: fighting back: how far the crew got with forcing out each active decree, and the town's resistance.
        /// Older saves still load: missing values start fresh, and a version 2 save gets the loan with a few days to pay.
        /// </summary>
        // Version 27 makes starter equipment optional flat-pack purchases.
        // Version 28: gym members train once a day, and the next wellness inspection.
        // Version 29: dealers, with their customers, bag and cash. Older saves have none.
        // Version 30: the Cashless Wellness Act. Clean NutriPay money beside the dirty cash, and the laundrette's machines.
        // Version 31: reporting a crew member: the host's switch, each player's last tip and until when they're watched, and who
        // wrote a waiting tip. In older saves it's switched on and nobody has snitched.
        // Version 32: the Cashless Wellness Act reached main after version 31. Any save older than 32 may have no clean money
        // (all its cash is dirty) and empty laundrette machines; both load as zero, so nothing needs converting.
        // Version 33: snitching needs a photo. Tips say what their photo shows and hold the picture, and each player keeps the
        // photos on their phone. Tips in older saves have no picture and still count.
        // Version 34: eggs in the henhouse and the ducks' nest: the first day each has eggs again. In older saves both are full.
        // Version 35: the Evidence Room: whether the job is on, what's on its shelves, crates at home, and what the law has taken from
        // the crew. Older saves have none of it, so Ron's first text about it is still to come.
        // Version 36: the Harbour: whether the tunnel is open, when the night boat comes, and which crates came off it and what is still
        // owed for them. Older saves have none; a crew that is already Distributor finds the tunnel open.
        // Version 37: the Sewers: whether the crew knows about them, which grates are open (a bit each) and the day the strainer was last
        // emptied. Older saves have none; a crew that is already Hustler gets Ron's text right after loading.
        // Version 38: the Ministry Quarter: whether its gate is open, tonight's locks and key, when each job there can be done again, and the
        // crew's message on the screens. Older saves have none; a crew that is already Liberator finds the gate open.
        // Version 39: Main Street: the eggs, money and inspector at Dot's Diner, the day of the crew's last ration and what the queue has
        // told today. Older saves have none; Dot introduces herself.
        // Version 40: the delivery at the ration depot: when it comes, its crates, the shutter and the clerk. Older saves have none; the first
        // one is planned two days after loading.
        // Version 41: muscle grows overnight. The stage (it was only Toned or not) and today's training and protein. Older saves keep
        // their muscle and start with neither.
        // Version 42: every rank has a job besides its reputation: which ones are finished, a bit per rank. Older saves keep the rank their
        // reputation had earned (<see cref="Progress.RankJobRules.Migrate"/>).
        // Version 43: Protein Liberation Day: the food on the long table, the notice and its noon, and whether the crew has told the town the
        // truth on the air. Older saves have an empty table; the truth counts if it was the last thing they said there.
        public const int CurrentVersion = 43;

        public int Version = CurrentVersion;
        public string SavedAtUtc = string.Empty;
        public double Time;
        public int Cash;
        /// <summary>Version 30: clean NutriPay money. Older saves have none.</summary>
        public int CleanCash;
        /// <summary>Version 30: the laundrette's machines, and how much went through them today.</summary>
        public List<Economy.LaundryLoad> LaundryLoads = new List<Economy.LaundryLoad>();
        public int LaundryDay;
        public int LaundryWashedToday;
        /// <summary>Version 39 (<see cref="Economy.DinerDirector"/>).</summary>
        public Economy.DinerState Diner;
        /// <summary>Version 39 (<see cref="Sales.RationDirector"/>): the day of the last ration, and a bit for each kind of tip heard on a day.</summary>
        public int RationDay;
        public int GossipDay;
        public int GossipHeard;
        /// <summary>Version 34: the first day each nest has eggs again (<see cref="Economy.NestRules"/>).</summary>
        public List<int> NestReady = new List<int>();
        /// <summary>Version 35: the Evidence Room job (<see cref="Heist.HeistDirector"/>).</summary>
        public Heist.HeistSave EvidenceRoom = new Heist.HeistSave();
        public float DistrictHeat;
        public List<PlayerSave> Players = new List<PlayerSave>();
        public List<StackSave> Fridge = new List<StackSave>();
        public List<CustomerSave> Customers = new List<CustomerSave>();
        public List<Sales.NpcMemory> Memories = new List<Sales.NpcMemory>();
        public List<Sales.BuyerGrowth> BuyerGrowth = new List<Sales.BuyerGrowth>();
        public List<int> VendorTrust = new List<int>();
        /// <summary>Unused since 0.1.3 (covers are backpack items now); kept so older saves still load.</summary>
        public List<int> CoverStock = new List<int>();
        public List<float> CoverFlags = new List<float>();

        // The regime (version 2).
        public List<string> ActiveDecrees = new List<string>();
        /// <summary>Version 23: the official reason for each active decree, in the same order.</summary>
        public List<string> DecreeReasons = new List<string>();
        /// <summary>Version 24: the last day each active decree is in force, in the same order (0: no end).</summary>
        public List<int> DecreeEndDays = new List<int>();
        /// <summary>Version 25: tips not yet collected by the Ministry.</summary>
        public List<Sales.SnitchTip> SnitchTips = new List<Sales.SnitchTip>();
        /// <summary>Version 31: whether crew members can report each other (the host's switch).</summary>
        public bool FriendsCanSnitch = true;
        /// <summary>Version 31: each player's last tip about a friend, and until when officers watch them.</summary>
        public List<Sales.CrewSnitchRecord> CrewSnitching = new List<Sales.CrewSnitchRecord>();
        /// <summary>Version 33: photos players took of each other and haven't posted yet.</summary>
        public List<Sales.CrewPhoto> CrewPhotos = new List<Sales.CrewPhoto>();
        /// <summary>Version 25: when each smashed snitch box comes back (game time; 0 = up).</summary>
        public List<double> SnitchBoxesDownUntil = new List<double>();
        /// <summary>Version 25: block wardens who have been paid to look away, and until when.</summary>
        public List<WardenBribeSave> WardenBribes = new List<WardenBribeSave>();
        /// <summary>Version 26: repeal progress for each active decree, in the same order as ActiveDecrees.</summary>
        public List<int> DecreeRepealProgress = new List<int>();
        /// <summary>Version 26: resistance points (repeals, posters, smashed boxes): the regime's grip loosens as they grow.</summary>
        public int Resistance;
        public string LastDecree = string.Empty;
        public Regime.TeamActivity Activity = new Regime.TeamActivity();
        public int ArrestsToday;
        public int ArrestsYesterday;
        // Crew posters (version 19): a bit per billboard the crew has pasted over, and when the painters come for each.
        public int CrewPosters;
        public List<double> PosterPaintAt = new List<double>();

        // Progress (version 3).
        public int Reputation;
        /// <summary>Version 43 (<see cref="World.LiberationDirector"/>).</summary>
        public World.LiberationSave Liberation = new World.LiberationSave();
        /// <summary>Version 42 (<see cref="Progress.RankJobRules"/>).</summary>
        public int RankJobs;
        public bool MapleHeightsUnlocked;
        public bool CrownParkUnlocked;
        /// <summary>Version 36.</summary>
        public bool HarbourUnlocked;
        /// <summary>Version 38 (<see cref="World.MinistryDirector"/>).</summary>
        public bool MinistryUnlocked;
        public World.MinistrySave Ministry = new World.MinistrySave();
        /// <summary>Version 37 (<see cref="World.SewerDirector"/>).</summary>
        public bool SewersKnown;
        public int SewerGrates;
        public int StrainerDay;
        public int LoanOwed;
        public int LoanDueDay;
        public bool LoanPaidOff;
        /// <summary>Whether the crew has met Big Ron for the loan (0.1.18, version 10; older saves always had it).</summary>
        public bool LoanTaken;
        /// <summary>The products on Flexlist, a bit per catalog index (0.1.19, version 11; older saves list everything).</summary>
        public int ListedProducts;
        public int LoanMissed;
        public int Upgrades;
        /// <summary>Where the crew's statue stands (<see cref="Progress.StatueSpots"/>). Older saves have none, and 0 is Willow Green, where it
        /// stood in them.</summary>
        public int StatueSpot;
        public int OpenDoors;
        public int PermitUsedDay;
        public bool DmitriTexted;
        /// <summary>Version 20: <see cref="Progress.SteroidStep"/> as a number.</summary>
        public int SteroidStep;

        // Runners (version 4).
        public List<RunnerSave> Runners = new List<RunnerSave>();
        public int WageTin;
        public bool RunnersPackedOnly = true;
        public long RunnerOffers;
        /// <summary>Version 43: the most people who have worked for the crew at once.</summary>
        public int MostRunners;
        /// <summary>Version 29: who has offered to deal, a bit per customer.</summary>
        public long DealerOffers;

        // Bench shelf (0.1.10, version 5): the empty packaging stored under the garage workbench. Older saves have none,
        // so it starts empty.
        public List<StackSave> BenchShelf = new List<StackSave>();

        // Ron's Plan (0.1.13, version 7): PlanStep flags the crew has done.
        public int PlanSteps;

        // Furniture (0.1.16, version 8): where the crew has moved each piece. Pieces not listed stand where the scene puts them.
        public List<FurnitureSave> Furniture = new List<FurnitureSave>();

        // Homemade powder (0.1.23, version 12).
        public string PowderBrand = string.Empty;
        public int PowderFlavour;
        public int PowderTubsMade;

        // More blender recipes (0.1.24, version 13): a flag per recipe the crew has made at least once (bit 0 is powder).
        public int RecipesMade;

        // Daily demand (0.1.25, version 14): the day's trend is drawn from the day and this, so a reloaded day keeps its trend.
        public int DemandSeed;

        // Special orders (0.1.25, version 14): the accepted ones, and when the next may come. Since version 22 this holds every
        // accepted order still open, so a mid-day save keeps ordinary ones too.
        public List<SpecialOrderSave> SpecialOrders = new List<SpecialOrderSave>();
        public double NextSpecialOrderAt;

        // The crew's own prices on Flexlist (0.1.26, version 15): per catalog index, 0 for the normal price.
        public List<int> ListPrices = new List<int>();

        // Additives to find (0.1.28, version 17): per place, the first day there is something again.
        public List<int> FindReady = new List<int>();

        // Raids (0.1.30, version 18).
        public float RaidCase;
        public int NextRaidDay;
        /// <summary>Version 28: the day the Ministry may next inspect a gym (0: not planned yet).</summary>
        public int NextGymInspection;
        public int NigelPaid;
        public List<StashSave> Stashes = new List<StashSave>();
        public bool BlenderDirty;
    }

    /// <summary>What's under a loose floorboard, and how many raids it has come through.</summary>
    [Serializable]
    public class WardenBribeSave
    {
        public int Citizen;
        public double Until;
    }

    [Serializable]
    public class StashSave
    {
        public int Survived;
        public List<StackSave> Slots = new List<StackSave>();
    }

    /// <summary>An accepted special order, still to be delivered.</summary>
    [Serializable]
    public class SpecialOrderSave
    {
        public int Customer;
        public int Product;
        public int Quantity;
        public int Price;
        public int Bonus;
        public int Spot;
        public int Dust;
        public int Peptides;
        public int PeptidePrice;
        public double CreatedAt;
        public double WindowStart;
        public double WindowEnd;

        public static SpecialOrderSave From(in Sales.Order o) => new SpecialOrderSave
        {
            Customer = o.CustomerIndex, Product = o.ProductIndex, Quantity = o.Quantity, Price = o.Price, Bonus = o.Bonus,
            Spot = o.SpotIndex, CreatedAt = o.CreatedAt, WindowStart = o.WindowStart, WindowEnd = o.WindowEnd,
            Dust = o.Dust, Peptides = o.Peptides, PeptidePrice = o.PeptidePrice,
        };

        public Sales.Order ToOrder(int id) => new Sales.Order
        {
            Id = id, CustomerIndex = Customer, ProductIndex = Product, Quantity = Quantity, Price = Price, Bonus = Bonus,
            SpotIndex = Spot, CreatedAt = CreatedAt, WindowStart = WindowStart, WindowEnd = WindowEnd,
            Dust = Dust, Peptides = Peptides, PeptidePrice = PeptidePrice,
            State = Sales.OrderState.Accepted, Countered = true,
        };
    }

    /// <summary>A moved piece of furniture (0.1.16).</summary>
    [Serializable]
    public class FurnitureSave
    {
        public int Id;
        public float MountY;
        public float X;
        public float Z;
        public float Yaw;
    }

    /// <summary>A hired runner (0.1.9): the customer who works for the crew.</summary>
    [Serializable]
    public class RunnerSave
    {
        public int Customer;
        public int UnpaidDays;
        public bool Auto = true;
        public double JailedUntil;
        public bool OffDuty;
        // Version 29: a dealer, the customers on their list (a bit each), the crew's cash they hold and what is in their bag.
        public bool Dealer;
        public long Clients;
        public int Cash;
        public List<StackSave> Stock = new List<StackSave>();
    }

    [Serializable]
    public class PlayerSave
    {
        public Vector4 Bicycle;
        public ushort Look;
        public string Name = string.Empty;
        public float Heat;
        public bool Jailed;
        public double ReleaseAt;
        public List<StackSave> Backpack = new List<StackSave>();
        // Gains (version 2).
        public float Muscle;
        public bool Toned;
        /// <summary>Version 41: the stage, and today's training and protein.</summary>
        public int MuscleStage;
        public float Trained, Protein;
        /// <summary>Hidden anger (steroids); older saves have none.</summary>
        public float Anger;
        // Version 22: where they stood at a mid-day save, or when they left. False: they wake at their spawn point.
        public bool HasPosition;
        public Vector3 Position;
        public float Yaw;
        /// <summary>Left (or the host quit) while being searched or chased: they are arrested when they come back.</summary>
        public bool FledArrest;
    }

    [Serializable]
    public class StackSave
    {
        public int Product = -1;
        public int Quantity;
        public double SpoilAt;
        public int Cover;
        public int Quality;
        public int Grade;
        public int Dust;
        public int Extra;
    }

    [Serializable]
    public class CustomerSave
    {
        public bool Known;
        public int Loyalty;
        public int Deals;
        public int ReferralsGiven;
        public int GymMembership;
        public int LastWorkout;
        public int Hook;
        public double CraveAt;
        public bool Craving;
        /// <summary>0.1.34: beats of their story told. 0 in older saves: loyal customers catch up one beat per deal.</summary>
        public int Arc;
        /// <summary>Size texts sent. 0 in older saves: a regular who is already big sends them again, one per growth check.</summary>
        public int Size;
    }

    /// <summary>Converting the game's state to and from save data (pure).</summary>
    public static class SaveRules
    {
        public static CustomerSave FromCustomer(Sales.CustomerState c) => new CustomerSave
        {
            Known = c.Known, Loyalty = c.Loyalty, Deals = c.Deals, ReferralsGiven = c.ReferralsGiven, GymMembership = c.GymMembership, LastWorkout = c.LastWorkout,
            Hook = c.Hook, CraveAt = c.CraveAt, Craving = c.Craving, Arc = c.Arc, Size = c.Size,
        };

        public static Sales.CustomerState ToCustomer(CustomerSave c) => new Sales.CustomerState
        {
            Known = c.Known, Loyalty = c.Loyalty, Deals = c.Deals, ReferralsGiven = c.ReferralsGiven, GymMembership = c.GymMembership, LastWorkout = c.LastWorkout,
            Hook = Mathf.Clamp(c.Hook, 0, Sales.DustRules.MaxHook), CraveAt = c.CraveAt, Craving = c.Craving,
            Arc = Mathf.Max(0, c.Arc), Size = Mathf.Max(0, c.Size),
        };

        public static List<StackSave> FromSlots(ItemStack[] slots)
        {
            var list = new List<StackSave>(slots.Length);
            foreach (var s in slots)
            {
                list.Add(s.IsEmpty
                    ? new StackSave()
                    : new StackSave { Product = s.ProductIndex, Quantity = s.Quantity, SpoilAt = s.SpoilAt, Cover = s.Cover, Quality = s.Quality, Grade = s.Grade, Dust = s.Dust, Extra = s.Extra });
            }
            return list;
        }

        /// <summary>Slots for a container of <paramref name="capacity"/>; extra saved slots are dropped, missing ones are empty.</summary>
        public static ItemStack[] ToSlots(List<StackSave> saved, int capacity)
        {
            var slots = InventoryRules.CreateEmpty(capacity);
            if (saved == null)
                return slots;
            for (var i = 0; i < saved.Count && i < capacity; i++)
            {
                var s = saved[i];
                if (s != null && s.Product >= 0 && s.Quantity > 0)
                    slots[i] = ItemStack.Create(s.Product, s.Quantity, s.SpoilAt, s.Cover, s.Quality, s.Grade, Sales.DustRules.CleanDose(s.Dust), Math.Max(0, s.Extra));
            }
            return slots;
        }

        /// <summary>
        /// 0.1.12: swaps product <paramref name="from"/>[i] for <paramref name="to"/>[i] in every saved stack (fridge, bench shelf,
        /// every backpack), unit for unit. Used to turn the retired crate wrappers in a version 5 or older save into their
        /// store-bought equivalents. Returns the units changed.
        /// </summary>
        public static int ReplaceProducts(SaveData data, int[] from, int[] to)
        {
            if (data == null || from == null || to == null)
                return 0;
            var changed = 0;
            void Swap(List<StackSave> stacks)
            {
                if (stacks == null)
                    return;
                foreach (var s in stacks)
                {
                    if (s == null || s.Product < 0 || s.Cover != 0)
                        continue; // packed goods keep their product: only loose packaging is swapped
                    for (var i = 0; i < from.Length && i < to.Length; i++)
                    {
                        if (from[i] >= 0 && to[i] >= 0 && s.Product == from[i])
                        {
                            s.Product = to[i];
                            changed += s.Quantity;
                            break;
                        }
                    }
                }
            }
            Swap(data.Fridge);
            Swap(data.BenchShelf);
            if (data.Players != null)
            {
                foreach (var player in data.Players)
                    Swap(player?.Backpack);
            }
            return changed;
        }

        // ================================================================ autosave (version 22)

        /// <summary>Game time (in days) of the next autosave after <paramref name="now"/>; never when the interval is 0 or less.</summary>
        public static double NextAutosave(double now, float hours) =>
            hours > 0f ? now + hours / 24.0 : double.PositiveInfinity;

        /// <summary>
        /// Whether an autosave has to wait: nobody may be searched or chased, and no raid may be on, or a reload would undo
        /// the outcome. The save is tried again a moment later.
        /// </summary>
        public static bool AutosaveBlocked(bool anyoneSearched, bool anyoneChased, bool raidOn) =>
            anyoneSearched || anyoneChased || raidOn;

        /// <summary>Puts this player's state into the save, replacing an earlier entry with the same name.</summary>
        public static void UpsertPlayer(SaveData data, PlayerSave player)
        {
            if (data == null || player == null || string.IsNullOrWhiteSpace(player.Name))
                return;
            data.Players ??= new List<PlayerSave>();
            for (var i = 0; i < data.Players.Count; i++)
            {
                var other = data.Players[i];
                if (other != null && string.Equals(other.Name?.Trim(), player.Name.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    data.Players[i] = player;
                    return;
                }
            }
            data.Players.Add(player);
        }

        /// <summary>Where a returning player should appear: their saved spot, unless there is none, they are in a cell or on
        /// their way there, or the spot is inside the jail.</summary>
        public static bool TryRestorePosition(PlayerSave saved, Bounds jail, out Vector3 position, out float yaw)
        {
            position = default;
            yaw = 0f;
            if (saved == null || !saved.HasPosition || saved.Jailed || saved.FledArrest)
                return false;
            var p = saved.Position;
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) || float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z))
                return false;
            if (jail.Contains(p + Vector3.up * 0.5f))
                return false;
            position = p;
            yaw = saved.Yaw;
            return true;
        }

        public static string ToJson(SaveData data) => JsonUtility.ToJson(data, true);

        /// <summary>Null when the text is not a save this version of the game can read.</summary>
        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                return data != null && data.Version >= 1 && data.Version <= SaveData.CurrentVersion ? data : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        /// <summary>Their muscle stage. Before version 41 only being Toned was saved; the rest follows from the muscle itself.</summary>
        public static Gains.MuscleStage StageOf(PlayerSave player) => (Gains.MuscleStage)Math.Clamp(
            Math.Max(player.MuscleStage, player.Toned ? (int)Gains.MuscleStage.Toned : 0), 0, (int)Gains.MuscleStage.Unit);

        /// <summary>The saved player with this name that has not been handed out yet (names compare case-insensitively).</summary>
        public static PlayerSave ClaimPlayer(SaveData data, string name, HashSet<string> claimed)
        {
            if (data == null || string.IsNullOrWhiteSpace(name))
                return null;
            var key = name.Trim().ToLowerInvariant();
            if (claimed.Contains(key))
                return null;
            foreach (var player in data.Players)
            {
                if (player != null && string.Equals(player.Name?.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    claimed.Add(key);
                    return player;
                }
            }
            return null;
        }
    }

    /// <summary>The single local save slot in <see cref="Application.persistentDataPath"/>.</summary>
    public static class SaveFile
    {
        public const string FileName = "protein_underground_save1.json";
        const string BackupSuffix = ".bak";

        /// <summary>Set by the main menu before hosting: the host loads this game once everything has spawned.</summary>
        public static SaveData PendingLoad { get; set; }

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool Exists => File.Exists(FilePath);

        /// <summary>How long to keep trying while the game goes on: a short hitch at most.</summary>
        public const int PlayingPatience = 200;
        /// <summary>How long to keep trying when the player leaves: there is no later.</summary>
        public const int LeavingPatience = 2000;

        public static void Write(SaveData data, int patience = PlayingPatience) => Write(data, FilePath, patience);

        /// <summary>
        /// A virus scanner or a cloud backup can hold the file for a moment, so putting the new save in place is tried again
        /// for <paramref name="patience"/> milliseconds. Throws when it still doesn't work, and then the old save is untouched.
        /// </summary>
        public static void Write(SaveData data, string path, int patience = PlayingPatience)
        {
            data.Version = SaveData.CurrentVersion;
            data.SavedAtUtc = DateTime.UtcNow.ToString("o");
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    var bytes = Encoding.UTF8.GetBytes(SaveRules.ToJson(data));
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(flushToDisk: true);
                }

                var clock = System.Diagnostics.Stopwatch.StartNew();
                for (var wait = 20; ; wait = Math.Min(wait * 2, 160))
                {
                    try
                    {
                        PutInPlace(temp, path);
                        return;
                    }
                    catch (Exception e) when ((e is IOException || e is UnauthorizedAccessException) && clock.ElapsedMilliseconds + wait <= patience)
                    {
                        System.Threading.Thread.Sleep(wait);
                    }
                }
            }
            finally
            {
                try { File.Delete(temp); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogWarning($"Could not remove the temporary save: {e.Message}");
                }
            }
        }

        static void PutInPlace(string temp, string path)
        {
            if (File.Exists(path))
            {
                // Preserve the last good backup when saving after recovery from a corrupt primary.
                var backup = SaveRules.FromJson(File.ReadAllText(path)) != null ? path + BackupSuffix : null;
                File.Replace(temp, path, backup);
            }
            else
            {
                File.Move(temp, path);
            }
        }

        public static SaveData Read() => Read(FilePath);

        public static SaveData Read(string path) => ReadFile(path) ?? ReadFile(path + BackupSuffix);

        static SaveData ReadFile(string path)
        {
            try
            {
                return File.Exists(path) ? SaveRules.FromJson(File.ReadAllText(path)) : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not read the save file: {e.Message}");
                return null;
            }
        }
    }
}
