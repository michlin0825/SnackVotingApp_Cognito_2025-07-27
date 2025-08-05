using Microsoft.EntityFrameworkCore;
using SnackVotingApp.Models;

namespace SnackVotingApp.Data
{
    public class SnackContext : DbContext
    {
        public SnackContext(DbContextOptions<SnackContext> options) : base(options)
        {
        }

        public DbSet<Snack> Snacks { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Seed data with Nova Canvas generated images
            modelBuilder.Entity<Snack>().HasData(
                new Snack
                {
                    Id = 1,
                    Name = "Cookies",
                    Description = "Delicious chocolate chip cookies.",
                    ImageUrl = "/cookies.jpg", // Nova Canvas generated image
                    VoteCount = 0
                },
                new Snack
                {
                    Id = 2,
                    Name = "Popcorn",
                    Description = "Light and fluffy movie theater snack.",
                    ImageUrl = "/popcorn.jpg", // Nova Canvas generated image
                    VoteCount = 0
                },
                new Snack
                {
                    Id = 3,
                    Name = "Potato Chips",
                    Description = "Crispy and crunchy comfort snack.",
                    ImageUrl = "/potato_chips.jpg", // Nova Canvas generated image
                    VoteCount = 0
                },
                new Snack
                {
                    Id = 4,
                    Name = "Pretzels",
                    Description = "Twisted and salted snack for sharing.",
                    ImageUrl = "/pretzels.jpg", // Nova Canvas generated image
                    VoteCount = 0
                },
                new Snack
                {
                    Id = 5,
                    Name = "Tortilla Chips",
                    Description = "Perfect for dipping with salsa.",
                    ImageUrl = "/tortilla_chips.jpg", // Nova Canvas generated image
                    VoteCount = 0
                }
            );
        }
    }
}
