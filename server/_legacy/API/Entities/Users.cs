using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace API.Entities
{
    [Table("Users")]
    public class User
    {
        
        public Guid Id { get; set; }

        [Required]
        [MaxLength(25)]
        public string Username { get; set; }

        [Required]
        [MaxLength(40)]
        public string Email { get; set; }

        
        [Required]
        public string PasswordHash { get; private set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        
        public User() { }

      
        public User(string username, string email)
        {
            Id = Guid.NewGuid(); 
            Username = username;
            Email = email;
        }

        
        public void SetPassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException("Hasło nie może być puste.");
            }

            this.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
        }

        
        public bool VerifyPassword(string password)
        {
            return BCrypt.Net.BCrypt.Verify(password, this.PasswordHash);
        }
    }
}
