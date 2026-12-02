namespace KMS.Application.Organization;

public sealed class OrganizationItem
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public Guid? ParentId { get; init; }
}

public sealed record OrganizationPage(IReadOnlyList<OrganizationItem> Items, int Page, int PageSize, int Total);
