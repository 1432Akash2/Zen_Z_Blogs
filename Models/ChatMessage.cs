namespace Zen_Z_Blogs.Models
{
    public class ChatMessage   
    {
        public int Id { get; set; }
        public int Sender_Id { get; set; }
        public int Receiver_Id { get; set; }
        public string MessageText { get; set; }
        public bool Is_Read { get; set; }
        public DateTime Sent_At { get; set; }
    }
}