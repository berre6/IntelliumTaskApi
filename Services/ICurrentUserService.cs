
using IntelliumTaskApi.Models;

namespace IntelliumTaskApi.Services;

public interface ICurrentUserService
{
    User User { get; }
}
