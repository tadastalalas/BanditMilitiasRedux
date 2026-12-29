using System;
using BanditMilitiasRedux.Core;
using BanditMilitiasRedux.Data;

namespace BanditMilitiasRedux.Mcm;

// Created by McmBridge.Load. Reads the live values, players change them in the middle of a game.
internal sealed class McmSettingsReader : McmBridge
{
    internal override bool HasSettings() => MCMSettings.Instance != null;

    internal override void SubscribeToChanges(Action onChanged)
    {
        MCMSettings.OnSettingsChanged -= onChanged;
        MCMSettings.OnSettingsChanged += onChanged;
    }

    internal override void ForceRandomBannersOff()
    {
        MCMSettings? settings = MCMSettings.Instance;
        if (settings is not null)
            settings.RandomBanners = false;
    }

    internal override void LocalizeDropdowns() => MCMSettings.Instance?.LocalizeDropdowns();

    internal override int HeroPoolCap() => MCMSettings.Instance?.HeroPoolCap ?? ModConfiguration.HeroPoolCapDefault;

    internal override int MergeableSize() => MCMSettings.Instance?.MergeableSize ?? ModConfiguration.MergeableSizeDefault;

    internal override int RandomSplitChance() => MCMSettings.Instance?.RandomSplitChance ?? ModConfiguration.RandomSplitChanceDefault;

    internal override bool CanTrain() => MCMSettings.Instance?.CanTrain ?? ModConfiguration.CanTrainDefault;

    internal override bool UseBanditOnlyTroopTrees() => MCMSettings.Instance?.UseBanditOnlyTroopTrees ?? ModConfiguration.UseBanditOnlyTroopTreesDefault;

    internal override int DailyTrainingChance() => MCMSettings.Instance?.DailyTrainingChance ?? ModConfiguration.DailyTrainingChanceDefault;

    internal override int XpGiftIndex() => MCMSettings.Instance?.XpGiftIndex ?? (int)ModConfiguration.XpGiftDefault;

    internal override int UpgradeUnitsPercent() => MCMSettings.Instance?.UpgradeUnitsPercent ?? ModConfiguration.UpgradeUnitsPercentDefault;

    internal override int MaxTrainingTier() => MCMSettings.Instance?.MaxTrainingTier ?? ModConfiguration.MaxTrainingTierDefault;

    internal override int GrowthChance() => MCMSettings.Instance?.GrowthChance ?? ModConfiguration.GrowthChanceDefault;

    internal override int GrowthPercent() => MCMSettings.Instance?.GrowthPercent ?? ModConfiguration.GrowthPercentDefault;

    internal override float HeroXpMultiplier() => MCMSettings.Instance?.HeroXpMultiplier ?? ModConfiguration.HeroXpMultiplierDefault;

    internal override int HeroXpPerWin() => MCMSettings.Instance?.HeroXpPerWin ?? ModConfiguration.HeroXpPerWinDefault;

    internal override int GlobalPowerPercent() => MCMSettings.Instance?.GlobalPowerPercent ?? ModConfiguration.GlobalPowerPercentDefault;

    internal override int GoldRewardIndex() => MCMSettings.Instance?.GoldRewardIndex ?? (int)ModConfiguration.GoldRewardDefault;

    internal override int MaxStrongerTargetPercent() => MCMSettings.Instance?.MaxStrongerTargetPercent ?? ModConfiguration.MaxStrongerTargetPercentDefault;

    internal override int MaxWeakerTargetPercent() => MCMSettings.Instance?.MaxWeakerTargetPercent ?? ModConfiguration.MaxWeakerTargetPercentDefault;

    internal override bool IgnoreVillagersCaravans() => MCMSettings.Instance?.IgnoreVillagersCaravans ?? ModConfiguration.IgnoreVillagersCaravansDefault;

    internal override int ExecutionHonorXp() => MCMSettings.Instance?.ExecutionHonorXp ?? ModConfiguration.ExecutionHonorXpDefault;

    internal override bool AllowPillaging() => MCMSettings.Instance?.AllowPillaging ?? ModConfiguration.AllowPillagingDefault;

    internal override float PillagingChance() => MCMSettings.Instance?.PillagingChance ?? ModConfiguration.PillagingChanceDefault;

    internal override int RaidCapPercent() => MCMSettings.Instance?.RaidCapPercent ?? ModConfiguration.RaidCapPercentDefault;

    internal override string BanditMilitiaString() => MCMSettings.Instance?.BanditMilitiaString ?? ModConfiguration.BanditMilitiaStringDefault;

    internal override string LeaderlessBanditMilitiaString() => MCMSettings.Instance?.LeaderlessBanditMilitiaString ?? ModConfiguration.LeaderlessBanditMilitiaStringDefault;

    internal override bool RandomBanners() => MCMSettings.Instance?.RandomBanners ?? ModConfiguration.RandomBannersDefault;

    internal override int FemaleSpawnChance() => MCMSettings.Instance?.FemaleSpawnChance ?? ModConfiguration.FemaleSpawnChanceDefault;

    internal override bool CheckVoiceGender() => MCMSettings.Instance?.CheckVoiceGender ?? ModConfiguration.CheckVoiceGenderDefault;

    internal override bool ShowRaids() => MCMSettings.Instance?.ShowRaids ?? ModConfiguration.ShowRaidsDefault;

    internal override bool SkipConversations() => MCMSettings.Instance?.SkipConversations ?? ModConfiguration.SkipConversationsDefault;

    internal override bool RemovePrisonerMessages() => MCMSettings.Instance?.RemovePrisonerMessages ?? ModConfiguration.RemovePrisonerMessagesDefault;

    internal override bool ShowMilitiaMarkers() => MCMSettings.Instance?.ShowMilitiaMarkers ?? ModConfiguration.ShowMilitiaMarkersDefault;

    internal override int TrackedSizeMinimum() => MCMSettings.Instance?.TrackedSizeMinimum ?? ModConfiguration.TrackedSizeMinimumDefault;

    internal override int CooldownHours() => MCMSettings.Instance?.CooldownHours ?? ModConfiguration.CooldownHoursDefault;

    internal override int MaxItemValue() => MCMSettings.Instance?.MaxItemValue ?? ModConfiguration.MaxItemValueDefault;

    internal override bool IgnoreSizePenalty() => MCMSettings.Instance?.IgnoreSizePenalty ?? ModConfiguration.IgnoreSizePenaltyDefault;

    internal override bool LoggingEnabled() => MCMSettings.Instance?.LoggingEnabled ?? ModConfiguration.LoggingEnabledDefault;
}
