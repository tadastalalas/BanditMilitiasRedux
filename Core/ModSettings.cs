using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using BanditMilitiasRedux.Data;
using BanditMilitiasRedux.Diagnostics;

namespace BanditMilitiasRedux.Core;

// The only place mod code reads settings from. MCM loaded -> MCM. MCM not loaded -> ModConfiguration.xml.
internal static class ModSettings
{
    private static ModConfiguration _xml = new();
    private static XmlSerializer? _serializer;
    private static McmBridge? _mcm;
    private static bool _randomBannersForcedOff;

    // Raised when the player changes a setting in MCM (never in XML mode: the file is read once per campaign start).
    internal static event Action? Changed;

    #region Spawning & Formation
    internal static int HeroPoolCap => _mcm != null ? _mcm.HeroPoolCap() : _xml.SpawningAndFormation.HeroPoolCap;
    internal static int MergeableSize => _mcm != null ? _mcm.MergeableSize() : _xml.SpawningAndFormation.MergeableSize;
    internal static int MinPartySize => MergeableSize * Balance.MinPartySizeMergeMultiplier;
    internal static int RandomSplitChance => _mcm != null ? _mcm.RandomSplitChance() : _xml.SpawningAndFormation.RandomSplitChance;
    #endregion

    #region Training & Growth
    internal static bool CanTrain => _mcm != null ? _mcm.CanTrain() : _xml.TrainingAndGrowth.CanTrain;
    internal static bool UseBanditOnlyTroopTrees => _mcm != null ? _mcm.UseBanditOnlyTroopTrees() : _xml.TrainingAndGrowth.UseBanditOnlyTroopTrees;
    internal static int DailyTrainingChance => _mcm != null ? _mcm.DailyTrainingChance() : _xml.TrainingAndGrowth.DailyTrainingChance;
    // Index into Balance.DifficultyXpValues / TrainingIterationsByXpGift (= MCM dropdown index).
    internal static int XpGiftIndex => ValidIndex(_mcm != null ? _mcm.XpGiftIndex() : (int)_xml.TrainingAndGrowth.XpGift, Balance.DifficultyXpValues.Length, (int)ModConfiguration.XpGiftDefault);
    internal static int UpgradeUnitsPercent => _mcm != null ? _mcm.UpgradeUnitsPercent() : _xml.TrainingAndGrowth.UpgradeUnitsPercent;
    internal static int MaxTrainingTier => _mcm != null ? _mcm.MaxTrainingTier() : _xml.TrainingAndGrowth.MaxTrainingTier;
    internal static int GrowthChance => _mcm != null ? _mcm.GrowthChance() : _xml.TrainingAndGrowth.GrowthChance;
    internal static int GrowthPercent => _mcm != null ? _mcm.GrowthPercent() : _xml.TrainingAndGrowth.GrowthPercent;
    // Multiplies every skill XP vanilla gives to militia heroes (and the level XP that comes with it).
    internal static float HeroXpMultiplier => _mcm != null ? _mcm.HeroXpMultiplier() : _xml.TrainingAndGrowth.HeroXpMultiplier;
    // Base skill XP a militia leader gets per won battle, before the enemy-strength factor.
    internal static int HeroXpPerWin => _mcm != null ? _mcm.HeroXpPerWin() : _xml.TrainingAndGrowth.HeroXpPerWin;
    #endregion

    #region Power & Balance
    internal static int GlobalPowerPercent => _mcm != null ? _mcm.GlobalPowerPercent() : _xml.PowerAndBalance.GlobalPowerPercent;
    // Index into Balance.GoldValues (= MCM dropdown index).
    internal static int GoldRewardIndex => ValidIndex(_mcm != null ? _mcm.GoldRewardIndex() : (int)_xml.PowerAndBalance.GoldReward, Balance.GoldValues.Length, (int)ModConfiguration.GoldRewardDefault);
    #endregion

    #region Behavior & AI
    internal static int MaxStrongerTargetPercent => _mcm != null ? _mcm.MaxStrongerTargetPercent() : _xml.BehaviorAndAi.MaxStrongerTargetPercent;
    internal static int MaxWeakerTargetPercent => _mcm != null ? _mcm.MaxWeakerTargetPercent() : _xml.BehaviorAndAi.MaxWeakerTargetPercent;
    internal static bool IgnoreVillagersCaravans => _mcm != null ? _mcm.IgnoreVillagersCaravans() : _xml.BehaviorAndAi.IgnoreVillagersCaravans;
    internal static int ExecutionHonorXp => _mcm != null ? _mcm.ExecutionHonorXp() : _xml.BehaviorAndAi.ExecutionHonorXp;
    internal static bool AllowPillaging => _mcm != null ? _mcm.AllowPillaging() : _xml.BehaviorAndAi.AllowPillaging;
    internal static float PillagingChance => _mcm != null ? _mcm.PillagingChance() : _xml.BehaviorAndAi.PillagingChance;
    internal static int RaidCapPercent => _mcm != null ? _mcm.RaidCapPercent() : _xml.BehaviorAndAi.RaidCapPercent;
    #endregion

    #region Appearance & Customization
    internal static string BanditMilitiaString => _mcm != null ? _mcm.BanditMilitiaString() : XmlTextOrDefault(_xml.AppearanceAndCustomization.BanditMilitiaString, Texts.BanditMilitiaDefaultName.ToString());
    internal static string LeaderlessBanditMilitiaString => _mcm != null ? _mcm.LeaderlessBanditMilitiaString() : XmlTextOrDefault(_xml.AppearanceAndCustomization.LeaderlessBanditMilitiaString, Texts.LeaderlessBanditMilitiaDefaultName.ToString());
    internal static bool RandomBanners => _mcm != null ? _mcm.RandomBanners() : !_randomBannersForcedOff && _xml.AppearanceAndCustomization.RandomBanners;
    internal static int FemaleSpawnChance => _mcm != null ? _mcm.FemaleSpawnChance() : _xml.AppearanceAndCustomization.FemaleSpawnChance;
    internal static bool CheckVoiceGender => _mcm != null ? _mcm.CheckVoiceGender() : _xml.AppearanceAndCustomization.CheckVoiceGender;
    #endregion

    #region UI & Notifications
    internal static bool ShowRaids => _mcm != null ? _mcm.ShowRaids() : _xml.UiAndNotifications.ShowRaids;
    internal static bool SkipConversations => _mcm != null ? _mcm.SkipConversations() : _xml.UiAndNotifications.SkipConversations;
    internal static bool RemovePrisonerMessages => _mcm != null ? _mcm.RemovePrisonerMessages() : _xml.UiAndNotifications.RemovePrisonerMessages;
    internal static bool ShowMilitiaMarkers => _mcm != null ? _mcm.ShowMilitiaMarkers() : _xml.UiAndNotifications.ShowMilitiaMarkers;
    internal static int TrackedSizeMinimum => _mcm != null ? _mcm.TrackedSizeMinimum() : _xml.UiAndNotifications.TrackedSizeMinimum;
    #endregion

    #region Advanced
    internal static int CooldownHours => _mcm != null ? _mcm.CooldownHours() : _xml.Advanced.CooldownHours;
    internal static int MaxItemValue => _mcm != null ? _mcm.MaxItemValue() : _xml.Advanced.MaxItemValue;
    internal static bool IgnoreSizePenalty => _mcm != null ? _mcm.IgnoreSizePenalty() : _xml.Advanced.IgnoreSizePenalty;
    #endregion

    #region Technical settings
    internal static bool LoggingEnabled => _mcm != null ? _mcm.LoggingEnabled() : _xml.TechnicalSettings.LoggingEnabled;
    #endregion

    // Where the values come from: MCM, else ModConfiguration.xml (shown by bmr.settings).
    internal static bool UsesMcm => _mcm != null;

    private static XmlSerializer Serializer => _serializer ??= new XmlSerializer(typeof(ModConfiguration));

    // Called on every game start.
    internal static void Reload()
    {
        _mcm = null;
        _xml = new ModConfiguration();

        if (McmBridge.Current is { } mcm)
        {
            if (mcm.HasSettings())
            {
                _mcm = mcm;
                mcm.SubscribeToChanges(RaiseChanged);
                return;
            }

            BmrLog.Warn("MCM is loaded but returned no settings for this mod. Using " + ModInfo.ConfigurationFileName + " instead.");
        }

        _xml = LoadFromFile();
    }

    // Main menu: puts the MCM dropdown items into the game language. MCM only.
    internal static void LocalizeMcmDropdowns()
    {
        McmBridge.Current?.LocalizeDropdowns();
    }

    // Unique random banners clash with Calradia Expanded Kingdoms when this mod loads after it.
    internal static void ForceRandomBannersOff()
    {
        _randomBannersForcedOff = true;
        McmBridge.Current?.ForceRandomBannersOff();
    }

    private static string XmlTextOrDefault(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value!;

    // A dropdown index outside its table (a broken saved value) falls back to the default.
    private static int ValidIndex(int index, int count, int fallback) => index >= 0 && index < count ? index : fallback;

    private static void RaiseChanged() => Changed?.Invoke();

    #region ModConfiguration.xml
    private static ModConfiguration LoadFromFile()
    {
        string path = Path.Combine(ModInfo.ModuleRoot, ModInfo.ConfigurationFileName);
        ModConfiguration configuration = new();

        if (!File.Exists(path))
        {
            BmrLog.Warn(ModInfo.ConfigurationFileName + " was missing. Created it with the default settings.");
            TryWrite(path, configuration);
            return configuration;
        }

        try
        {
            configuration = Read(path);
            if (!HasEverySetting(path, configuration))
            {
                BmrLog.Warn(ModInfo.ConfigurationFileName + " had missing settings. Added them with their default values.");
                TryWrite(path, configuration);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or XmlException)
        {
            BmrLog.Warn(ModInfo.ConfigurationFileName + " was broken and was replaced with the default settings. Reason: " + (ex.InnerException?.Message ?? ex.Message));
            configuration = new ModConfiguration();
            TryWrite(path, configuration);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BmrLog.Warn(ModInfo.ConfigurationFileName + " could not be opened. Using the default settings. Reason: " + ex.Message);
            configuration = new ModConfiguration();
        }

        // Out-of-range values are corrected in memory only; the file keeps what the player typed.
        configuration.Clamp();
        return configuration;
    }

    private static ModConfiguration Read(string path)
    {
        using FileStream stream = File.OpenRead(path);
        return Serializer.Deserialize(stream) as ModConfiguration ?? new ModConfiguration();
    }

    private static void TryWrite(string path, ModConfiguration configuration)
    {
        try
        {
            XmlWriterSettings writerSettings = new() { Indent = true, Encoding = Encoding.UTF8 };
            using XmlWriter writer = XmlWriter.Create(path, writerSettings);
            Serializer.Serialize(writer, configuration, NoNamespaces());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BmrLog.Warn(ModInfo.ConfigurationFileName + " could not be written. The settings are kept in memory for this session. Reason: " + ex.Message);
        }
    }

    private static bool HasEverySetting(string path, ModConfiguration configuration)
    {
        XDocument complete = new();
        using (XmlWriter writer = complete.CreateWriter())
        {
            Serializer.Serialize(writer, configuration, NoNamespaces());
        }

        XElement? fileRoot = XDocument.Load(path).Root;
        return fileRoot != null && complete.Root != null && ContainsEveryElement(fileRoot, complete.Root);
    }

    private static bool ContainsEveryElement(XElement actual, XElement expected)
    {
        foreach (XElement expectedChild in expected.Elements())
        {
            XElement? actualChild = actual.Element(expectedChild.Name);
            if (actualChild == null || !ContainsEveryElement(actualChild, expectedChild)) return false;
        }

        return true;
    }

    private static XmlSerializerNamespaces NoNamespaces()
    {
        XmlSerializerNamespaces namespaces = new();
        namespaces.Add(string.Empty, string.Empty);
        return namespaces;
    }
    #endregion
}
