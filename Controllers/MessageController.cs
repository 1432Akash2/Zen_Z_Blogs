using Microsoft.AspNetCore.Mvc;
using Zen_Z_Blogs.IRepositories;

namespace Zen_Z_Blogs.Controllers
{
    [Route("api/messages")]
    [ApiController]
    public class MessagesController : ControllerBase
    {
        private readonly IMessageRepository _repo;

        public MessagesController(IMessageRepository repo)
        {
            _repo = repo;
        }

        [HttpGet("{user1}/{user2}")]
        public async Task<IActionResult> GetMessages(int user1, int user2)
        {
            var data = await _repo.GetMessages(user1, user2);
            return Ok(data);
        }

        [HttpDelete("{user1}/{user2}")]
        public async Task<IActionResult> DeleteMessages(int user1, int user2)
        {
            await _repo.DeleteMessages(user1, user2);
            return Ok();
        }
    }
}
