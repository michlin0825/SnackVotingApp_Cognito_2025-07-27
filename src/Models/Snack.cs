using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SnackVoting.Models
{
    public class Snack
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }
        
        [Required]
        [StringLength(100)]
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        [StringLength(500)]
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
        
        [Required]
        [StringLength(200)]
        [JsonPropertyName("imageUrl")]
        public string ImageUrl { get; set; } = string.Empty;
        
        [JsonPropertyName("voteCount")]
        public int VoteCount { get; set; } = 0;
    }
}
