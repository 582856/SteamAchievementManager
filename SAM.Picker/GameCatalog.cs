using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Xml;

namespace SAM.Picker
{
    internal sealed class GameCatalog
    {
        private readonly string _CatalogPath;
        private readonly string _PriorityPath;
        private Task _Update;

        public GameCatalog(string folder)
        {
            this._CatalogPath = Path.Combine(folder, "games.xml");
            this._PriorityPath = Path.Combine(folder, "priority.txt");
        }

        private static Dictionary<uint, string> Parse(Stream stream)
        {
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 8 * 1024 * 1024,
            });
            if (reader.MoveToContent() != XmlNodeType.Element || reader.Name != "games") throw new XmlException();
            Dictionary<uint, string> games = new();
            while (reader.ReadToFollowing("game"))
            {
                var kind = reader.GetAttribute("type");
                if (!uint.TryParse(reader.ReadString(), out var id) || id == 0) throw new XmlException();
                games[id] = string.IsNullOrEmpty(kind) ? "normal" : kind;
            }
            if (games.Count == 0) throw new XmlException();
            return games;
        }

        public Dictionary<uint, string> Load()
        {
            try
            {
                using var cached = File.OpenRead(this._CatalogPath);
                var games = Parse(cached);
                if (File.GetLastWriteTimeUtc(this._CatalogPath) < DateTime.UtcNow.AddDays(-1)) this.Update();
                return games;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException)
            {
                this.Update();
                using var resource = typeof(GameCatalog).Assembly.GetManifestResourceStream("SAM.Picker.games.xml.gz");
                using var bundled = new GZipStream(resource, CompressionMode.Decompress);
                return Parse(bundled);
            }
        }

        private void Update()
        {
            if (this._Update != null && !this._Update.IsCompleted) return;
            this._Update = Task.Run(async () =>
            {
                try
                {
                    using var client = new HttpClient(new HttpClientHandler
                    {
                        AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                    }) { Timeout = TimeSpan.FromMinutes(3), MaxResponseContentBufferSize = 8 * 1024 * 1024 };
                    var bytes = await client.GetByteArrayAsync("https://gib.me/sam/games.xml");
                    using var stream = new MemoryStream(bytes, false);
                    Parse(stream);
                    Replace(this._CatalogPath, path => File.WriteAllBytes(path, bytes));
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or XmlException or IOException or UnauthorizedAccessException)
                {
                    // A failed background update must leave the last complete catalog usable.
                }
            });
        }

        public IEnumerable<KeyValuePair<uint, string>> Prioritize(Dictionary<uint, string> games)
        {
            string[] previous;
            try { previous = File.ReadAllLines(this._PriorityPath); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { previous = Array.Empty<string>(); }
            foreach (var line in previous)
            {
                if (uint.TryParse(line, out var id) && games.TryGetValue(id, out var kind))
                {
                    games.Remove(id);
                    yield return new(id, kind);
                }
            }
            foreach (var pair in games) yield return pair;
        }

        public void SavePriority(IEnumerable<string> ids)
        {
            Replace(this._PriorityPath, path => File.WriteAllLines(path, ids));
        }

        private static void Replace(string path, Action<string> write)
        {
            var temp = path + "." + Guid.NewGuid().ToString("N");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                try
                {
                    write(temp);
                    if (File.Exists(path)) File.Replace(temp, path, null);
                    else File.Move(temp, path);
                }
                finally { File.Delete(temp); }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
