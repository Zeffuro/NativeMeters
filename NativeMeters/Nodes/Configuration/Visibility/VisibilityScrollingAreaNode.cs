namespace NativeMeters.Nodes.Configuration.Visibility;

public sealed class VisibilityScrollingAreaNode : ConfigurationScrollingAreaNode
{
    public VisibilityScrollingAreaNode() : base(6)
    {
        ContentNode.AddNode(VisibilityConfigurationNode.Build());
    }
}
