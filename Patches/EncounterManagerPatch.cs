using BanditMilitiasRedux.Core;
using BanditMilitiasRedux.Managers;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;

namespace BanditMilitiasRedux.Patches;

// BMR-FEATURE: Bandit parties that meet merge into a Bandit Militia | gate: setting:MergeableSize | Prefix: replaces the vanilla encounter with a merge
[HarmonyPatch(typeof(EncounterManager), "StartPartyEncounter")]
internal class EncounterManagerPatch
{
    internal static bool Prefix(PartyBase attackerParty, PartyBase defenderParty)
    {
        MobileParty? attacker = attackerParty?.MobileParty;
        MobileParty? defender = defenderParty?.MobileParty;
        if (attacker is null || defender is null)
            return true;

        if (!BanditMilitiaManager.CanMobilePartiesMerge(attacker, defender))
            return true;

        // A defeated militia does not merge, and vanilla would start a battle between two friendly bandit clans.
        if (attacker.IsWaitingForRemoval() || defender.IsWaitingForRemoval())
            return false;

        if (BanditMilitiaManager.IfEngagedByThePlayer(attacker, defender))
            return true;

        BanditMilitiaManager.TryMergeBanditParties(attacker, defender);
        return false;
    }
}

// BMR-FEATURE: A defeated militia starts no new raid before it is removed | gate: always | Prefix: vanilla sends a raider beaten by the villagers back to the village and starts the next raid in the same frame
[HarmonyPatch(typeof(EncounterManager), nameof(EncounterManager.StartSettlementEncounter))]
internal class EncounterManagerStartSettlementEncounterPatch
{
    internal static bool Prefix(MobileParty attackerParty) => attackerParty?.IsWaitingForRemoval() != true;
}
