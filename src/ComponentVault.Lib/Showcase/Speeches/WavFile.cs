using System.Buffers.Binary;
using System.Text;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.wavfile
/// <summary>O som cru de um WAV de 16 bits. O reconhecedor quer só as amostras, sem o cabeçalho, e precisa saber o ritmo e os canais.</summary>
public sealed record WavFile(byte[] Samples, int Rate, int Channels)
{
    public TimeSpan Length => TimeSpan.FromSeconds(Samples.Length / 2.0 / Channels / Rate);

    /// <summary>Nulo quando não é um WAV de 16 bits.</summary>
    public static WavFile? Read(byte[] file)
    {
        if (file.Length < 12 || Tag(file, 0) != "RIFF" || Tag(file, 8) != "WAVE") return null;
        int rate = 0, channels = 0;
        // As partes vêm em qualquer ordem, e gravadores põem outras no meio (título, data).
        for (long at = 12; at + 8 <= file.Length;)
        {
            var start = (int)at;
            var size = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(start + 4));
            if (Tag(file, start) == "fmt " && size >= 16 && start + 24 <= file.Length)
            {
                var format = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(start + 8));
                channels = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(start + 10));
                rate = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(start + 12));
                var bits = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(start + 22));
                if (format is not (1 or 0xFFFE) || bits != 16 || channels is 0 or > 2 || rate is < 8000 or > 48000) return null;
            }
            else if (Tag(file, start) == "data")
            {
                // Gravação interrompida declara mais som do que tem.
                return rate == 0 ? null : new WavFile(file[(start + 8)..(int)Math.Min(file.Length, at + 8 + size)], rate, channels);
            }

            at += 8 + size + size % 2;
        }

        return null;
    }

    private static string Tag(byte[] file, int at) => Encoding.ASCII.GetString(file, at, 4);
}
// /snippet:control.wavfile
