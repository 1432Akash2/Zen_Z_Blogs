using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zen_Z_Blogs.DTOs.Admin;
using Zen_Z_Blogs.DTOs.Posts;
using Zen_Z_Blogs.IRepositories;
using Zen_Z_Blogs.Services;


namespace Zen_Z_Blogs.Controllers
{
    [ApiController]
    [Route("api/posts")]
    public class PostsController : ControllerBase
    {
        private readonly IPostRepository _repo;
        private readonly SftpService _sftpService;

        public PostsController(IPostRepository repo, SftpService sftpService)
        {
            _repo = repo;
            _sftpService = sftpService;
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> CreatePost([FromForm] CreatePostDto dto)
        {
            Console.WriteLine("FILES COUNT: " + (dto.MediaFiles?.Count ?? 0));

            // ✅ MODEL VALIDATION
            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value?.Errors.Count > 0)
                    .ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray()
                    );

                return BadRequest(new { errors });
            }

            if (dto == null)
                return BadRequest("Invalid request");

            // ✅ TRIM INPUT
            dto.Title = dto.Title?.Trim();
            dto.Description = dto.Description?.Trim();
            //dto.Content = dto.Content?.Trim();

            if (string.IsNullOrWhiteSpace(dto.Title) ||
                string.IsNullOrWhiteSpace(dto.Description))
                //string.IsNullOrWhiteSpace(dto.Content))
            {
                return BadRequest("Title and Description are required");
            }

            var userId = GetUserId();
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

            // ✅ STEP 1: CREATE POST
            var postId = await _repo.CreatePostAsync(dto, userId, ipAddress);

            // ✅ STEP 2: HANDLE MEDIA FILES
            var errorsList = new List<string>();

            if (dto.MediaFiles != null && dto.MediaFiles.Any())
            {
                foreach (var file in dto.MediaFiles)
                {
                    var ext = Path.GetExtension(file.FileName).ToLower();
                    var safeFileName = Path.GetFileName(file.FileName);

                    // ❌ TYPE CHECK
                    if (!file.ContentType.StartsWith("image/") &&
                        file.ContentType != "video/mp4")
                    {
                        errorsList.Add($"{safeFileName}: Invalid file type");
                        continue;
                    }

                    // ❌ EXTENSION CHECK
                    var allowed = new[] { ".jpg", ".jpeg", ".png", ".mp4" };
                    if (!allowed.Contains(ext))
                    {
                        errorsList.Add($"{safeFileName}: Only JPG, PNG, MP4 allowed");
                        continue;
                    }

                    // ❌ SIZE CHECK
                    if (file.Length > 10 * 1024 * 1024)
                    {
                        errorsList.Add($"{safeFileName}: File too large (max 10MB)");
                        continue;
                    }

                    try
                    {
                        var filePath = await _sftpService.UploadFileAsync(file);

                        var mediaType = ext == ".mp4" ? "mp4" : "image";

                        await _repo.SavePostMediaAsync(
                            postId,
                            filePath,
                            mediaType,
                            safeFileName,
                            file.Length
                        );
                    }
                    catch
                    {
                        errorsList.Add($"{safeFileName}: Upload failed");
                    }
                }
            }

            // ⚠️ PARTIAL SUCCESS
            if (errorsList.Any())
            {
                return StatusCode(207, new
                {
                    message = "Post created but some files failed",
                    errors = errorsList,
                    postId
                });
            }

            // ✅ SUCCESS
            return StatusCode(201, new
            {
                message = "Post submitted successfully",
                postId
            });
        }


        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingPosts()
        {
            var posts = await _repo.GetPendingPostsAsync();
            return Ok(posts);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetApprovedPosts(int page = 1, int pageSize = 10)
        {
            try
            {
                var posts = await _repo.GetApprovedPostsAsync(page, pageSize);
                return Ok(posts);
            }
            catch (Exception ex)
            {
                // 👇 THIS WILL SHOW ERROR IN BROWSER
                return StatusCode(500, ex.ToString());
            }
        }
        [HttpPut("{id}/approve")]
        public async Task<IActionResult> ApprovePost(int id)
        {
            await _repo.UpdatePostStatus(id, "approved");
            return Ok();
        }

        [HttpPut("{id}/reject")]
        public async Task<IActionResult> RejectPost(int id)
        {
            await _repo.UpdatePostStatus(id, "rejected");
            return Ok();
        }
        //[HttpDelete("posts/{id}")]
        //[Authorize(Roles = "admin")]
        //public async Task<IActionResult> DeletePost(
        //        int id,
        //        [FromBody] DeletePostDto dto
        //    )
        //{
        //    if (string.IsNullOrWhiteSpace(dto.Reason))
        //        return BadRequest("Reason is required");
        //    Console.WriteLine("DELETE ID: " + id);
        //    // 🔥 decide final reason
        //    var finalReason = dto.Reason == "Other"
        //        ? dto.CustomReason
        //        : dto.Reason;

        //    if (string.IsNullOrWhiteSpace(finalReason))
        //        return BadRequest("Custom reason required");

        //    var adminId = int.Parse(User.FindFirst("id").Value);

        //    var success = await _repo.DeletePostAsync(
        //        id,
        //        finalReason,
        //        dto.CustomReason,
        //        adminId
        //    );

        //    if (!success)
        //        return NotFound();

        //    return Ok(new { message = "Deleted successfully" });
        //}
        [HttpGet("my-posts")]
        [Authorize]
        public async Task<IActionResult> GetMyPosts()
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var posts = await _repo.GetPostsByUserIdAsync(userId.Value);

            return Ok(posts);
        }
        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteMyPost(int id)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var success = await _repo.DeleteUserPostAsync(id, userId.Value);

            if (!success)
                return NotFound("Post not found or not yours");

            return Ok(new { message = "Deleted successfully" });
        }
        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> UpdatePost(int id, [FromForm] UpdatePostDto dto)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var success = await _repo.UpdatePostAsync(id, dto, userId.Value);

            if (!success)
                return NotFound("Post not found or not yours");

            return Ok(new { message = "Updated successfully" });
        }
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPostById(int id)
        {
            var post = await _repo.GetPostByIdAsync(id);

            if (post == null)
                return NotFound();

            return Ok(post);
        }
        private int? GetUserId()
        {
            var claim = User.FindFirst("id")?.Value;
            return int.TryParse(claim, out var id) ? id : (int?)null;
        }
    }
}