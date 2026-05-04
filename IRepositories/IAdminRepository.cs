using Zen_Z_Blogs.DTOs.Admin;

namespace Zen_Z_Blogs.IRepositories
{
    public interface IAdminRepository
    {
        // Dashboard
        Task<object> GetStats();
        Task<IEnumerable<object>> GetRecentPosts();

        // Users
        Task<IEnumerable<object>> GetUsers();
        Task SuspendUser(int userId, string reason, int adminId);
        Task UnsuspendUser(int userId);

        // Posts
        Task<object> GetAllPosts(int page, int pageSize);
        Task<bool> DeletePost(int postId, DeletePostDto dto, int adminId);

        // Announcements
        Task CreateAnnouncement(CreateAnnouncementDto dto, int adminId);
    }
}