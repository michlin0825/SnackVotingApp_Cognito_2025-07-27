using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Microsoft.Extensions.Logging;
using SnackVoting.Models;
using System.Text.Json;

namespace SnackVoting.Services
{
    public class DynamoDbService
    {
        private readonly IAmazonDynamoDB _dynamoClient;
        private readonly ILogger<DynamoDbService> _logger;
        private readonly string _snacksTableName;
        private readonly string _userVotesTableName;

        public DynamoDbService(IAmazonDynamoDB dynamoClient, ILogger<DynamoDbService> logger)
        {
            _dynamoClient = dynamoClient;
            _logger = logger;
            _snacksTableName = Environment.GetEnvironmentVariable("SNACKS_TABLE_NAME") ?? "SnackVoting-Snacks";
            _userVotesTableName = Environment.GetEnvironmentVariable("USER_VOTES_TABLE_NAME") ?? "SnackVoting-UserVotes";
        }

        public async Task<List<Snack>> GetAllSnacksAsync()
        {
            try
            {
                var request = new ScanRequest
                {
                    TableName = _snacksTableName,
                    ProjectionExpression = "id, #name, description, imageUrl, voteCount",
                    ExpressionAttributeNames = new Dictionary<string, string>
                    {
                        { "#name", "name" }
                    }
                };

                var response = await _dynamoClient.ScanAsync(request);
                var snacks = new List<Snack>();

                foreach (var item in response.Items)
                {
                    var snack = new Snack
                    {
                        Id = int.Parse(item["id"].N),
                        Name = item["name"].S,
                        Description = item["description"].S,
                        ImageUrl = item["imageUrl"].S,
                        VoteCount = int.Parse(item["voteCount"].N)
                    };
                    snacks.Add(snack);
                }

                return snacks.OrderBy(s => s.Id).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving snacks from DynamoDB");
                throw;
            }
        }

        public async Task<Snack?> GetSnackByIdAsync(int id)
        {
            try
            {
                var request = new GetItemRequest
                {
                    TableName = _snacksTableName,
                    Key = new Dictionary<string, AttributeValue>
                    {
                        { "id", new AttributeValue { N = id.ToString() } }
                    }
                };

                var response = await _dynamoClient.GetItemAsync(request);
                
                if (!response.IsItemSet)
                    return null;

                var item = response.Item;
                return new Snack
                {
                    Id = int.Parse(item["id"].N),
                    Name = item["name"].S,
                    Description = item["description"].S,
                    ImageUrl = item["imageUrl"].S,
                    VoteCount = int.Parse(item["voteCount"].N)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving snack {SnackId} from DynamoDB", id);
                throw;
            }
        }

        public async Task<Snack> VoteForSnackAsync(int snackId, string userId)
        {
            try
            {
                // Check if user has already voted for this snack
                var hasVoted = await HasUserVotedAsync(userId, snackId);
                if (hasVoted)
                {
                    throw new InvalidOperationException("User has already voted for this snack");
                }

                // Atomic increment of vote count
                var updateRequest = new UpdateItemRequest
                {
                    TableName = _snacksTableName,
                    Key = new Dictionary<string, AttributeValue>
                    {
                        { "id", new AttributeValue { N = snackId.ToString() } }
                    },
                    UpdateExpression = "ADD voteCount :inc",
                    ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                    {
                        { ":inc", new AttributeValue { N = "1" } }
                    },
                    ReturnValues = ReturnValue.ALL_NEW
                };

                var updateResponse = await _dynamoClient.UpdateItemAsync(updateRequest);

                // Record the user's vote
                await RecordUserVoteAsync(userId, snackId);

                var item = updateResponse.Attributes;
                return new Snack
                {
                    Id = int.Parse(item["id"].N),
                    Name = item["name"].S,
                    Description = item["description"].S,
                    ImageUrl = item["imageUrl"].S,
                    VoteCount = int.Parse(item["voteCount"].N)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error voting for snack {SnackId} by user {UserId}", snackId, userId);
                throw;
            }
        }

        private async Task<bool> HasUserVotedAsync(string userId, int snackId)
        {
            try
            {
                var request = new GetItemRequest
                {
                    TableName = _userVotesTableName,
                    Key = new Dictionary<string, AttributeValue>
                    {
                        { "userId", new AttributeValue { S = userId } },
                        { "snackId", new AttributeValue { N = snackId.ToString() } }
                    }
                };

                var response = await _dynamoClient.GetItemAsync(request);
                return response.IsItemSet;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if user {UserId} voted for snack {SnackId}", userId, snackId);
                return false; // Allow vote if we can't check
            }
        }

        private async Task RecordUserVoteAsync(string userId, int snackId)
        {
            try
            {
                var request = new PutItemRequest
                {
                    TableName = _userVotesTableName,
                    Item = new Dictionary<string, AttributeValue>
                    {
                        { "userId", new AttributeValue { S = userId } },
                        { "snackId", new AttributeValue { N = snackId.ToString() } },
                        { "timestamp", new AttributeValue { S = DateTime.UtcNow.ToString("O") } }
                    }
                };

                await _dynamoClient.PutItemAsync(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error recording vote for user {UserId} and snack {SnackId}", userId, snackId);
                // Don't throw here as the vote was already counted
            }
        }

        public async Task SeedDataAsync()
        {
            try
            {
                var snacks = new[]
                {
                    new { Id = 1, Name = "Cookies", Description = "Chocolate chip cookies", ImageUrl = "cookies.jpg", VoteCount = 0 },
                    new { Id = 2, Name = "Popcorn", Description = "Movie theater snack", ImageUrl = "popcorn.jpg", VoteCount = 0 },
                    new { Id = 3, Name = "Potato Chips", Description = "Crispy comfort snack", ImageUrl = "potato_chips.jpg", VoteCount = 0 },
                    new { Id = 4, Name = "Pretzels", Description = "Twisted salted snack", ImageUrl = "pretzels.jpg", VoteCount = 0 },
                    new { Id = 5, Name = "Tortilla Chips", Description = "Perfect for dipping", ImageUrl = "tortilla_chips.jpg", VoteCount = 0 }
                };

                foreach (var snack in snacks)
                {
                    var request = new PutItemRequest
                    {
                        TableName = _snacksTableName,
                        Item = new Dictionary<string, AttributeValue>
                        {
                            { "id", new AttributeValue { N = snack.Id.ToString() } },
                            { "name", new AttributeValue { S = snack.Name } },
                            { "description", new AttributeValue { S = snack.Description } },
                            { "imageUrl", new AttributeValue { S = snack.ImageUrl } },
                            { "voteCount", new AttributeValue { N = snack.VoteCount.ToString() } }
                        },
                        ConditionExpression = "attribute_not_exists(id)" // Only insert if doesn't exist
                    };

                    try
                    {
                        await _dynamoClient.PutItemAsync(request);
                        _logger.LogInformation("Seeded snack: {SnackName}", snack.Name);
                    }
                    catch (ConditionalCheckFailedException)
                    {
                        // Item already exists, skip
                        _logger.LogInformation("Snack {SnackName} already exists, skipping", snack.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error seeding data");
                throw;
            }
        }
    }
}
