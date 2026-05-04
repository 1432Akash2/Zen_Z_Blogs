namespace Zen_Z_Blogs.DTOs.Posts
{
    public class UpdatePostDto
    {
        public string Title { get; set; }
        public string Description { get; set; }

        // 🔥 NEW FILES
        public List<IFormFile>? MediaFiles { get; set; }

        // 🔥 WHICH OLD FILES TO DELETE
        public List<int>? RemovedMediaIds { get; set; }
    }
}