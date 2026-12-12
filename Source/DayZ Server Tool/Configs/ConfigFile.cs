using System.Text;

namespace DayZ_Server_Tool
{
    /// <summary>A server config file that keeps its encoding and line endings when saved.</summary>
    public sealed class ConfigFile
    {
        private Encoding _encoding;
        private readonly string _newLine;

        public string Path { get; }
        public string Text { get; private set; } // uses CRLF, which the editor needs
        public DateTime WrittenAt { get; private set; }

        public bool ChangedOnDisk => File.Exists(Path) && File.GetLastWriteTimeUtc(Path) != WrittenAt;

        private ConfigFile(string path, Encoding encoding, string newLine, string text)
        {
            Path = path;
            _encoding = encoding;
            _newLine = newLine;
            Text = text;
            WrittenAt = File.GetLastWriteTimeUtc(path);
        }

        public static ConfigFile Load(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            bool hasBom = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
            Encoding encoding = new UTF8Encoding(hasBom, throwOnInvalidBytes: true);

            string text;
            try
            {
                text = encoding.GetString(bytes, hasBom ? 3 : 0, bytes.Length - (hasBom ? 3 : 0));
            }
            catch (DecoderFallbackException)
            {
                encoding = Encoding.Latin1; // an older encoding: this keeps every byte as it was
                text = encoding.GetString(bytes);
            }

            string newLine = text.Contains("\r\n") || !text.Contains('\n') ? "\r\n" : "\n";
            return new ConfigFile(path, encoding, newLine, text.ReplaceLineEndings("\r\n"));
        }

        /// <summary>Saves the text, keeping the previous version next to it as .bak.</summary>
        public void Save(string text)
        {
            // Characters the old encoding cannot hold need UTF-8
            if (_encoding.Equals(Encoding.Latin1) && text.Any(c => c > 255)) _encoding = new UTF8Encoding(false);

            if (File.Exists(Path)) File.Copy(Path, Path + ".bak", overwrite: true);
            File.WriteAllText(Path, text.ReplaceLineEndings(_newLine), _encoding);

            Text = text;
            WrittenAt = File.GetLastWriteTimeUtc(Path);
        }
    }
}
