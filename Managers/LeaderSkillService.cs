using System;
using System.Collections.Generic;
using BanditMilitiasRedux.Core;
using BanditMilitiasRedux.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace BanditMilitiasRedux.Managers;

// BMR-FEATURE: New militia leaders start with skills that fit their weapons, in one of three ranks (common, veteran, feared) | gate: always
internal static class LeaderSkillService
{
    internal const string RankTag = "BMR-LEADER-RANK";

    // Call once for a new leader, after he has his weapons. Skills are only raised, never lowered.
    internal static void GiveStartingSkills(Hero hero)
    {
        int rank = RollRank();
        // Both Riding and Athletics: a leader gets his horse later, or never.
        List<SkillObject> mainSkills =
        [
            .. HeroProgressionManager.GetWeaponSkillsStrongestFirst(hero),
            DefaultSkills.Athletics, DefaultSkills.Riding, DefaultSkills.Leadership, DefaultSkills.Tactics, DefaultSkills.Roguery,
        ];

        foreach (SkillObject skill in mainSkills)
        {
            int rolled = MBRandom.RandomInt(Balance.LeaderRankSkillMin[rank], Balance.LeaderRankSkillMax[rank] + 1);
            hero.SetSkillValue(skill, Math.Max(hero.GetSkillValue(skill), rolled));
        }

        // Same call as for every new hero of the game: level, attributes, focus points and perks follow from the skills.
        hero.HeroDeveloper.InitializeHeroDeveloper();
        // The new perks can raise the maximum health.
        if (hero.HitPoints < hero.MaxHitPoints)
            hero.HitPoints = hero.MaxHitPoints;

        if (BmrLog.IsDebugEnabled)
            BmrLog.Debug($"{RankTag}: {hero.Name} ({hero.StringId}) rank {rank}, level {hero.Level}, culture {hero.Culture?.StringId}, clan {hero.Clan?.StringId}, skills {Describe(hero, mainSkills)}");
    }

    private static int RollRank()
    {
        int roll = MBRandom.RandomInt(Balance.FullPercent);
        for (int rank = 0; rank < Balance.LeaderRankChances.Length; rank++)
        {
            roll -= Balance.LeaderRankChances[rank];
            if (roll < 0)
                return rank;
        }
        return 0;
    }

    private static string Describe(Hero hero, List<SkillObject> skills)
    {
        List<string> parts = [];
        foreach (SkillObject skill in skills)
            parts.Add($"{skill.StringId}={hero.GetSkillValue(skill)}");
        return string.Join(" ", parts);
    }
}
