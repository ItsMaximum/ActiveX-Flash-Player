using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using SharpCompress.Compressors.LZMA;

namespace swfexe
{
    // A game, which is either a file or baked into the exe.
    public class SWF
    {
        private readonly string name;
        private readonly bool baked;
        private bool loaded = false;

        // Null if the game just starts from the beginning.
        public int? StartFrame { get; }

        // These are only known after calling Load.
        public string FilePath { get; private set; }
        public Size Size { get; private set; }

        // A file, or the name of a game that is baked in.
        public SWF(string name, bool baked = false, int? startFrame = null)
        {
            this.name = name;
            this.baked = baked;
            StartFrame = startFrame;
        }

        // The games baked in at build time (see Games.props), or an empty array if there are none.
        public static SWF[] GetBakedGames()
        {
            List<SWF> games = new List<SWF>();
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("swfexe.games.txt"))
            {
                if (stream != null)
                {
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            string[] parts = line.Split(new[] { '|' }, 2);
                            games.Add(new SWF(parts[1], true, int.Parse(parts[0])));
                        }
                    }
                }
            }
            return games.ToArray();
        }

        // Has to be called before the game is opened. Throws an exception if that isn't possible.
        public void Load()
        {
            if (loaded)
            {
                return;
            }
            if (baked)
            {
                // Flash can only open files
                FilePath = Path.Combine(Path.GetTempPath(), name);
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("swfexe." + name))
                using (FileStream file = File.Create(FilePath))
                {
                    stream.CopyTo(file);
                }
            }
            else
            {
                FilePath = Path.GetFullPath(name);
            }
            Size = ReadSize();
            loaded = true;
        }

        // Only unpacks the start of the file, since the whole game can take half a second.
        private Size ReadSize()
        {
            using (FileStream file = File.OpenRead(FilePath))
            using (Stream content = Unpack(file))
            {
                int current = 0;
                int bitsLeft = 0;
                int readNumber(int bits)
                {
                    int number = 0;
                    for (int i = 0; i < bits; i++)
                    {
                        if (bitsLeft == 0)
                        {
                            current = content.ReadByte();
                            bitsLeft = 8;
                            if (current == -1)
                            {
                                throw new EndOfStreamException();
                            }
                        }
                        bitsLeft--;
                        number = (number << 1) | ((current >> bitsLeft) & 1);
                    }
                    return number;
                }

                // The edges of the picture in 1/20 pixels, after 5 bits that say how long these numbers are.
                int length = readNumber(5);
                int readEdge() => readNumber(length) << (32 - length) >> (32 - length); // Can be negative
                int left = readEdge(), right = readEdge(), top = readEdge(), bottom = readEdge();
                return new Size((right - left) / 20, (bottom - top) / 20);
            }
        }

        // The contents of an SWF file after the 8 bytes it starts with. The first letter is the type of compression.
        private static Stream Unpack(FileStream file)
        {
            BinaryReader reader = new BinaryReader(file);
            string signature = Encoding.ASCII.GetString(reader.ReadBytes(3));
            reader.ReadBytes(5); // Flash version and file size
            switch (signature)
            {
                case "FWS":
                    return file;
                case "CWS":
                    reader.ReadBytes(2); // The zlib header, which DeflateStream doesn't expect
                    return new DeflateStream(file, CompressionMode.Decompress);
                case "ZWS":
                    reader.ReadBytes(4); // Compressed size
                    return new LzmaStream(reader.ReadBytes(5), file);
                default:
                    throw new InvalidDataException(file.Name + " is not a Flash file.");
            }
        }
    }
}
