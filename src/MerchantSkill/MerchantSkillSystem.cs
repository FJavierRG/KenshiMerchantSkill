using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Items;
using Meitou.Simulation.Trading;

namespace MerchantSkill;

internal sealed class MerchantSkillSystem : ITickSystem, IWorldReady, ITradePriceFilter, ITradeObserver, IItemCreatedObserver, IStateHashed
{
    readonly MerchantSkillSettings _settings;
    readonly ModSkill _skill;
    readonly Action<string>? _debug;
    double _gameHours;
    double _lastCleanupHour = double.NegativeInfinity;
    long _preBonusPrice;
    string _preBonusRecord = "";
    int _preBonusUnits;
    bool _preBonusSell;
    bool _pricedLocked;
    bool _pricedPureTrade;
    TradeTag _pricedTag;

    public MerchantSkillSystem(MerchantSkillSettings settings, ModSkill skill, Action<string>? debug)
    {
        _settings = settings;
        _skill = skill;
        _debug = debug;
        TradeTagPatches.System = this;
        MerchantSkillRuntime.Bind(this);
    }

    public MerchantSkillSettings Settings => _settings;
    public ModSkill Skill => _skill;
    public double GameHours => _gameHours;

    World? _world;

    public bool IsTradeRecord(string record) => _world is { } world && TradeGoods.IsTradeRecord(world, record);

    public void Ready(World world, bool fromSave)
    {
        _world = world;
        _gameHours = world.GameHours;
        TownIdentity.RememberNames(world);
        MerchantSkillRuntime.ClearUnitSells();
        if (TownIdentity.PopulationOf(world)?.Db is { } data)
            TradeGear.Remember(data);
        TradeGear.RememberWorn(world);
        CleanupLoaded(world, force: true);
    }

    public void SlowWorld(World world)
    {
        _world = world;
        _gameHours = world.GameHours;
        TownIdentity.RememberNames(world);
        TradeGear.RememberWorn(world);
        GrantTravel(world);
        CleanupLoaded(world, force: false);
    }

    public long Price(World world, in TradeDeal deal, long price)
    {
        _gameHours = world.GameHours;
        TradeDealContext.ObservePrice(world, deal);
        _preBonusPrice = price;
        _preBonusRecord = deal.Record;
        _preBonusUnits = deal.Units;
        _preBonusSell = deal.Sell;
        _pricedLocked = false;
        _pricedPureTrade = false;
        _pricedTag = default;

        if (deal.Item is { } priced)
        {
            _pricedTag = TradeTags.Read(priced, world.GameHours);
            _pricedLocked = _pricedTag.LockActive(world.GameHours);
            int holder = TradeGoods.HolderFaction(world, deal.Customer, CharacterId.None, deal.Sell, deal.ShopSquad);
            _pricedPureTrade = TradeGoods.IsPureTrade(world, priced, holder);
        }

        if (deal.Sell && deal.Units == 1 && deal.Item is { } unit && _pricedPureTrade)
            RememberUnitSell(world, unit, price);

        if (!deal.Sell)
            return PinnedRepurchase(world, deal, price);

        if (deal.Item is null) return price;
        if (!_pricedPureTrade) return price;
        if (!TryCustomer(world, deal.Customer, out var cold) || !cold.IsPlayer || cold.Stats is null) return price;

        var town = TownIdentity.FromShopSquad(world, deal.ShopSquad);
        long paid = price;
        if (!TradeExperience.IsAnimal(cold)
            && TradePricing.CanReceiveBonus(_pricedTag, town, world.GameHours, MerchantSkillSettings.CraftedBonus))
        {
            float stored = TradePricing.LevelOf(_skill, cold.Stats);
            float gear = TradeGear.Applied(TradeGear.Worn(cold, TownIdentity.PopulationOf(world)?.Db), _settings.GearModifiers);
            float level = TradePricing.EffectiveLevel(_skill, cold.Stats, gear);
            paid = TradePricing.ApplySellBonus(price, level, MerchantSkillSettings.BonusPerLevel);
            Debug($"Sell lv {stored:0.##} x{gear:0.##} = {level:0.##}");
        }

        if (deal.Sell && deal.Units > 0 && TradeDealContext.Current is { } frame)
            frame.SoldUnitPrice = Math.Max(0, paid / deal.Units);

        return paid;
    }

    long PinnedRepurchase(World world, in TradeDeal deal, long price)
    {
        if (deal.Item is null || !_pricedPureTrade || !_pricedLocked || !_pricedTag.HasSoldPrice)
            return price;
        if (!TryCustomer(world, deal.Customer, out var cold) || !cold.IsPlayer)
            return price;
        return TradePricing.PinnedBuyPrice(price, _pricedTag.SoldUnitPrice, deal.Units);
    }

    public void Traded(World world, in TradeSale sale)
    {
        _gameHours = world.GameHours;
        if (sale.Buyback || sale.Units <= 0 || !sale.Delivered) return;
        if (!TradeExperience.IsPlayerTrade(sale)) return;

        var who = TradeExperience.TraderCharacter(sale);
        if (!TryCustomer(world, who, out var cold) || !TradeExperience.CanGain(cold) || cold.Stats is not { } stats) return;

        if (!TradeExperience.CountsAsSale(sale)) return;

        bool pureTrade = TradeDealContext.Current?.SourcePureTrade
            ?? (_preBonusRecord == sale.Record && _pricedPureTrade);
        if (!pureTrade) return;

        var tag = TradeDealContext.Current?.SourceTag ?? _pricedTag;
        var town = TownIdentity.FromTrader(world, sale.Buyer.Character);
        if (!TradePricing.CanReceiveBonus(tag, town, world.GameHours, MerchantSkillSettings.CraftedBonus))
        {
            Debug($"XP skipped for {sale.Record} x{sale.Units}");
            return;
        }

        long cats = sale.Price;
        float stored = TradePricing.LevelOf(_skill, stats);
        float gear = TradeGear.Applied(TradeGear.Worn(cold, TownIdentity.PopulationOf(world)?.Db), _settings.GearModifiers);
        float effective = TradePricing.EffectiveLevel(_skill, stats, gear);
        if (_preBonusSell && _preBonusRecord == sale.Record && _preBonusUnits == sale.Units)
            cats = _preBonusPrice;
        else
            cats = TradeExperience.PreBonusValue(sale.Price, true, effective, MerchantSkillSettings.BonusPerLevel);

        float level = stored;
        float raceXp = TradeRaceBonus.XpMultiplier(cold.Race);
        float amount = TradeExperience.GrantSale(_skill, stats, cats, sale.Units, MerchantSkillSettings.ExperienceMultiplier, raceXp,
            _settings.LowerSaleXpMargin, _settings.UpperSaleXpMargin);
        Debug($"XP {amount:0.###} for {sale.Record} x{sale.Units} ({cats} cats, unit {cats / (double)sale.Units:0.##}, lv {level:0.##}, race x{raceXp:0.##})");
    }

    public float RaceBonus(CharacterId id)
    {
        if (_world is null || !TryCustomer(_world, id, out var cold)) return 0f;
        return TradeRaceBonus.Bonus(cold.Race);
    }

    public void Created(World world, in ItemCreated created)
    {
        if (created.Kind != ItemCreatedKind.Crafted) return;
        if (!TryCustomer(world, created.Character, out var cold) || !cold.IsPlayer) return;
        if (!TradeGoods.IsTradeRecord(world, created.Item.Record)) return;

        var tag = TradeTags.Read(created.Item, world.GameHours);
        if (tag.Origin == OriginKind.Purchased) return;

        string origin = TownIdentity.FromCrafter(world, created.Character);
        TradeTags.Write(created.Item, new TradeTag(TradeTag.CurrentVersion, OriginKind.Crafted, origin, 0));
        Debug($"Crafted {created.Item.Record} tagged {origin}");
    }

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(MerchantSkillSettings.BonusPerLevel);
        hasher.Add(MerchantSkillSettings.ExperienceMultiplier);
        hasher.Add(_settings.LowerSaleXpMargin);
        hasher.Add(_settings.UpperSaleXpMargin);
        hasher.Add(_settings.LockHours);
        hasher.Add(MerchantSkillSettings.LockBucketHours);
        hasher.Add(MerchantSkillSettings.CraftedBonus);
        hasher.Add(_settings.GearModifiers);
        hasher.Add(TradeTravel.DefaultXpPerHour);
    }

    public void ApplyTransferredTag(ItemInstance item)
    {
        if (!TryNextTransferredTag(item, consumeBuyback: true, out var next)) return;
        TradeTags.Write(item, next);
    }

    /// <summary>
    /// Cómo quedaría la marca del objeto si se completara el trato en curso. Sirve para decidir si puede apilarse.
    /// </summary>
    public string PreviewTransferredStackingTags(ItemInstance item)
    {
        if (!TryNextTransferredTag(item, consumeBuyback: false, out var next))
            return TradeTags.StackingTags(item.Tags);

        string preview = Meitou.Content.ItemTags.With(item.Tags, TradeTags.ModId, TradeTags.Format(next));
        return TradeTags.StackingTags(preview);
    }

    bool TryNextTransferredTag(ItemInstance item, bool consumeBuyback, out TradeTag next)
    {
        next = default;
        if (TradeDealContext.Current is not { } deal) return false;
        if (!TryCustomer(deal.World, deal.Customer, out var cold) || !cold.IsPlayer) return false;
        // Recomprar lo que vendiste no cambia el origen. Devolver lo que acabas de comprar sí es una venta.
        bool buyback = consumeBuyback
            ? TradeDealContext.ConsumeBuyback(item.Quantity)
            : deal.BuybackRemaining >= item.Quantity;
        if (buyback && !deal.Sell) return false;
        if (!TradeGoods.IsPureTrade(deal.World, item, deal.HolderFaction)) return false;

        double hours = deal.World.GameHours;
        if (consumeBuyback) TradeTags.ClearExpiredLock(item, hours);
        var current = TradeTags.Read(item, hours);
        int until = TradeTags.BucketExpiry(hours, _settings.LockHours, MerchantSkillSettings.LockBucketHours);

        next = deal.Sell
            ? TradeTransfer.AfterSell(current, deal.Town, hours, until, deal.SoldUnitPrice, MerchantSkillSettings.CraftedBonus)
            : TradeTransfer.AfterBuy(current, deal.Town, hours);
        return true;
    }

    void CleanupLoaded(World world, bool force)
    {
        double bucket = Math.Max(1.0, MerchantSkillSettings.LockBucketHours);
        if (!force && world.GameHours - _lastCleanupHour < bucket) return;
        _lastCleanupHour = world.GameHours;

        for (int slot = 0; slot < world.Characters.HighWater; slot++)
        {
            if (world.Characters.Cold(slot) is not { Inventory: { } inventory }) continue;
            CleanInventory(inventory, world.GameHours);
        }

        foreach (var squad in world.Squads.All)
        {
            if (squad.Shop is not { } shop) continue;
            CleanInventory(shop.Stock, world.GameHours);
            if (!ReferenceEquals(shop.Window, shop.Stock))
                CleanInventory(shop.Window, world.GameHours);
        }
    }

    static void CleanInventory(Inventory inventory, double hours)
    {
        foreach (var item in inventory.All())
            TradeTags.ClearExpiredLock(item, hours);
    }

    void GrantTravel(World world)
    {
        if (!_settings.GearModifiers)
            return;

        double hours = TradeTravel.HoursOfTick(world.TickSeconds);
        if (hours <= 0) return;

        var data = TownIdentity.PopulationOf(world)?.Db;
        var next = world.Characters.Next;
        for (int slot = 0; slot < world.Characters.HighWater && slot < next.Length; slot++)
        {
            var hot = next[slot];
            if (!hot.Alive || hot.Dormant) continue;
            if (world.Characters.Cold(slot) is not { } cold) continue;
            if (!TradeExperience.CanGain(cold) || cold.Stats is not { } stats) continue;
            if (cold.Medical is { Incapacitated: true }) continue;
            if (!cold.CarriedBy.IsNone) continue;
            if (!TradeTravel.IsMoving(hot.Velocity.X, hot.Velocity.Z)) continue;

            float worn = TradeGear.Applied(TradeGear.Worn(cold, data), enabled: true);
            float amount = TradeTravel.Amount(hours, worn, TradeTravel.DefaultXpPerHour, MerchantSkillSettings.ExperienceMultiplier);
            if (amount <= 0) continue;
            TradeExperience.Grant(_skill, stats, amount);
        }
    }

    static void RememberUnitSell(World world, ItemInstance item, long basePrice)
    {
        if (item.Buyback is { Session.Active: true } receipt && receipt.Sell)
        {
            MerchantSkillRuntime.ForgetUnitSell(item.Record, TradeTags.StackingTags(item.Tags), item.Level, item.Quality);
            return;
        }

        MerchantSkillRuntime.RememberUnitSell(item.Record, TradeTags.StackingTags(item.Tags), item.Level, item.Quality, basePrice, world.Tick);
    }

    static bool TryCustomer(World world, CharacterId id, out CharacterCold cold)
    {
        cold = null!;
        if (id.IsNone || !world.Characters.TryResolveNext(id, out int slot) || world.Characters.Cold(slot) is not { } found)
            return false;
        cold = found;
        return true;
    }

    void Debug(string message)
    {
        if (_settings.Debug) _debug?.Invoke(message);
    }
}
