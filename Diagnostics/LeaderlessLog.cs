using System;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using BanditMilitiasRedux.Compat;
using BanditMilitiasRedux.Core;
using BanditMilitiasRedux.Data;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using static BanditMilitiasRedux.Core.Globals;

namespace BanditMilitiasRedux.Diagnostics;

// BMR-FEATURE: Leaderless militia log: how a militia lost its leader, and militias that keep going without one | gate: setting:LoggingEnabled | Wrapper: diagnostics only, no gameplay change
// Every vanilla way to take the leader (killed, captured, left the roster, disbanded, teleported) ends in
// PartyComponent.ChangePartyLeader(null), which calls BanditMilitiaPartyComponent.OnChangePartyLeader.
// The daily and on-load checks catch what that hook cannot see: saved without a leader, or a leader who is dead,
// a prisoner or in another party while the militia still lists him.
internal static class LeaderlessLog
{
    private const string LostTag = "BMR-LEADERLESS";
    private const string RegainedTag = "BMR-LEADER-REGAINED";
    private const string StillLeaderlessTag = "BMR-LEADERLESS-ACTIVE";
    private const string StaleTag = "BMR-LEADER-STALE";

    internal const string MergeSource = "merge source";
    internal const string SplitSource = "split source";
    internal const string NewMilitiaSetup = "new militia set-up";
    internal const string DailyCheck = "daily check";
    internal const string LoadCheck = "load check";

    private const string None = "none";
    private const string Unexpected = "none (unexpected)";
    private const string BeingRemoved = "party is being removed";
    private const string ExpectedNote = " (expected: the mod rebuilds this party)";
    private const string UnknownLoss = "unknown (not seen this session: saved without a leader, or lost while logging was off)";
    private const string PathSeparator = " < ";
    private const int PathFrames = 10;

    // Called by OnChangePartyLeader only while logging is on and the leader really changes.
    internal static void LeaderChanged(MobileParty? party, Hero? oldLeader, Hero? newLeader)
    {
        if (party is null)
            return;

        LeaderIssueReported.Remove(party);
        if (newLeader is null)
            OnLeaderLost(party, oldLeader);
        else if (oldLeader is null)
            OnLeaderRegained(party, newLeader);
    }

    private static void OnLeaderLost(MobileParty party, Hero? oldLeader)
    {
        string rebuild = MilitiaRosterRebuilds.TryGetValue(party, out string role) ? role + ExpectedNote
            : party.IsActive ? Unexpected : BeingRemoved;
        string summary = $"day {Helper.DaysPlayed():0.00}, lost {HeroText(oldLeader, party)}, rebuild={rebuild}, path={ShortPath()}";

        // A removed party gets no record: OnMobilePartyDestroyed already forgot it and nothing would clear it again.
        if (party.IsActive)
            LeaderLossRecords[party] = summary;

        BmrLog.Debug($"{LostTag}: {PartyText(party)} lost its leader. {summary}\n{Environment.StackTrace}");
    }

    private static void OnLeaderRegained(MobileParty party, Hero newLeader)
    {
        string loss = LeaderLossRecords.TryGetValue(party, out string record) ? record : UnknownLoss;
        LeaderLossRecords.Remove(party);
        BmrLog.Debug($"{RegainedTag}: {PartyText(party)} has a leader again: {HeroText(newLeader, party)}. Leader loss was: {loss}\n{Environment.StackTrace}");
    }

    // Logs a militia once per problem; the next leader change or a healthy check re-arms it.
    internal static void Check(MobileParty party, string when)
    {
        if (!BmrLog.IsDebugEnabled || !party.IsActive || party.PartyComponent is not BanditMilitiaPartyComponent component)
            return;

        Hero? leader = component.Leader;
        string? problem = Problem(leader, party);
        if (problem is null)
        {
            LeaderIssueReported.Remove(party);
            return;
        }

        if (!LeaderIssueReported.Add(party))
            return;

        if (leader is null)
        {
            string loss = LeaderLossRecords.TryGetValue(party, out string record) ? record : UnknownLoss;
            BmrLog.Debug($"{StillLeaderlessTag} ({when}): {PartyText(party)} {problem}. Leader loss was: {loss}");
        }
        else
            BmrLog.Debug($"{StaleTag} ({when}): {PartyText(party)} {problem}: {HeroText(leader, party)}");
    }

    internal static void CheckAll(string when)
    {
        if (!BmrLog.IsDebugEnabled)
            return;

        var parties = MobileParty.All;
        for (int i = 0; i < parties.Count; i++)
        {
            MobileParty party = parties[i];
            if (party?.PartyComponent is BanditMilitiaPartyComponent)
                Check(party, when);
        }
    }

    // Marks a party whose roster the mod rebuilds, so its leader loss is tagged as expected. Cheap: always kept up to date.
    internal static void BeginRebuild(MobileParty party, string role) => MilitiaRosterRebuilds[party] = role;

    // A new militia is set up: its rebuild ends here.
    internal static void EndSetup(MobileParty party) => MilitiaRosterRebuilds.Remove(party);

    // A source party stays marked while its removal is deferred (battle); OnMobilePartyDestroyed forgets it.
    internal static void EndReplaced(MobileParty party)
    {
        if (!party.IsActive)
            MilitiaRosterRebuilds.Remove(party);
    }

    internal static void Forget(MobileParty party)
    {
        MilitiaRosterRebuilds.Remove(party);
        LeaderLossRecords.Remove(party);
        LeaderIssueReported.Remove(party);
    }

    private static string? Problem(Hero? leader, MobileParty party)
    {
        if (leader is null)
            return "is on the map without a leader";
        if (!leader.IsAlive)
            return "lists a dead leader";
        if (leader.IsPrisoner)
            return "lists a leader who is a prisoner";
        if (leader.PartyBelongedTo != party)
            return "lists a leader who is in another party or in none";
        if (party.MemberRoster.FindIndexOfTroop(leader.CharacterObject) < 0)
            return "lists a leader who is not in its roster";
        return null;
    }

    internal static string PartyText(MobileParty party) =>
        $"{party.Name} ({party.StringId}) active={party.IsActive}, men={party.MemberRoster.TotalManCount}, heroes={party.MemberRoster.TotalHeroes}, " +
        $"prisoners={party.PrisonRoster.TotalManCount}, inBattle={party.MapEvent is not null}, settlement={party.CurrentSettlement?.StringId ?? None}, " +
        $"pos={party.Position.ToVec2()}, behavior={party.DefaultBehavior}/{party.ShortTermBehavior}, clan={party.ActualClan?.StringId ?? None}, " +
        $"heldBySaS={SaSCompat.IsReservedBySaS(party)}, deferredTrash={DeferredTrashParties.Contains(party)}";

    private static string HeroText(Hero? hero, MobileParty party) =>
        hero is null ? None :
        $"{hero.Name} ({hero.StringId}) state={hero.HeroState}, alive={hero.IsAlive}, deathMark={hero.DeathMark}, " +
        $"party={hero.PartyBelongedTo?.StringId ?? None}, prisonerOf={hero.PartyBelongedToAsPrisoner?.Name?.ToString() ?? None}, " +
        $"inMembers={party.MemberRoster.FindIndexOfTroop(hero.CharacterObject) >= 0}, inPrisoners={party.PrisonRoster.FindIndexOfTroop(hero.CharacterObject) >= 0}";

    // The callers that led here, nearest first, without this class and the party component.
    private static string ShortPath()
    {
        StackFrame[] frames = new StackTrace(false).GetFrames() ?? [];
        StringBuilder path = new();
        int taken = 0;
        foreach (StackFrame frame in frames)
        {
            MethodBase? method = frame.GetMethod();
            if (method is null)
                continue;

            Type? type = method.DeclaringType;
            if (type == typeof(LeaderlessLog) || type == typeof(BanditMilitiaPartyComponent))
                continue;

            if (taken > 0)
                path.Append(PathSeparator);
            path.Append(type?.Name ?? None).Append('.').Append(method.Name);
            if (++taken == PathFrames)
                break;
        }
        return path.ToString();
    }
}
