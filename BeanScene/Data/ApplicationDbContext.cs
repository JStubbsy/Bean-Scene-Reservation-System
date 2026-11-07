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
    }
}
