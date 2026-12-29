
namespace IntelliumTaskApi.Models;

// Kullanıcı rolleri
public enum UserRole
{
    Member,
    Admin
}

// Veritabanındaki kullanıcıyı temsil eder.
public class User
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public UserRole Role { get; set; }
}
