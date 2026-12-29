using System;
using BanditMilitiasRedux.Core;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.Core;
using static BanditMilitiasRedux.Core.Globals;

namespace BanditMilitiasRedux.Managers;

// BMR-FEATURE: Militia leaders have a bandit personality (persona, traits, face) and a menacing portrait pose | gate: always
internal static class LeaderPersonalityService
{
    // The persona is read through a delegate: the game makes new trait objects for every campaign.
    private sealed class Personality(Func<TraitObject> persona, string face, int mercy = 0, int calculating = 0, int valor = 0, int generosity = 0, int honor = 0)
    {
        internal readonly Func<TraitObject> Persona = persona;
        internal readonly string Face = face;
        internal readonly int Mercy = mercy;
        internal readonly int Calculating = calculating;
        internal readonly int Valor = valor;
        internal readonly int Generosity = generosity;
        internal readonly int Honor = honor;
    }

    // Levels stay at 1 or -1: on 1.5.7 traits change morale, loot and more, and level 2 doubles most of it.
    // Only add at the end: a leader's personality is picked by its place in the list. Face ids are from the game's voices.xml.
    private static readonly Personality[] Personalities =
    [
        new(() => DefaultTraits.PersonaCurt, "convo_angry", mercy: -1, calculating: -1), // brute
        new(() => DefaultTraits.PersonaIronic, "convo_evil_smile", mercy: -1, honor: -1), // cutthroat
        new(() => DefaultTraits.PersonaCurt, "convo_contemptuous", generosity: -1, honor: -1), // greedy thief
        new(() => DefaultTraits.PersonaIronic, "convo_mocking_revenge", valor: 1, calculating: -1), // daredevil
        new(() => DefaultTraits.PersonaSoftspoken, "convo_predatory", mercy: -1, calculating: 1), // cold schemer
    ];

    // Ids from SandBox conversation_animations.xml.
    private static readonly string[] MenacingPoses = ["aggressive", "aggressive2", "warrior", "hip"];

    private static readonly AccessTools.FieldRef<CharacterObject, TraitObject> PersonaFieldRef = AccessTools.FieldRefAccess<CharacterObject, TraitObject>("_persona");

    // The game saves the traits but not the persona: on load it takes the persona of the template, and bandit templates have none.
    internal static void ApplyToAll()
    {
        for (int i = 0; i < AllAliveBanditMilitiaHeroes.Count; i++)
        {
            Hero hero = AllAliveBanditMilitiaHeroes[i];
            if (hero is { IsAlive: true, CharacterObject: not null })
                Apply(hero);
        }
    }

    internal static void Apply(Hero hero)
    {
        Personality personality = PersonalityOf(hero);
        PersonaFieldRef(hero.CharacterObject) = personality.Persona();
        // Traits already set, also by another mod or a cheat, are kept.
        if (HasTraits(hero))
            return;

        hero.SetTraitLevel(DefaultTraits.Mercy, personality.Mercy);
        hero.SetTraitLevel(DefaultTraits.Calculating, personality.Calculating);
        hero.SetTraitLevel(DefaultTraits.Valor, personality.Valor);
        hero.SetTraitLevel(DefaultTraits.Generosity, personality.Generosity);
        hero.SetTraitLevel(DefaultTraits.Honor, personality.Honor);
    }

    internal static string GetFace(Hero hero) => PersonalityOf(hero).Face;

    internal static string GetPortraitPose(Hero hero) => MenacingPoses[hero.RandomInt(MenacingPoses.Length)];

    // A captured leader and one who likes the player keep the game's own face.
    internal static bool IsHostileInConversation(Hero hero)
        => !hero.IsPrisoner
           && Campaign.Current.CurrentConversationContext != ConversationContext.CapturedLord
           && hero.GetRelationWithPlayer() <= 0;

    // Picked by the hero's saved random value, so it never changes.
    private static Personality PersonalityOf(Hero hero) => Personalities[hero.RandomInt(Personalities.Length)];

    private static bool HasTraits(Hero hero)
        => hero.GetTraitLevel(DefaultTraits.Mercy) != 0
           || hero.GetTraitLevel(DefaultTraits.Calculating) != 0
           || hero.GetTraitLevel(DefaultTraits.Valor) != 0
           || hero.GetTraitLevel(DefaultTraits.Generosity) != 0
           || hero.GetTraitLevel(DefaultTraits.Honor) != 0;
}
