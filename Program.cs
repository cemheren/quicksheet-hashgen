using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace QuickSheetHashgen;

class Program
{
    static void Main(string[] args)
    {
        // QuickSheet extension protocol: read JSON lines from stdin, write JSON lines to stdout
        using var reader = new StreamReader(Console.OpenStandardInput());
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            try
            {
                var request = JsonSerializer.Deserialize<ExtensionRequest>(line);
                if (request == null) continue;

                var result = ProcessRequest(request.Content ?? "");
                var response = new ExtensionResponse { Content = result };
                Console.WriteLine(JsonSerializer.Serialize(response));
                Console.Out.Flush();
            }
            catch (Exception ex)
            {
                var error = new ExtensionResponse { Content = $"Error: {ex.Message}" };
                Console.WriteLine(JsonSerializer.Serialize(error));
                Console.Out.Flush();
            }
        }
    }

    static string ProcessRequest(string input)
    {
        // Parse: "<algorithm> <text-or-path>"
        var trimmed = input.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return "Usage: hash: <algo> <text|filepath>  (algo: md5, sha1, sha256, sha512, crc32)";

        var spaceIdx = trimmed.IndexOf(' ');
        if (spaceIdx < 0)
            return "Usage: hash: <algo> <text|filepath>  (algo: md5, sha1, sha256, sha512, crc32)";

        var algo = trimmed[..spaceIdx].ToLowerInvariant();
        var data = trimmed[(spaceIdx + 1)..].Trim();

        if (string.IsNullOrEmpty(data))
            return "Provide text or a file path to hash";

        // Determine source bytes: file path or raw text
        byte[] sourceBytes;
        bool isFile = false;

        if (File.Exists(data))
        {
            try
            {
                sourceBytes = File.ReadAllBytes(data);
                isFile = true;
            }
            catch
            {
                sourceBytes = Encoding.UTF8.GetBytes(data);
            }
        }
        else
        {
            sourceBytes = Encoding.UTF8.GetBytes(data);
        }

        var hash = ComputeHash(algo, sourceBytes);
        if (hash == null)
            return $"Unknown algorithm '{algo}'. Use: md5, sha1, sha256, sha512, crc32";

        var prefix = isFile ? "file" : "text";
        return $"{algo.ToUpperInvariant()}: {hash}";
    }

    static string? ComputeHash(string algorithm, byte[] data)
    {
        return algorithm switch
        {
            "md5" => Convert.ToHexStringLower(MD5.HashData(data)),
            "sha1" => Convert.ToHexStringLower(SHA1.HashData(data)),
            "sha256" => Convert.ToHexStringLower(SHA256.HashData(data)),
            "sha512" => Convert.ToHexStringLower(SHA512.HashData(data)),
            "crc32" => ComputeCrc32(data),
            _ => null
        };
    }

    static string ComputeCrc32(byte[] data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
            {
                if ((crc & 1) != 0)
                    crc = (crc >> 1) ^ 0xEDB88320;
                else
                    crc >>= 1;
            }
        }
        return (~crc).ToString("x8");
    }
}

record ExtensionRequest
{
    public string? Content { get; init; }
}

record ExtensionResponse
{
    public string? Content { get; init; }
}
