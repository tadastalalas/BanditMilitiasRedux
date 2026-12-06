using BanditMilitiasRedux.Core;
using HarmonyLib;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;

namespace BanditMilitiasRedux.Patches;

// BMR-FEATURE: A militia keeps its leader when he has no fighting skill at 100 | gate: always | Prefix: vanilla drops a non-combatant leader and calls a free clan hero to replace him, which left militias leaderless and heroes both waiting and in a party
[HarmonyPatch(typeof(TeleportationCampaignBehavior), "DailyTickParty")]
internal class TeleportationCampaignBehaviorPatch
{
    // Daily tick path: plain checks only.
    internal static bool Prefix(MobileParty mobileParty) => mobileParty?.IsBanditMilitiaParty() != true;
}
