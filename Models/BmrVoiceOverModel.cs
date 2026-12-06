using System;
using System.Collections.Generic;
using BanditMilitiasRedux.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace BanditMilitiasRedux.Models;

// BMR-FEATURE: Militia leaders use bandit voice lines; female leaders keep female lines | gate: setting:CheckVoiceGender | Wrapper: wraps the active VoiceOverModel (Default, Story Mode, War Sails or another mod's); replaces BaseModel's path for militia leaders
internal class BmrVoiceOverModel : VoiceOverModel
{
    private const string FemaleVoiceMarker = "_female";
    private const string FallbackVoiceCulture = "looters";
    private const string PlatformToken = "$PLATFORM";
    private const string PlatformName = "PC";
    private const string SoundExtension = ".ogg";

    private static readonly List<string> Candidates = [];
    private static readonly char[] PathSeparators = ['\\', '/'];

    public override string GetSoundPathForCharacter(CharacterObject character, VoiceObject voiceObject)
    {
        string result = BaseModel.GetSoundPathForCharacter(character, voiceObject);
        if (character is null || voiceObject?.VoicePaths is null || !character.IsBanditMilitiaCharacterObject())
            return result;

        // No vanilla female bandit lines exist; keep the gender guard until we ship our own.
        if (character.IsFemale)
            return ModSettings.CheckVoiceGender && result?.Contains(FemaleVoiceMarker) != true ? "" : result;

        string? culture = character.HeroObject?.Clan?.Culture?.StringId;
        Candidates.Clear();
        if (culture is not null)
            AddBanditVoiceMatches(voiceObject.VoicePaths, culture, Candidates);
        if (Candidates.Count == 0 && culture != FallbackVoiceCulture)
            AddBanditVoiceMatches(voiceObject.VoicePaths, FallbackVoiceCulture, Candidates);
        if (Candidates.Count == 0)
            return result;

        string path = Candidates[character.HeroObject?.RandomInt(Candidates.Count) ?? 0].Replace(PlatformToken, PlatformName);
        return path.EndsWith(SoundExtension, StringComparison.OrdinalIgnoreCase) ? path : path + SoundExtension;
    }

    public override string GetAccentClass(CultureObject culture, bool isHighClass)
        => BaseModel.GetAccentClass(culture, isHighClass);

    // Legacy bandit lines: "{culture}_NN_token", e.g. "looters_01_greeting".
    private static void AddBanditVoiceMatches(MBReadOnlyList<string> paths, string culture, List<string> result)
    {
        string prefix = culture + "_";
        for (int i = 0; i < paths.Count; i++)
        {
            string path = paths[i];
            int start = path.LastIndexOfAny(PathSeparators) + 1;
            if (string.Compare(path, start, prefix, 0, prefix.Length, StringComparison.OrdinalIgnoreCase) != 0)
                continue;
            int p = start + prefix.Length;
            if (p + 3 > path.Length || !char.IsDigit(path[p]) || !char.IsDigit(path[p + 1]) || path[p + 2] != '_')
                continue;
            result.Add(path);
        }
    }
}
