using Renci.SshNet;
namespace Zen_Z_Blogs.Services
{
    public class SftpService
    {
        private readonly string _host;
        private readonly string _username;
        private readonly string _password;
        private readonly string _baseUrl;   

        public SftpService(IConfiguration config)
        {
            _host = config["Sftp:Host"];
            _username = config["Sftp:Username"];
            _password = config["Sftp:Password"];
            _baseUrl = config["Sftp:BaseUrl"];
        }

        public async Task<string> UploadFileAsync(IFormFile file)
        {
            using var client = new SftpClient(_host, _username, _password);
            client.Connect();

            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            var remotePath = "/uploads/" + fileName;

            using var stream = file.OpenReadStream();
            if (!client.IsConnected)
                throw new Exception("SFTP connection failed");

            if (!client.Exists("/uploads"))
                client.CreateDirectory("/uploads");
            await Task.Run(() => client.UploadFile(stream, remotePath));

            client.Disconnect();

            // 👉 Public URL (depends on your server setup)
            return _baseUrl.TrimEnd('/') + "/" + fileName;
        }
    }
}
