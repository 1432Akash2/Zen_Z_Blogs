namespace Zen_Z_Blogs.DTOs.Posts
{
    public class CreatePostDto
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        //public string? Content { get; set; }

        // optional for anonymous users
        public string? AuthorName { get; set; }
        public List<IFormFile>? MediaFiles { get; set; }// optional
    }
}
