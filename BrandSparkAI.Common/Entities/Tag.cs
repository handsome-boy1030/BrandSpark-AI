using System.ComponentModel.DataAnnotations;

public class Tag
{
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.UtcNow;

    public virtual ICollection<DocumentTag> DocumentTags { get; set; } = new List<DocumentTag>();
}