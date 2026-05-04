using Zen_Z_Blogs.DTOs;

namespace Zen_Z_Blogs.IRepositories
{
    public interface IAuthRepository
    {
        Task<bool> UserExists(string mobile);
        Task CreateUser(RegisterDto dto);
        Task<dynamic> GetUserByMobile(string mobile);
        Task<IEnumerable<dynamic>> GetAllUsers();
    }
}
