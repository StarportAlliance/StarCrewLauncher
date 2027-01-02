using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace StarCrewLauncher.Features.Instances;

internal sealed partial class InstanceTagTemplateSelector : DataTemplateSelector
{
    public DataTemplate? VersionTemplate { get; set; }

    public DataTemplate? IssueTemplate { get; set; }

    public DataTemplate? CustomTemplate { get; set; }

    protected override DataTemplate SelectTemplateCore(object item) => ResolveTemplate(item);

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) =>
        ResolveTemplate(item);

    private DataTemplate ResolveTemplate(object item)
    {
        InstanceTagKind kind = item is InstanceTagItem tag ? tag.Kind : InstanceTagKind.Custom;
        DataTemplate? template = kind switch
        {
            InstanceTagKind.Version => VersionTemplate,
            InstanceTagKind.Issue => IssueTemplate,
            _ => CustomTemplate,
        };
        return template
            ?? throw new InvalidOperationException("Tag DataTemplate is not configured.");
    }
}
