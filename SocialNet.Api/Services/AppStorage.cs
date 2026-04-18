namespace SocialNet.Api.Services
{
    public class AppStorage
    {
        public string RootPath { get; }
        public string UploadsPath { get; }
        public string AvatarsPath { get; }

        public AppStorage(string rootPath)
        {
            RootPath = rootPath;

            // Папка для картинок до постів: AppData/uploads
            UploadsPath = Path.Combine(rootPath, "uploads");

            // Папка для аватарів: AppData/avatars
            AvatarsPath = Path.Combine(rootPath, "avatars");

            // Створюємо папки, якщо їх немає
            if (!Directory.Exists(UploadsPath)) Directory.CreateDirectory(UploadsPath);
            if (!Directory.Exists(AvatarsPath)) Directory.CreateDirectory(AvatarsPath);
        }
    }
}