using TalentFlow.Domain.Common;

namespace TalentFlow.Domain.Entities;

public class Company : BaseEntity
{
    public string Name { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? WebsiteUrl { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private Company() { } // dla EF

    public Company(string name, string slug)
    {
        Name = name;
        Slug = slug;
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateDetails(string? description, string? websiteUrl)
    {
        Description = description;
        WebsiteUrl = websiteUrl;
    }
}
