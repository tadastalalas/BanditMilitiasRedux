using BanditMilitiasRedux.Core;
using BanditMilitiasRedux.Managers;
using HarmonyLib;
using Helpers;
using TaleWorlds.CampaignSystem;

namespace BanditMilitiasRedux.Patches;

// BMR-FEATURE: Menacing pose of militia leaders in portraits (encyclopedia) | gate: always | Postfix: vanilla has a menacing pose for gang leaders only
[HarmonyPatch(typeof(CharacterHelper), nameof(CharacterHelper.GetNonconversationPose))]
internal class CharacterHelperGetNonconversationPosePatch
{
    private static void Postfix(CharacterObject character, ref string __result)
    {
        if (character.IsBanditMilitiaCharacterObject())
            __result = LeaderPersonalityService.GetPortraitPose(character.HeroObject);
    }
}

// BMR-FEATURE: Hostile face of militia leaders in portraits (encyclopedia) | gate: always | Postfix: vanilla has a hostile face for gang leaders only
[HarmonyPatch(typeof(CharacterHelper), nameof(CharacterHelper.GetNonconversationFacialIdle))]
internal class CharacterHelperGetNonconversationFacialIdlePatch
{
    private static void Postfix(CharacterObject character, ref string __result)
    {
        if (character.IsBanditMilitiaCharacterObject())
            __result = LeaderPersonalityService.GetFace(character.HeroObject);
    }
}

// BMR-FEATURE: Hostile face of militia leaders in conversations | gate: always | Postfix: vanilla gives them a bored or thoughtful face
[HarmonyPatch(typeof(CharacterHelper), nameof(CharacterHelper.GetDefaultFaceIdle))]
internal class CharacterHelperGetDefaultFaceIdlePatch
{
    private static void Postfix(CharacterObject character, ref string __result)
    {
        if (character.IsBanditMilitiaCharacterObject() && LeaderPersonalityService.IsHostileInConversation(character.HeroObject))
            __result = LeaderPersonalityService.GetFace(character.HeroObject);
    }
}
