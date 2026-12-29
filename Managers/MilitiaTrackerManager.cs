using System;
using System.Reflection;
using BanditMilitiasRedux.Core;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

namespace BanditMilitiasRedux.Managers;

// BMR-FEATURE: Militia map markers (tracker banners) | gate: setting:ShowMilitiaMarkers
internal static class MilitiaTrackerManager
{
    // Internal in the game: adds or removes the tracker of a party.
    private static readonly MethodInfo? RefreshMethod = AccessTools.Method(typeof(MapTrackerManager), "Refresh", [typeof(ITrackableCampaignObject)]);

    private static readonly Action<MapTrackerManager, ITrackableCampaignObject>? RefreshTracker =
        RefreshMethod is null ? null : AccessTools.MethodDelegate<Action<MapTrackerManager, ITrackableCampaignObject>>(RefreshMethod);

    internal static void Refresh(MobileParty? party)
    {
        MapTrackerManager? manager = Campaign.Current?.MapTrackerManager;
        if (manager is null || party is not { IsActive: true } || RefreshTracker is null)
            return;

        RefreshTracker(manager, party);
    }

    internal static bool ShouldTrack(MobileParty party) =>
        ModSettings.ShowMilitiaMarkers && party.IsBanditMilitiaParty() && party.MemberRoster.TotalManCount >= ModSettings.TrackedSizeMinimum;
}
