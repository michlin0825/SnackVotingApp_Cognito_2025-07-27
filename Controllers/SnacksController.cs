using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SnackVotingApp.Data;
using SnackVotingApp.Models;

namespace SnackVotingApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SnacksController : ControllerBase
    {
        private readonly SnackContext _context;
        private readonly ILogger<SnacksController> _logger;
        private static readonly ConcurrentDictionary<string, DateTime> _lastVoteTime = new ConcurrentDictionary<string, DateTime>();
        private static readonly TimeSpan _voteThrottleTime = TimeSpan.FromSeconds(2);

        public SnacksController(SnackContext context, ILogger<SnacksController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/snacks
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Snack>>> GetSnacks()
        {
            try
            {
                var snacks = await _context.Snacks.ToListAsync();
                return Ok(snacks);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving snacks");
                return StatusCode(500, new { message = "An error occurred while retrieving snacks" });
            }
        }

        // GET: api/snacks/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Snack>> GetSnack(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { message = "Invalid snack ID" });
                }

                var snack = await _context.Snacks.FindAsync(id);

                if (snack == null)
                {
                    return NotFound(new { message = "Snack not found" });
                }

                return Ok(snack);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving snack with ID {Id}", id);
                return StatusCode(500, new { message = "An error occurred while retrieving the snack" });
            }
        }

        // POST: api/snacks/5/vote
        [HttpPost("{id}/vote")]
        public async Task<ActionResult<Snack>> VoteForSnack(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { message = "Invalid snack ID" });
                }

                // Get client IP for vote throttling
                var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                var throttleKey = $"{clientIp}_{id}";

                // Check vote throttling
                if (_lastVoteTime.TryGetValue(throttleKey, out var lastVote))
                {
                    if (DateTime.UtcNow - lastVote < _voteThrottleTime)
                    {
                        return BadRequest(new { message = "Please wait before voting again" });
                    }
                }

                var snack = await _context.Snacks.FindAsync(id);

                if (snack == null)
                {
                    return NotFound(new { message = "Snack not found" });
                }

                snack.VoteCount++;
                await _context.SaveChangesAsync();

                // Update throttle time
                _lastVoteTime[throttleKey] = DateTime.UtcNow;

                _logger.LogInformation("Vote cast for snack {SnackName} (ID: {Id}). New vote count: {VoteCount}", 
                    snack.Name, id, snack.VoteCount);

                return Ok(snack);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error voting for snack with ID {Id}", id);
                return StatusCode(500, new { message = "An error occurred while processing your vote" });
            }
        }
    }
}
