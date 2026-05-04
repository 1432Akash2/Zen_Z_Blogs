using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text;
using Zen_Z_Blogs.DTOs;
using Zen_Z_Blogs.IRepositories;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.Data;

namespace Zen_Z_Blogs.Controllers
{
    [ApiController]   // ✅ ADD THIS
    [Route("api/[controller]")]   // ✅ ADD THIS
    public class AuthController : ControllerBase
    {
        private readonly IAuthRepository _repo;
        private readonly IConfiguration  _config;

        public AuthController(IAuthRepository repo,IConfiguration config)
        {
            _repo = repo;
            _config = config;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dto.Name) ||
                    string.IsNullOrWhiteSpace(dto.Mobile) ||
                    string.IsNullOrWhiteSpace(dto.Role))
                {
                    return BadRequest("All fields are required");
                }

                dto.Role = dto.Role.ToLower();

                var allowedRoles = new[] { "user", "moderator", "admin" };

                if (!allowedRoles.Contains(dto.Role))
                    return BadRequest("Invalid role");

                if (await _repo.UserExists(dto.Mobile))
                    return Conflict("Mobile already exists");

                await _repo.CreateUser(dto);

                return Ok(new { message = $"Registered as {dto.Role}" });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.InnerException?.Message ?? ex.Message);
            }
        }

        
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var user = await _repo.GetUserByMobile(dto.Mobile);

            if (user == null)
                return NotFound("User not found");
            // 🚨 BLOCK LOGIN
            if (user.is_suspended == true)
            {
                return StatusCode(403, new
                {
                    message = "Your account is suspended. Contact admin."
                });
            }

            // 🔥 CREATE CLAIMS (user identity)
            var claims = new[]
            {
                new Claim("id", user.id.ToString()),
                new Claim(ClaimTypes.Name, user.name ?? "User"),
                new Claim(ClaimTypes.Role, user.role ?? "user")
            };

            // 🔥 SAME KEY AS Program.cs
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_config["Jwt:Key"])
            );

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            // 🔥 CREATE TOKEN
            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.Now.AddHours(2),
                signingCredentials: creds
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

            // 🔥 RETURN WITH TOKEN
            return Ok(new
            {
                id = user.id,
                name = user.name,
                role = user.role,
                token = tokenString
            });
        }
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _repo.GetAllUsers();
            return Ok(users);
        }
    }
}