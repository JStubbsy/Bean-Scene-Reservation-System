using BeanScene.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BeanScene.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Member> Member => Set<Member>();
        public DbSet<Staff> Staff => Set<Staff>();
        public DbSet<SittingType> SittingTypes { get; set; }
        public DbSet<Sitting> Sittings { get; set; }
        public DbSet<Area> Areas { get; set; }
        public DbSet<DiningTable> DiningTables { get; set; }

        // Seed Area Locations
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Area>().HasData(
                new Area { AreaId = 1, Name = "Main"},
                new Area { AreaId = 2, Name = "Outside"},
                new Area { AreaId = 3, Name = "Balcony"}
            );

            // Seed Main Tables
            builder.Entity<DiningTable>().HasData(
                Enumerable.Range(1, 10).Select(i => new DiningTable
                {
                    TableId = $"M{i}",
                    AreaId = 1
                })
            );

            // Seed Outside Tables
            builder.Entity<DiningTable>().HasData(
                Enumerable.Range(1, 10).Select(i => new DiningTable
                {
                    TableId = $"O{i}",
                    AreaId = 2
                })
            );

            // Seed Balcony Tables
            builder.Entity<DiningTable>().HasData(
                Enumerable.Range(1, 10).Select(i => new DiningTable
                {
                    TableId = $"B{i}",
                    AreaId = 3
                })
            );
        }
    }
}
