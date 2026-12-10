using ArtGallery.Domain.Common;

namespace ArtGallery.Domain.Entities;

public class Tag : BaseEntity, ISoftDeletable
{
    public string Name { get; set; } = string.Empty;

    public virtual ICollection<PaintingTag> Paintings { get; set; } = new List<PaintingTag>();
}
