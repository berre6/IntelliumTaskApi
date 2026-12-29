
using IntelliumTaskApi.Models;

namespace IntelliumTaskApi.Data;

public static class DbInitializer
{
    public static void Seed(AppDbContext context)
    {
        // Başlangıçta bulunması gereken kullanıcılar.
        var users = new List<User>
        {
            new User
            {
                Id = 1,
                Username = "Ayşe",
                Role = UserRole.Admin
            },
            new User
            {
                Id = 2,
                Username = "Mehmet",
                Role = UserRole.Member
            },
            new User
            {
                Id = 3,
                Username = "Zeynep",
                Role = UserRole.Member
            },
            new User
            {
                Id = 4,
                Username = "Can",
                Role = UserRole.Member
            }
        };

        // Veritabanında bulunmayan kullanıcıları ekle.
        foreach (var user in users)
        {
            bool userExists = context.Users
                .Any(existingUser => existingUser.Id == user.Id);

            if (!userExists)
            {
                context.Users.Add(user);
            }
        }

        // Eklenen kullanıcıları veritabanına kaydet.
        context.SaveChanges();
        
    }
}
