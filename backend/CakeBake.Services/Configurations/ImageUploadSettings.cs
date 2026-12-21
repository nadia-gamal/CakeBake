namespace CakeBake.Configurations
{
    public class ImageUploadSettings
    {
        public long MaxFileSizeBytes { get; set; } = 2097152;
        public string[] AllowedExtensions { get; set; } = [".jpg", ".jpeg", ".png", ".webp"];
    }
}
