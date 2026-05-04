using Dapper;
using System.Data;
using Zen_Z_Blogs.DTOs;
using Zen_Z_Blogs.IRepositories;
namespace Zen_Z_Blogs.Repositories
{

    public class AuthRepository : IAuthRepository
    {
        private readonly IDbConnection _db;

        public AuthRepository(IDbConnection db)
        {
            _db = db;
        }

        public async Task<bool> UserExists(string mobile)
        {
            var count = await _db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM akash.users WHERE mobile = @mobile",
                new { mobile });

            return count > 0;
        }

        public async Task CreateUser(RegisterDto dto)
        {
            var sql = @"INSERT INTO akash.users (name, mobile, role)
            VALUES (@Name, @Mobile, @Role::user_role)";

            await _db.ExecuteAsync(sql, dto);
        }

        public async Task<dynamic> GetUserByMobile(string mobile)
        {
            Console.WriteLine("INPUT MOBILE 👉 [" + mobile + "]");

            return await _db.QueryFirstOrDefaultAsync(
                @"SELECT id, name, role, is_suspended
          FROM akash.users 
          WHERE mobile::text = @mobile",
                new { mobile = mobile.Trim() }
            );
        }
        public async Task<IEnumerable<dynamic>> GetAllUsers()
        {
            var sql = "SELECT id, name FROM akash.users";
            return await _db.QueryAsync(sql);
        }
    }
}
