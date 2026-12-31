using BanditMilitiasRedux.Data;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;

namespace BanditMilitiasRedux.Core;

// Canonical checks for what belongs to this mod.
internal static class Extensions
{
    private static readonly AccessTools.FieldRef<MobileParty, bool> IsCurrentlyUsedByAQuest =
        AccessTools.FieldRefAccess<MobileParty, bool>("_isCurrentlyUsedByAQuest");

    internal static bool IsUsedByAQuest(this MobileParty mobileParty) => IsCurrentlyUsedByAQuest(mobileParty);

    // A militia ordered to raid keeps RaidSettlement as its default behavior for the whole march.
    internal static bool IsTooBusyToMerge(this MobileParty mobileParty) =>
        mobileParty.DefaultBehavior is AiBehavior.RaidSettlement
        || mobileParty.ShortTermBehavior is AiBehavior.FleeToPoint or AiBehavior.RaidSettlement;

    // In a battle the roster must stay as it is.
    internal static bool IsTooBusyToGrowOrSplit(this MobileParty mobileParty) =>
        mobileParty.MapEvent is not null
        || mobileParty.TargetParty is not null
        || mobileParty.ShortTermTargetParty is not null
        || mobileParty.ShortTermBehavior is AiBehavior.EngageParty
            or AiBehavior.FleeToPoint
            or AiBehavior.RaidSettlement;

    // Merging or splitting removes the old party, and vanilla frees the player when his captor party is removed.
    internal static bool IsHoldingPlayerPrisoner(this MobileParty mobileParty) =>
        Hero.MainHero?.PartyBelongedToAsPrisoner == mobileParty.Party;

    // Defeated, but still on the map until Helper.DrainDeferredTrashParties removes it. Hot path: the list is nearly always empty.
    internal static bool IsWaitingForRemoval(this MobileParty mobileParty) =>
        Globals.DeferredTrashParties.Count > 0 && Globals.DeferredTrashParties.Contains(mobileParty);

    // What is left of a defeated militia: no leader and no troops, only heroes. It can never grow or merge again. No normal militia
    // looks like this: a leaderless one that still fights on has troops. The captor of the player stays until he is free.
    internal static bool IsRemnantOfDefeatedMilitia(this MobileParty mobileParty) =>
        mobileParty.IsBanditMilitiaParty()
        && mobileParty.LeaderHero is null
        && mobileParty.MemberRoster.TotalRegulars == 0
        && !mobileParty.IsHoldingPlayerPrisoner();

    // Killed in a battle that is not cleaned up yet: IsAlive stays true until vanilla's MapEventSide.HandleMapEventEnd.
    internal static bool IsKilledInBattle(this Hero hero) =>
        hero is { IsAlive: true, DeathMark: KillCharacterAction.KillCharacterActionDetail.DiedInBattle };

    internal static bool IsBanditMilitiaParty(this MobileParty mobileParty) => mobileParty?.PartyComponent is BanditMilitiaPartyComponent;
    internal static bool IsBanditMilitiaHero(this Hero hero) => Globals.AllAliveBanditMilitiaHeroes.Contains(hero);
    internal static bool IsBanditMilitiaCharacterObject(this CharacterObject characterObject) => characterObject?.HeroObject?.IsBanditMilitiaHero() == true;

    internal static BanditMilitiaPartyComponent? GetBanditMilitiaParty(this MobileParty mobileParty)
        => mobileParty.PartyComponent as BanditMilitiaPartyComponent;
}
