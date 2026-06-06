using API.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

public class AppDbContext : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer("Twój connection string");
    }


    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users"); 

            entity.HasKey(e => e.Id);

            
            entity.HasIndex(e => e.Email).IsUnique();

            
            entity.Property(e => e.Id)
                  .ValueGeneratedNever(); 

            entity.Property(e => e.Username)
                  .IsRequired()
                  .HasMaxLength(50);

            entity.Property(e => e.PasswordHash)
                  .IsRequired();
        });
    }
}