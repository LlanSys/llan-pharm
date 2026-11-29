using LP.Domain.Features.IAM.Menus.Entities;
using LP.Domain.Features.ControlPlane.Modules.Entities;
using LP.Application.Features.IAM.Menus.Mappings;
using LP.SharedKernel.Features.IAM.Menus.Dtos;
namespace LP.Application.Features.IAM.Menus;
public sealed record ResolvedNavigationItem(MenuItem Menu, ModuleCatalogueEntry? Definition, bool Available, bool IsOverride, int OverrideVersion)
{
    public MenuResponse ToResponse() => Menu.ToMenuResponse() with { CatalogueKey = Definition?.Key, IsOverride = IsOverride, DefinitionVersion = Definition?.Version ?? 0, OverrideVersion = OverrideVersion };
}
