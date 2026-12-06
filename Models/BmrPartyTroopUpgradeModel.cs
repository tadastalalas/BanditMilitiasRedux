using BanditMilitiasRedux.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace BanditMilitiasRedux.Models;

// BMR-FEATURE: Militias may always upgrade troops | gate: always | Wrapper: wraps the active PartyTroopUpgradeModel (Default, War Sails or another mod's); militias always may, everyone else gets BaseModel's answer
internal class BmrPartyTroopUpgradeModel : PartyTroopUpgradeModel
{
    // Model override path: plain checks only.
    public override bool CanPartyUpgradeTroopToTarget(PartyBase party, CharacterObject character, CharacterObject target)
        => (party is not null && party.MobileParty.IsBanditMilitiaParty() && party.IsMobile)
           || BaseModel.CanPartyUpgradeTroopToTarget(party, character, target);

    public override bool IsTroopUpgradeable(PartyBase party, CharacterObject character)
        => BaseModel.IsTroopUpgradeable(party, character);

    public override bool DoesPartyHaveRequiredItemsForUpgrade(PartyBase party, CharacterObject upgradeTarget)
        => BaseModel.DoesPartyHaveRequiredItemsForUpgrade(party, upgradeTarget);

    public override bool DoesPartyHaveRequiredPerksForUpgrade(PartyBase party, CharacterObject character, CharacterObject upgradeTarget, out PerkObject requiredPerk)
        => BaseModel.DoesPartyHaveRequiredPerksForUpgrade(party, character, upgradeTarget, out requiredPerk);

    public override ExplainedNumber GetGoldCostForUpgrade(PartyBase party, CharacterObject characterObject, CharacterObject upgradeTarget)
        => BaseModel.GetGoldCostForUpgrade(party, characterObject, upgradeTarget);

    public override int GetXpCostForUpgrade(PartyBase party, CharacterObject characterObject, CharacterObject upgradeTarget)
        => BaseModel.GetXpCostForUpgrade(party, characterObject, upgradeTarget);

    public override int GetSkillXpFromUpgradingTroops(PartyBase party, CharacterObject troop, int numberOfTroops)
        => BaseModel.GetSkillXpFromUpgradingTroops(party, troop, numberOfTroops);

    public override float GetUpgradeChanceForTroopUpgrade(PartyBase party, CharacterObject troop, int upgradeTargetIndex)
        => BaseModel.GetUpgradeChanceForTroopUpgrade(party, troop, upgradeTargetIndex);
}
