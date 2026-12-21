namespace CakeBake.Exceptions
{
    public sealed class ImageUploadFailedException : Exception
    {
        public ImageUploadFailedException(string message)
            : base(message)
        {
        }
    }
}
