
using IntelliumTaskApi.Models;

namespace IntelliumTaskApi.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public User User
    {
        get
        {
            var currentUser = _httpContextAccessor.HttpContext?
                .Items["CurrentUser"] as User;

            if (currentUser is null)
            {
                throw new InvalidOperationException(
                    "Current user could not be found in the current request.");
            }

            return currentUser;
        }
    }
}
