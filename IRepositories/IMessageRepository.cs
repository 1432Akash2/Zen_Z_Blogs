
using System.Collections.Generic;
using System.Threading.Tasks;
using Zen_Z_Blogs.Models;
namespace Zen_Z_Blogs.IRepositories
{


    public interface IMessageRepository
    {
        Task<IEnumerable<ChatMessage>> GetMessages(int user1, int user2);
        Task SaveMessage(ChatMessage message);
        Task DeleteMessages(int user1, int user2);
    }
}
