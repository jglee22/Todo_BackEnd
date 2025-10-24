using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TodoAPI.Models
{
    public class TodoAttachment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int TodoId { get; set; }

        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string ContentType { get; set; } = string.Empty;

        [Required]
        public long FileSize { get; set; }

        [Required]
        public DateTime UploadedAt { get; set; }

        [Required]
        public int UploadedBy { get; set; }

        // Navigation properties
        [ForeignKey("TodoId")]
        public virtual Todo Todo { get; set; } = null!;

        [ForeignKey("UploadedBy")]
        public virtual User User { get; set; } = null!;
    }
}
