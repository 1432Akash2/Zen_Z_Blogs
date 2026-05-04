namespace Zen_Z_Blogs.DTOs.Admin
{
    public class CreateAnnouncementDto
    {
        public string Title { get; set; } = string.Empty;
        //public string Content { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public bool IsPinned { get; set; }
    }
}