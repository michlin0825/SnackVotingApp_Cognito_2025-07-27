using System.ComponentModel.DataAnnotations;

namespace SnackVotingApp.Models
{
    public class Snack
    {
        public int Id { get; set; }
        
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;
        
        [Required]
        [StringLength(200)]
        public string ImageUrl { get; set; } = string.Empty;
        
        public int VoteCount { get; set; } = 0;
    }
}
