using Zen_Z_Blogs.DTOs.Posts;

namespace Zen_Z_Blogs.IRepositories
{
    public interface IPostRepository
    {
        Task<int> CreatePostAsync(CreatePostDto dto, int? userId, string ipAddress);
        Task SavePostMediaAsync(int postId, string path, string type, string originalName, long size);
        Task<IEnumerable<dynamic>> GetPendingPostsAsync();
        Task<object> GetApprovedPostsAsync(int page, int pageSize);
        Task UpdatePostStatus(int postId, string status);
        //Task<bool> DeletePostAsync(int postId, string reason, string? details, int? adminId);
        Task<IEnumerable<dynamic>> GetPostsByUserIdAsync(int userId);

        Task<bool> DeleteUserPostAsync(int postId, int userId);

        Task<bool> UpdatePostAsync(int postId, UpdatePostDto dto, int userId);
        Task<dynamic> GetPostByIdAsync(int id);
    }
}
