using System;
using System.IO;
using System.Reflection;
using BanditMilitiasRedux.Data;
using BanditMilitiasRedux.Diagnostics;
using TaleWorlds.ModuleManager;

namespace BanditMilitiasRedux.Core;

// The way to the settings in Mod Configuration Menu (MCM), which is optional.
// No type of this DLL may be built on an MCM type (base class, field, property, signature): the game reads all types of it at launch and stops
// when MCM is not installed. MCMSettings is therefore in BanditMilitiasRedux.MCM.dll (folder Mcm), which is loaded only when MCM is active.
internal abstract class McmBridge
{
    private const string McmModuleId = "Bannerlord.MBOptionScreen";
    private const string SettingsDllName = ModInfo.ModuleId + ".MCM.dll";
    private const string ReaderTypeName = "BanditMilitiasRedux.Mcm.McmSettingsReader";

    // null = MCM is not there, ModConfiguration.xml is used.
    internal static McmBridge? Current { get; private set; }

    // False when MCM knows no settings of this mod.
    internal abstract bool HasSettings();

    // Runs the action after every change in MCM. Safe to call again with the same action.
    internal abstract void SubscribeToChanges(Action onChanged);

    // Puts the dropdown items into the game language.
    internal abstract void LocalizeDropdowns();

    // Switches the player's setting off, not only the value.
    internal abstract void ForceRandomBannersOff();

    internal abstract int HeroPoolCap();

    internal abstract int MergeableSize();

    internal abstract int RandomSplitChance();

    internal abstract bool CanTrain();

    internal abstract bool UseBanditOnlyTroopTrees();

    internal abstract int DailyTrainingChance();

    internal abstract int XpGiftIndex();

    internal abstract int UpgradeUnitsPercent();

    internal abstract int MaxTrainingTier();

    internal abstract int GrowthChance();

    internal abstract int GrowthPercent();

    internal abstract float HeroXpMultiplier();

    internal abstract int HeroXpPerWin();

    internal abstract int GlobalPowerPercent();

    internal abstract int GoldRewardIndex();

    internal abstract int MaxStrongerTargetPercent();

    internal abstract int MaxWeakerTargetPercent();

    internal abstract bool IgnoreVillagersCaravans();

    internal abstract int ExecutionHonorXp();

    internal abstract bool AllowPillaging();

    internal abstract float PillagingChance();

    internal abstract int RaidCapPercent();

    internal abstract string BanditMilitiaString();

    internal abstract string LeaderlessBanditMilitiaString();

    internal abstract bool RandomBanners();

    internal abstract int FemaleSpawnChance();

    internal abstract bool CheckVoiceGender();

    internal abstract bool ShowRaids();

    internal abstract bool SkipConversations();

    internal abstract bool RemovePrisonerMessages();

    internal abstract bool ShowMilitiaMarkers();

    internal abstract int TrackedSizeMinimum();

    internal abstract int CooldownHours();

    internal abstract int MaxItemValue();

    internal abstract bool IgnoreSizePenalty();

    internal abstract bool LoggingEnabled();

    // Called in SubModule.OnSubModuleLoad: MCM looks for settings classes only once, right before the main menu.
    internal static void Load()
    {
        if (Current != null || !ModuleHelper.IsModuleActive(McmModuleId)) return;

        try
        {
            string folder = Path.GetDirectoryName(typeof(McmBridge).Assembly.Location) ?? string.Empty;
            Type reader = Assembly.LoadFrom(Path.Combine(folder, SettingsDllName)).GetType(ReaderTypeName, throwOnError: true)!;
            Current = (McmBridge)Activator.CreateInstance(reader, nonPublic: true)!;
        }
        catch (Exception ex)
        {
            BmrLog.Warn(SettingsDllName + " could not be loaded. Using " + ModInfo.ConfigurationFileName + " instead. Reason: " + ex.GetType().Name + ": " + ex.Message);
        }
    }
}
