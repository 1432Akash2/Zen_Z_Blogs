using Dapper;
using System.Data;
using Zen_Z_Blogs.IRepositories;
using Zen_Z_Blogs.Models;

public class MessageRepository : IMessageRepository
{
    private readonly IDbConnection _db;

    public MessageRepository(IDbConnection db)
    {
        _db = db;
    }

    public async Task<IEnumerable<ChatMessage>> GetMessages(int user1, int user2)
    {
        var sql = @"
        SELECT 
            id,
            sender_id AS Sender_Id,
            receiver_id AS Receiver_Id,
            message AS MessageText,
            is_read AS Is_Read,
            sent_at AS Sent_At
        FROM chat_messages
        WHERE 
            (sender_id = @user1 AND receiver_id = @user2)
            OR
            (sender_id = @user2 AND receiver_id = @user1)
        ORDER BY sent_at ASC";

        return await _db.QueryAsync<ChatMessage>(sql, new { user1, user2 });
    }
    public async Task SaveMessage(ChatMessage message)
    {
        var sql = @"
            INSERT INTO chat_messages 
            (sender_id, receiver_id, message, is_read, sent_at)
            VALUES 
            (@Sender_Id, @Receiver_Id, @MessageText, @Is_Read, @Sent_At)";

        await _db.ExecuteAsync(sql, message);
    }

    public async Task DeleteMessages(int user1, int user2)
    {
        var sql = @"
            DELETE FROM chat_messages
            WHERE 
                (sender_id = @user1 AND receiver_id = @user2)
                OR
                (sender_id = @user2 AND receiver_id = @user1)";

        await _db.ExecuteAsync(sql, new { user1, user2 });
    }
}   