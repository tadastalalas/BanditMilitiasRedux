using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using BanditMilitiasRedux.Behaviors;
using BanditMilitiasRedux.Core;
using BanditMilitiasRedux.Diagnostics;
using HarmonyLib;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using static BanditMilitiasRedux.Core.Globals;

namespace BanditMilitiasRedux.Managers;

// BMR-FEATURE: Militia leaders, reuse a waiting hero or create a new one (cap per clan) | gate: setting:HeroPoolCap, setting:FemaleSpawnChance
[SuppressMessage("Usage", "BHA0001:Member does not exist in Type")] // Because the constructor will be found by Harmony only at runtime.
internal static class BanditHeroCreator
{
    private static readonly AccessTools.FieldRef<Hero, HeroDeveloper> HeroDeveloperFieldRef = AccessTools.FieldRefAccess<Hero, HeroDeveloper>("_heroDeveloper");
    private static readonly AccessTools.FieldRef<Hero, bool> HasMetFieldRef = AccessTools.FieldRefAccess<Hero, bool>("_hasMet");
    private static readonly AccessTools.FieldRef<CharacterObject, bool> HiddenInEncyclopediaFieldRef = AccessTools.FieldRefAccess<CharacterObject, bool>("<HiddenInEncyclopedia>k__BackingField");
    private static readonly ConstructorInfo HeroDeveloperConstructorRef = AccessTools.Constructor(typeof(HeroDeveloper), [typeof(Hero)]);

    internal static Hero? ReuseOrCreateBanditHero(Settlement? settlement, Clan? targetClan)
    {
        // No home or no clan: no leader, the caller skips the merge.
        if (settlement is null || targetClan is null)
            return null;

        Hero? reusedBanditHero = ReusableHeroesBehavior.Instance?.TryGetReusableBanditHero(targetClan);
        if (reusedBanditHero is not null)
        {
            if (!AllAliveBanditMilitiaHeroes.Contains(reusedBanditHero))
                AllAliveBanditMilitiaHeroes.Add(reusedBanditHero);
            LeaderPersonalityService.Apply(reusedBanditHero);
            BmrCounters.HeroesReused++;
            return reusedBanditHero;
        }

        if (Helper.IsHeroCapReached(targetClan))
            return null;

        Hero? newBanditHero = CreateSpecialHeroFromATemplate(settlement, targetClan);

        if (newBanditHero is null)
            return null;

        HeroDeveloperFieldRef(newBanditHero) ??= (HeroDeveloper)HeroDeveloperConstructorRef.Invoke([newBanditHero]);
        HasMetFieldRef(newBanditHero) = false;
        GenerateBanditHeroName(newBanditHero);
        newBanditHero.ChangeState(Hero.CharacterStates.Active);
        HeroAppearanceService.RandomizeAppearance(newBanditHero);
        HiddenInEncyclopediaFieldRef(newBanditHero.CharacterObject) = false;
        newBanditHero.HiddenInEncyclopedia = false;
        NotorietyBehavior.Instance?.EnsureTracked(newBanditHero);
        EquipmentHelper.AssignHeroEquipmentFromEquipment(newBanditHero, EquipmentPool.GetRandomEquipmentSet());
        TrainBanditLeader(newBanditHero);
        LeaderSkillService.GiveStartingSkills(newBanditHero);
        LeaderPersonalityService.Apply(newBanditHero);
        AllAliveBanditMilitiaHeroes.Add(newBanditHero);
        BmrCounters.HeroesCreated++;
        return newBanditHero;
    }

    private static Hero? CreateSpecialHeroFromATemplate(Settlement bornSettlement, Clan heroClan)
    {
        CharacterObject? template = SelectWeightedTemplate(heroClan);
        if (template is null)
            return null;

        Hero hero = HeroCreator.CreateSpecialHero(template, bornSettlement, heroClan);
        // Every vanilla bandit template is male, so the gender is set on the hero. The caller makes the name and face after this.
        hero.IsFemale = PickGender();
        return hero;
    }

    // Saves from before v1.5.7.5 can hold militia heroes of age 0 (seen with the campaign option Birth & Death off).
    internal static void RepairUnderageHeroes()
    {
        int comesOfAge = Campaign.Current.Models.AgeModel.HeroComesOfAge;
        for (int i = 0; i < AllAliveBanditMilitiaHeroes.Count; i++)
        {
            Hero hero = AllAliveBanditMilitiaHeroes[i];
            if (hero is not { IsAlive: true } || hero.Age >= comesOfAge)
                continue;

            hero.SetBirthDay(HeroHelper.GetRandomBirthDayForAge(comesOfAge + MBRandom.RandomInt(Balance.RepairedLeaderAgeSpread)));
            if (BmrLog.IsDebugEnabled)
                BmrLog.Debug($"BMR-AGE-REPAIRED: {hero.Name} ({hero.StringId}) is now {(int)hero.Age}");
        }
    }

    // A template of the clan's own culture; a clan of another mod without one gets any bandit template.
    private static CharacterObject? SelectWeightedTemplate(Clan heroClan)
    {
        List<CharacterObject> templates = HeroTemplates.Where(c => c.Culture is not null && c.Culture == heroClan.Culture).ToList();
        if (templates.Count == 0)
            templates = HeroTemplates.Where(c => c.Culture is not null).ToList();
        if (templates.Count == 0)
            return null;

        int remaining = MBRandom.RandomInt(templates.Sum(TemplateWeight));
        foreach (CharacterObject template in templates)
        {
            remaining -= TemplateWeight(template);
            if (remaining < 0)
                return template;
        }
        return templates[0];
    }

    private static int TemplateWeight(CharacterObject characterObject)
    {
        int frequency = characterObject.GetTraitLevel(DefaultTraits.Frequency) * Balance.TemplateFrequencyWeightMultiplier;
        return frequency > 0 ? frequency : Balance.TemplateDefaultWeight;
    }

    private static bool PickGender() => MBRandom.RandomInt(0, Balance.FullPercent) < ModSettings.FemaleSpawnChance;

    private static void GenerateBanditHeroName(Hero newBanditHero)
    {
        for (int attempt = 0; attempt < Balance.NameGenerationMaxAttempts; attempt++)
        {
            NameGenerator.Current.GenerateHeroNameAndHeroFullName(newBanditHero, out TextObject generatedFirstName, out TextObject generatedFullName, useDeterministicValues: false);
            if (attempt < Balance.NameGenerationMaxAttempts - 1 && IsNameTaken(generatedFirstName, generatedFullName))
                continue;
            newBanditHero.SetName(generatedFullName, generatedFirstName);
            return;
        }
    }

    private static bool IsNameTaken(TextObject firstName, TextObject fullName)
    {
        string firstCandidate = firstName.ToString();
        string fullCandidate = fullName.ToString();
        if (string.IsNullOrEmpty(firstCandidate) && string.IsNullOrEmpty(fullCandidate))
            return true;

        foreach (Hero hero in AllAliveBanditMilitiaHeroes)
        {
            if (!string.IsNullOrEmpty(firstCandidate) && hero.FirstName?.ToString() == firstCandidate)
                return true;
            if (!string.IsNullOrEmpty(fullCandidate) && hero.Name?.ToString() == fullCandidate)
                return true;
        }
        return false;
    }

    private static void TrainBanditLeader(Hero newBanditHero)
    {
        newBanditHero.AddPower(MBRandom.RandomFloat * Balance.LeaderPowerVariationMax);
        if (!ModSettings.CanTrain)
            return;

        // Before the starting skills: the game then does not pick the alternative of this perk as well.
        newBanditHero.HeroDeveloper.AddPerk(DefaultPerks.Leadership.VeteransRespect);
    }
}
