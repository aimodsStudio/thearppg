using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace ThearPPG
{
    // Свой минимальный ZIP-ридер: в игре может не быть System.IO.Compression.dll с ZipArchive.
    internal static class Zip
    {
        private const int MaxFile = 64 * 1024 * 1024;

        public static Dictionary<string, byte[]> Read(byte[] z)
        {
            int end = z.Length - 22;
            while (end >= 0 && BitConverter.ToUInt32(z, end) != 0x06054b50) end--;
            if (end < 0) throw new InvalidDataException("это не ZIP-архив");

            var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            int count = BitConverter.ToUInt16(z, end + 10);
            int p = BitConverter.ToInt32(z, end + 16);

            for (int i = 0; i < count; i++)
            {
                if (BitConverter.ToUInt32(z, p) != 0x02014b50) throw new InvalidDataException("повреждён архив");
                int flags = BitConverter.ToUInt16(z, p + 8);
                int method = BitConverter.ToUInt16(z, p + 10);
                int packed = BitConverter.ToInt32(z, p + 20);
                int size = BitConverter.ToInt32(z, p + 24);
                int nameLen = BitConverter.ToUInt16(z, p + 28);
                int skip = BitConverter.ToUInt16(z, p + 30) + BitConverter.ToUInt16(z, p + 32);
                int local = BitConverter.ToInt32(z, p + 42);
                string name = Encoding.UTF8.GetString(z, p + 46, nameLen);
                p += 46 + nameLen + skip;

                if (name.EndsWith("/") || name.EndsWith("\\")) continue;
                if ((flags & 1) != 0 || (method != 0 && method != 8)) throw new InvalidDataException("неподдерживаемое сжатие или пароль: " + name);
                if (size < 0 || size > MaxFile) throw new InvalidDataException("слишком большой файл: " + name);

                int data = local + 30 + BitConverter.ToUInt16(z, local + 26) + BitConverter.ToUInt16(z, local + 28);
                var result = new byte[size];
                Stream source = new MemoryStream(z, data, packed);
                if (method == 8) source = new DeflateStream(source, CompressionMode.Decompress);
                using (source)
                {
                    for (int done = 0, n; done < size; done += n)
                        if ((n = source.Read(result, done, size - done)) == 0) throw new InvalidDataException("обрезан файл: " + name);
                }
                files[name] = result;
            }
            return files;
        }
    }
}
