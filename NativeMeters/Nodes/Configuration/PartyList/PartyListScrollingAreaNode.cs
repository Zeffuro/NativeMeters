using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.PartyList;

public sealed class PartyListScrollingAreaNode : ConfigurationScrollingAreaNode
{
    public PartyListScrollingAreaNode() : this(PartyListMeterConfigurationNode.Build()) { }

    private PartyListScrollingAreaNode(PartyListMeterConfigurationNode party)
        : base(3, heading: Loc.Get("PartyListMeter"), localReset: party.ResetPartyListSettings)
    {
        ContentNode.AddNode(party);
    }
}
