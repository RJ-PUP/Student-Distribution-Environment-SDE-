using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Student_Distribution_Environment.Models;
using System.Security.Cryptography.X509Certificates;

namespace Student_Distribution_Environment.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public DbSet<Classroom> Classrooms { get; set; }

        public DbSet<ClassroomMember> ClassroomMembers { get; set; }
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext>options): base(options)
        { 
        }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<Classroom>()
                .HasIndex(c => c.JoinCode)
                .IsUnique();
            builder.Entity<ClassroomMember>()
                .HasKey(member => new { member.UserID, member.ClassID });
            builder.Entity<ClassroomMember>()
                .HasOne<Classroom>()
                .WithMany()
                .HasForeignKey(member => member.ClassID);
            builder.Entity<ClassroomMember>()
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(member => member.UserID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
