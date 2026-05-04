using Dapper;
using System.Data;
using Zen_Z_Blogs.DTOs.Admin;
using Zen_Z_Blogs.IRepositories;

namespace Zen_Z_Blogs.Repositories
{
    public class AdminRepository : IAdminRepository
    {
        private readonly IDbConnection _db;

        public AdminRepository(IDbConnection db)
        {
            _db = db;
        }

        // ================= DASHBOARD =================

        public async Task<object> GetStats()
        {
            var query = @"
                SELECT
                    COUNT(*) AS totalPosts,
                    COUNT(*) FILTER (WHERE status = 'pending' AND is_deleted = FALSE) AS pendingCount,
                    COUNT(*) FILTER (WHERE status = 'approved' AND is_deleted = FALSE) AS approvedCount,
                    COUNT(*) FILTER (WHERE status = 'rejected' AND is_deleted = FALSE) AS rejectedCount,
                    COUNT(*) FILTER (WHERE is_deleted = TRUE ) As deletedCount
                FROM posts;

                SELECT COUNT(*) AS totalUsers FROM users;
            ";

            using var multi = await _db.QueryMultipleAsync(query);

            var postStats = await multi.ReadFirstAsync();
            var userStats = await multi.ReadFirstAsync();

            return new
            {
                totalPosts = postStats.totalposts,
                pendingCount = postStats.pendingcount,
                approvedCount = postStats.approvedcount,
                rejectedCount = postStats.rejectedcount,
                deletedCount = postStats.deletedcount,
                totalUsers = userStats.totalusers
            };
        }

        public async Task<IEnumerable<object>> GetRecentPosts()
        {
            var query = @"
                SELECT id, title, status, created_at
                FROM posts
                ORDER BY created_at DESC
                LIMIT 10;
            ";

            return await _db.QueryAsync(query);
        }

        // ================= USERS =================

        public async Task<IEnumerable<object>> GetUsers()
        {
            var query = @"
                SELECT id, name, role, is_suspended
                FROM users
                ORDER BY created_at DESC;
            ";

            return await _db.QueryAsync(query);
        }

        public async Task SuspendUser(int userId, string reason, int adminId)
        {
            var query = @"
                UPDATE users
                SET 
                    is_suspended = TRUE,
                    suspension_reason = @Reason,
                    suspended_at = NOW(),
                    suspended_by = @AdminId
                WHERE id = @UserId;
            ";

            await _db.ExecuteAsync(query, new
            {
                UserId = userId,
                Reason = reason,
                AdminId = adminId
            });
        }

        public async Task UnsuspendUser(int userId)
        {
            var query = @"
                UPDATE users
                SET 
                    is_suspended = FALSE,
                    suspension_reason = NULL,
                    suspended_at = NULL,
                    suspended_by = NULL
                WHERE id = @UserId;
            ";

            await _db.ExecuteAsync(query, new { UserId = userId });
        }

        // ================= POSTS =================

        public async Task<object> GetAllPosts(int page, int pageSize)
        {
            var offset = (page - 1) * pageSize;

            var query = @"
        SELECT 
            p.id,
            p.title,
            p.description,
            p.status,
            p.created_at,
            p.type,
            p.is_pinned,
            p.author_name,

            pm.id AS mediaId,
            pm.file_path AS mediaUrl,
            pm.media_type AS mediaType

        FROM akash.posts p
        LEFT JOIN akash.post_media pm 
            ON p.id = pm.post_id

        WHERE p.is_deleted = FALSE

        ORDER BY p.created_at DESC
        LIMIT @PageSize OFFSET @Offset;
    ";

            var rows = await _db.QueryAsync(query, new { PageSize = pageSize, Offset = offset });

            var grouped = rows
                .GroupBy(x => x.id)
                .Select(g => new
                {
                    id = g.Key,
                    title = g.First().title,
                    description = g.First().description,
                    status = g.First().status,
                    createdAt = g.First().created_at,
                    type = g.First().type,
                    isPinned = g.First().is_pinned,
                    authorName = g.First().author_name,

                    media = g
                        .Where(x => x.mediaurl != null)
                        .Select(x => new
                        {
                            url = x.mediaurl,
                            type = x.mediatype
                        }).ToList()
                });

            // 🔥 total count (important for scroll)
            var total = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM akash.posts WHERE is_deleted = FALSE");

            return new
            {
                items = grouped,
                total = total
            };
        }

        public async Task<bool> DeletePost(int postId, DeletePostDto dto, int adminId)
        {
            if (_db.State == ConnectionState.Closed) _db.Open();

            // Start a transaction so BOTH happen or NEITHER happens
            using var transaction = _db.BeginTransaction();

            try
            {
                // 1. Mark Post as deleted
                // Note: Removed 'akash.' because Search Path handles it
                var updateQuery = @"
            UPDATE posts 
            SET is_deleted = TRUE, updated_at = NOW() 
            WHERE id = @PostId;";

                var rows = await _db.ExecuteAsync(updateQuery, new { PostId = postId }, transaction);

                if (rows == 0) return false;

                // 2. Log to post_actions
                // Note: Removed 'akash.' here too
                var logQuery = @"
    INSERT INTO post_actions(post_id, actor_id, action, reason_preset, reason_custom, created_at)
    VALUES(@PostId, @AdminId, 'deleted', @Reason, @CustomReason, NOW());";

                await _db.ExecuteAsync(logQuery, new
                {
                    PostId = postId,
                    AdminId = adminId,
                    Reason = dto.Reason,       // Just a plain string
                    CustomReason = dto.CustomReason
                });
                // Commit the transaction - this saves both changes at once
                transaction.Commit();
                return true;
            }
            catch (Exception ex)
            {
                // If anything fails, undo the 'is_deleted = true'
                transaction.Rollback();
                Console.WriteLine("❌ DATABASE ERROR: " + ex.Message);

                // Throw the error so your Controller's catch block sends it to the frontend
                throw;
            }
        }
        // ================= ANNOUNCEMENTS =================

        //public async Task CreateAnnouncement(CreateAnnouncementDto dto, int adminId)
        //{
        //    var query = @"
        //        INSERT INTO posts
        //        (user_id, author_name, title, content, type, status, is_pinned, pinned_at, created_at)
        //        VALUES
        //        (@UserId, 'Admin', @Title, @Content, 'announcement', 'approved',
        //         @IsPinned,
        //         CASE WHEN @IsPinned THEN NOW() ELSE NULL END,
        //         NOW());
        //    ";

        //    await _db.ExecuteAsync(query, new
        //    {
        //        UserId = adminId,
        //        Title = dto.Title,
        //        Content = dto.Content,
        //        IsPinned = dto.IsPinned
        //    });
        //}
        public async Task CreateAnnouncement(CreateAnnouncementDto dto, int adminId)
        {
            var query = @"
        INSERT INTO akash.posts
        (user_id, author_name, title, description, status, is_pinned, pinned_at, created_at)
        VALUES
        (@UserId, 'Admin', @Title, @Description, 'approved'::post_status,
         @IsPinned,
         CASE WHEN @IsPinned THEN NOW() ELSE NULL END,
         NOW());
    ";

            await _db.ExecuteAsync(query, new
            {
                UserId = adminId,   // ← use 'UserId' not 'userId' for Dapper
                dto.Title,
                dto.Description,
                //dto.Content,
                dto.IsPinned
            });
        }
    }
}