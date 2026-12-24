using Identity.API.Models;

namespace Identity.API.Interfaces;

public interface IPasswordService
{
    string HashPassword(Employee employee, string password);

    bool VerifyPassword(Employee employee, string password);
}