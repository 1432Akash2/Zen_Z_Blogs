namespace Zen_Z_Blogs.DTOs.Admin
{
    public class DeletePostDto
    {
        public string Reason { get; set; } = string.Empty;
        public string? CustomReason { get; set; }
    }
}
