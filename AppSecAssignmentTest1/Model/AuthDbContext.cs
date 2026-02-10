//using AppSecAssignmentTest1.Models;
//using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
//using Microsoft.EntityFrameworkCore;

//namespace AppSecAssignmentTest1.Model
//{
//    public class AuthDbContext : IdentityDbContext
//    {

//        private readonly IConfiguration _configuration;

//        public AuthDbContext(IConfiguration configuration)
//        {
//            _configuration = configuration;
//        }

//        // Add DbSet for AuditLogs
//        public DbSet<AuditLog> AuditLogs { get; set; }

//        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
//        {
//            string connectionString = _configuration.GetConnectionString("AuthConnectionString");
//            optionsBuilder.UseSqlServer(connectionString);
//        }
//    }
//}

using AppSecAssignmentTest1.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AppSecAssignmentTest1.Model
{
    public class AuthDbContext : IdentityDbContext
    {
        public AuthDbContext(DbContextOptions<AuthDbContext> options)
            : base(options)
        {
        }

        // Application-specific DbSets
        public DbSet<PasswordHistory> PasswordHistories { get; set; } = null!;
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // PasswordHistory table configuration
            builder.Entity<PasswordHistory>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.UserId).IsRequired().HasMaxLength(450);
                entity.Property(e => e.PasswordHash).IsRequired();
                entity.Property(e => e.CreatedAt).IsRequired();
                entity.HasIndex(e => e.UserId);
            });

            // AuditLog table configuration
            builder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.UserEmail).HasMaxLength(256);
                entity.Property(e => e.Activity).HasMaxLength(200);
                entity.Property(e => e.IpAddress).HasMaxLength(45);
                entity.Property(e => e.UserAgent).HasMaxLength(1024);
                entity.Property(e => e.Timestamp).IsRequired();
            });
        }
    }
}