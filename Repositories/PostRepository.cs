using Dapper;
using System.Data;
using System.Data.Common;
using Zen_Z_Blogs.DTOs.Posts;
using Zen_Z_Blogs.IRepositories;
using Zen_Z_Blogs.Services;

namespace Zen_Z_Blogs.Repositories
{
    public class PostRepository : IPostRepository
    {
        private readonly IDbConnection _db;
        private readonly SftpService _sftpService;

        public PostRepository(IDbConnection db, SftpService sftpService)
        {
            _db = db;
            _sftpService = sftpService;
        }

        public async Task<int> CreatePostAsync(CreatePostDto dto, int? userId, string ipAddress)
        {
            // 🔥 Fetch user if logged in
            string authorName = "Anonymous";
            string status = "pending";

            if (userId != null)
            {
                var user = await _db.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT name, role FROM akash.users WHERE id = @Id",
                    new { Id = userId }
                );

                if (user != null)
                {
                    authorName = user.name;

                    // ✅ Auto approve
                    status = "approved";

                    // 👉 OR role-based:
                    // status = (user.role == "admin" || user.role == "moderator")
                    //            ? "approved"
                    //            : "pending";
                }
            }

            var sql = @"
        INSERT INTO akash.posts 
        (user_id, author_name, title, description, status, ip_address)
        VALUES 
        (@UserId, @AuthorName, @Title, @Description, @Status::post_status, @IpAddress)
        RETURNING id;
            ";

            return await _db.ExecuteScalarAsync<int>(sql, new
            {
                UserId = userId,
                AuthorName = authorName, // 🔥 FIXED
                dto.Title,
                dto.Description,
                //dto.Content,
                Status = status,         // 🔥 FIXED
                IpAddress = ipAddress
            });
        }

        public async Task SavePostMediaAsync(int postId, string path, string type, string originalName, long size)
        {
            var sql = @"
            INSERT INTO akash.post_media (post_id, file_path, media_type, original_name, file_size_bytes)
            VALUES (@PostId, @Path, @Type, @OriginalName, @Size);
            ";

            await _db.ExecuteAsync(sql, new
            {
                PostId = postId,
                Path = path,
                Type = type,
                OriginalName = originalName,
                Size = size
            });
        }
        public async Task<IEnumerable<dynamic>> GetPendingPostsAsync()
        {
            var sql = @"
            SELECT 
            p.id,
            p.author_name AS ""userName"",
            p.title,
            p.description,
           
            p.status,
            p.created_at,
            pm.file_path AS ""mediaUrl"",
            pm.media_type
        FROM akash.posts p
        LEFT JOIN akash.post_media pm 
            ON p.id = pm.post_id
        WHERE p.status = 'pending'
        ORDER BY p.created_at DESC;
            ";

            return await _db.QueryAsync(sql);
        }

        public async Task<object> GetApprovedPostsAsync(int page, int pageSize)
        {
            try
            {
                var offset = (page - 1) * pageSize;

                var sql = @"
                    SELECT 
                        p.id,
                        p.title,
                        p.description,
                        p.author_name AS authorName,
                        p.created_at AS createdAt,
                        pm.file_path AS mediaUrl,
                        pm.media_type AS mediaType
                    FROM akash.posts p
                    LEFT JOIN akash.post_media pm ON p.id = pm.post_id
                    WHERE p.status = 'approved'::post_status
                    AND p.is_deleted = FALSE
                    ORDER BY p.created_at DESC
                    LIMIT @PageSize OFFSET @Offset;
                    ";

                var items = await _db.QueryAsync(sql, new { PageSize = pageSize, Offset = offset });

                var total = await _db.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM akash.posts WHERE status = 'approved'::post_status");

                return new { items, total, page, pageSize };
            }
            catch (Exception ex)
            {
                // 👇 THIS PRINTS ERROR IN TERMINAL
                Console.WriteLine("🔥 DB ERROR: " + ex.ToString());
                throw;
            }
        }
        public async Task UpdatePostStatus(int postId, string status)
        {
            var sql = @"
        UPDATE akash.posts
        SET status = @Status::post_status
        WHERE id = @PostId;
    ";

            await _db.ExecuteAsync(sql, new { Status = status, PostId = postId });
        }
        //public async Task<bool> DeletePostAsync(
        //        int postId,
        //        string reason,
        //        string? details,
        //        int? adminId
        //    )
        //{
        //    var sql = @"
        //        UPDATE akash.posts
        //        SET 
        //            is_deleted = TRUE,
        //            delete_reason = @Reason,
        //            delete_details = @Details,
        //            deleted_at = @DeletedAt,
        //            deleted_by = @AdminId
        //        WHERE id = @PostId
        //        ";

        //    var rows = await _db.ExecuteAsync(sql, new
        //    {
        //        PostId = postId,
        //        Reason = reason,
        //        Details = details,
        //        DeletedAt = DateTime.UtcNow,
        //        AdminId = adminId
        //    });

        //    return rows > 0;
        //}
        public async Task<IEnumerable<dynamic>> GetPostsByUserIdAsync(int userId)
        {
            var sql = @"
        SELECT 
            p.id,
            p.title,
            p.description,
            p.status,
            p.created_at AS createdAt,
            pm.id AS mediaId,
            pm.file_path AS mediaUrl,
            pm.media_type AS mediaType
        FROM akash.posts p
        LEFT JOIN akash.post_media pm 
            ON p.id = pm.post_id
        WHERE p.user_id = @UserId
        AND p.is_deleted = FALSE
        ORDER BY p.created_at DESC;
    ";

            var rows = await _db.QueryAsync(sql, new { UserId = userId });

            var grouped = rows
                .GroupBy(r => (int)r.id)
                .Select(g => new
                {
                    id = g.Key,
                    title = g.First().title,
                    description = g.First().description,
                    status = g.First().status,
                    createdAt = g.First().createdat,

                    media = g
                        .Where(x => x.mediaurl != null) // ✅ LOWERCASE
                        .Select(x => new
                        {
                            id = x.mediaid,            // ✅ LOWERCASE
                            url = x.mediaurl,          // ✅ LOWERCASE
                            type = x.mediatype         // ✅ LOWERCASE
                        })
                        .ToList()
                });
            return grouped;
        }
        public async Task<bool> DeleteUserPostAsync(int postId, int userId)
        {
            var sql = @"
        UPDATE akash.posts
        SET is_deleted = TRUE
        WHERE id = @PostId AND user_id = @UserId;
    ";

            var rows = await _db.ExecuteAsync(sql, new { PostId = postId, UserId = userId });

            return rows > 0;
        }
        public async Task<bool> UpdatePostAsync(int postId, UpdatePostDto dto, int userId)
        {
            // ✅ 1. update post text
            var sql = @"
        UPDATE akash.posts
        SET title = @Title,
            description = @Description
        WHERE id = @PostId AND user_id = @UserId;
    ";

            var rows = await _db.ExecuteAsync(sql, new
            {
                PostId = postId,
                UserId = userId,
                dto.Title,
                dto.Description
            });

            if (rows == 0) return false;

            // 🔥 2. DELETE SELECTED MEDIA
            if (dto.RemovedMediaIds != null && dto.RemovedMediaIds.Any())
            {
                var deleteSql = @"
            DELETE FROM akash.post_media
            WHERE id = ANY(@Ids) AND post_id = @PostId;
        ";

                await _db.ExecuteAsync(deleteSql, new
                {
                    Ids = dto.RemovedMediaIds,
                    PostId = postId
                });
            }

            // 🔥 3. ADD NEW MEDIA
            if (dto.MediaFiles != null && dto.MediaFiles.Any())
            {
                foreach (var file in dto.MediaFiles)
                {
                    var filePath = await _sftpService.UploadFileAsync(file);

                    var ext = Path.GetExtension(file.FileName).ToLower();
                    var type = ext == ".mp4" ? "video" : "image";

                    await SavePostMediaAsync(
                        postId,
                        filePath,
                        type,
                        file.FileName,
                        file.Length
                    );
                }
            }

            return true;
        }

        public async Task<dynamic> GetPostByIdAsync(int id)
        {
            var sql = @"
        SELECT 
            p.id,
            p.user_id AS userId,
            p.title,
            p.description,
            p.author_name AS authorName,
            p.status,
            p.created_at AS createdAt,
            pm.id AS mediaId,
            pm.file_path AS mediaUrl,
            pm.media_type AS mediaType
        FROM akash.posts p
        LEFT JOIN akash.post_media pm 
            ON p.id = pm.post_id
        WHERE p.id = @Id
        AND p.is_deleted = FALSE;
    ";

            var rows = await _db.QueryAsync(sql, new { Id = id });

            var post = rows.FirstOrDefault();
            if (post == null) return null;

            return new
            {
                id = post.id,
                userId = post.userid,
                title = post.title,
                description = post.description,
                authorName = post.authorname,
                status = post.status,
                createdAt = post.createdat,

                media = rows
                    .Where(r => r.mediaurl != null) // 🔥 FIX HERE
                    .Select(r => new {
                        id = r.mediaid,
                        url = r.mediaurl,
                        type = r.mediatype
                    })
                    .ToList()
            };
        }
    }
}
