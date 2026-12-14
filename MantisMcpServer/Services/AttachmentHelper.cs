namespace MantisMcpServer.Services
{
    public static class AttachmentHelper
    {
        private static readonly Dictionary<string, string> ExtensionMimeTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".gif"] = "image/gif",
            [".webp"] = "image/webp",
            [".svg"] = "image/svg+xml",
            [".pdf"] = "application/pdf",
            [".txt"] = "text/plain",
            [".log"] = "text/plain",
            [".md"] = "text/markdown",
            [".csv"] = "text/csv",
            [".json"] = "application/json",
            [".xml"] = "application/xml",
            [".html"] = "text/html",
            [".zip"] = "application/zip",
            [".gz"] = "application/gzip",
            [".doc"] = "application/msword",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xls"] = "application/vnd.ms-excel",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        };

        public static string InferMimeType(string fileNameOrPath)
        {
            var ext = Path.GetExtension(fileNameOrPath);
            if (!string.IsNullOrEmpty(ext) && ExtensionMimeTypes.TryGetValue(ext, out var mime))
            {
                return mime;
            }
            return "application/octet-stream";
        }

        public static async Task<(string Name, string MimeType, byte[] Content)> ReadFromPathAsync(
            string filePath,
            string? overrideName = null,
            string? overrideMimeType = null)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path cannot be empty.", nameof(filePath));
            }
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Attachment file not found: '{filePath}'.", filePath);
            }

            var content = await File.ReadAllBytesAsync(filePath);
            var name = string.IsNullOrWhiteSpace(overrideName) ? Path.GetFileName(filePath) : overrideName;
            var mimeType = string.IsNullOrWhiteSpace(overrideMimeType) ? InferMimeType(name) : overrideMimeType;
            return (name, mimeType, content);
        }

        public static async Task<(string SavedPath, int Bytes)> SaveToPathAsync(byte[] content, string outputPath)
        {
            var fullPath = Path.GetFullPath(outputPath);
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            await File.WriteAllBytesAsync(fullPath, content);
            return (fullPath, content.Length);
        }

        public static async Task<(string Name, string MimeType, byte[] Content)> ResolveUploadInputAsync(
            string? name,
            string? fileType,
            string? contentBase64,
            string? filePath)
        {
            if (!string.IsNullOrWhiteSpace(filePath))
            {
                return await ReadFromPathAsync(filePath, name, fileType);
            }

            if (string.IsNullOrWhiteSpace(contentBase64))
            {
                throw new ArgumentException("Provide either 'file_path' or 'content_base64'.");
            }
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("'name' is required when uploading via 'content_base64'.");
            }

            var resolvedMime = string.IsNullOrWhiteSpace(fileType) ? InferMimeType(name) : fileType;
            var content = Convert.FromBase64String(contentBase64);
            return (name, resolvedMime, content);
        }
    }
}
