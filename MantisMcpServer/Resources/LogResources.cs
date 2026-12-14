using System.ComponentModel;
using ModelContextProtocol.Server;

namespace MantisMcpServer.Resources
{
    [McpServerResourceType]
    public static class LogResources
    {
        [McpServerResource(UriTemplate = "mantis://logs/latest", Name = "Latest Server Logs", MimeType = "text/plain")]
        [Description("Reads the last 200 lines from the latest MantisBT MCP Server log file for troubleshooting.")]
        public static string GetLatestLogs()
        {
            var logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "mantisbt-mcp",
                "logs");

            return ReadLatestLogsFromDirectory(logDir, maxLines: 200);
        }

        public static string ReadLatestLogsFromDirectory(string logDir, int maxLines = 200)
        {
            if (!Directory.Exists(logDir))
            {
                return $"Log directory not found: {logDir}";
            }

            var latestFile = new DirectoryInfo(logDir)
                .GetFiles("server*.log")
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .FirstOrDefault();

            if (latestFile == null)
            {
                return $"No log files found in {logDir}";
            }

            using var stream = new FileStream(latestFile.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            var lines = new Queue<string>(maxLines);
            while (reader.ReadLine() is { } line)
            {
                if (lines.Count == maxLines)
                {
                    lines.Dequeue();
                }
                lines.Enqueue(line);
            }

            return $"=== {latestFile.Name} (last {lines.Count} lines) ===\n" + string.Join(Environment.NewLine, lines);
        }
    }
}
