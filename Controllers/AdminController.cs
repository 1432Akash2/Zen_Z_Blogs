using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zen_Z_Blogs.DTOs.Admin;
using Zen_Z_Blogs.IRepositories;

namespace Zen_Z_Blogs.Controllers
{
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "admin")]
    public class AdminController : ControllerBase
    {
        private readonly IAdminRepository _repo;

        public AdminController(IAdminRepository repo)
        {
            _repo = repo;
        }

        private int GetAdminId()
        {
            var claim = User.FindFirst("id")?.Value;
            return int.Parse(claim!);
        }

        // ===== Dashboard =====

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            return Ok(await _repo.GetStats());
        }

        [HttpGet("recent-posts")]
        public async Task<IActionResult> GetRecentPosts()
        {
            return Ok(await _repo.GetRecentPosts());
        }

        // ===== Users =====

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            return Ok(await _repo.GetUsers());
        }

        [HttpPatch("users/{id}/suspend")]
        public async Task<IActionResult> SuspendUser(int id, [FromBody] SuspendDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Reason))
                return BadRequest("Reason required");

            await _repo.SuspendUser(id, dto.Reason, GetAdminId());
            return Ok();
        }

        [HttpPatch("users/{id}/unsuspend")]
        public async Task<IActionResult> UnsuspendUser(int id)
        {
            await _repo.UnsuspendUser(id);
            return Ok();
        }

        // ===== Posts =====

        [HttpGet("all")]
        public async Task<IActionResult> GetAllPosts(int page = 1, int pageSize = 10)
        {
            var result = await _repo.GetAllPosts(page, pageSize);
            return Ok(result);
        }

        [HttpDelete("posts/{id}")]
        public async Task<IActionResult> DeletePost(int id, [FromBody] DeletePostDto dto)
        {
            if (dto == null)
                return BadRequest("DTO is null");

            if (string.IsNullOrWhiteSpace(dto.Reason))
                return BadRequest("Reason required");

            try
            {
                var result = await _repo.DeletePost(id, dto, GetAdminId());

                return Ok(new { message = "Post deleted successfully" });
            }
            catch (Exception ex)
            {
                // 🔥 THIS WILL SEND REAL ERROR TO FRONTEND
                return StatusCode(500, ex.Message);
            }
        }

        // ===== Announcements =====

        [HttpPost("announcements")]
        public async Task<IActionResult> CreateAnnouncement([FromBody] CreateAnnouncementDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Title) )
                return BadRequest("Invalid data");

            await _repo.CreateAnnouncement(dto, GetAdminId());
            return Ok();
        }
    }
}