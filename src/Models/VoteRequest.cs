using System.Text.Json.Serialization;

namespace SnackVoting.Models
{
    public class VoteRequest
    {
        [JsonPropertyName("snackId")]
        public int SnackId { get; set; }
        
        [JsonPropertyName("userId")]
        public string UserId { get; set; } = string.Empty;
    }

    public class UserVote
    {
        [JsonPropertyName("userId")]
        public string UserId { get; set; } = string.Empty;
        
        [JsonPropertyName("snackId")]
        public int SnackId { get; set; }
        
        [JsonPropertyName("timestamp")]
        public string Timestamp { get; set; } = string.Empty;
    }
}
