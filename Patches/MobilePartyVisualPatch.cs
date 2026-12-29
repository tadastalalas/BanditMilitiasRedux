using BanditMilitiasRedux.Core;
using BanditMilitiasRedux.Diagnostics;
using HarmonyLib;
using SandBox.View.Map.Visuals;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace BanditMilitiasRedux.Patches;

// BMR-FEATURE: Diagnostics, logs party icons whose mount has no monster | gate: setting:LoggingEnabled | Prefix: must read the character before vanilla builds the mount visual
[HarmonyPatch(typeof(MobilePartyVisual), "AddCharacterToPartyIcon")]
internal class MobilePartyVisualAddCharacterToPartyIconPatch
{
    internal static void Prefix(PartyBase party, CharacterObject characterObject)
    {
        if (!BmrLog.IsDebugEnabled || characterObject is null || !characterObject.HasMount())
            return;

        EquipmentElement mount = characterObject.Equipment[EquipmentIndex.Horse];
        if (mount.Item?.HorseComponent?.Monster is not null)
            return;

        BmrLog.Debug("BMR-MOUNT-NULLCHECK: " +
            $"party={party?.Name} char={characterObject.StringId} isHero={characterObject.IsHero} " +
            $"hero={characterObject.HeroObject?.Name} isOurs={characterObject.IsBanditMilitiaCharacterObject()} " +
            $"mountItem={mount.Item?.StringId ?? "null"}");
    }
}
