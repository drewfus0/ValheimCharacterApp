using System;
using System.IO;
using System.Text;

namespace ValheimCharacterApp.Services;

/// <summary>
/// Binary reader mirroring Valheim's internal ZPackage stream format.
/// Supports 7-bit encoded string lengths, little-endian primitives, and byte arrays.
/// </summary>
public sealed class ZPackage : IDisposable
{
    private readonly MemoryStream _stream;
    private readonly BinaryReader _reader;

    public ZPackage(byte[] data)
    {
        _stream = new MemoryStream(data);
        _reader = new BinaryReader(_stream, Encoding.UTF8);
    }

    public long Position
    {
        get => _stream.Position;
        set => _stream.Position = value;
    }

    public long Length => _stream.Length;

    public bool HasMoreBytes => _stream.Position < _stream.Length;

    public bool ReadBool() => _reader.ReadBoolean();

    public byte ReadByte() => _reader.ReadByte();

    public sbyte ReadSByte() => _reader.ReadSByte();

    public short ReadShort() => _reader.ReadInt16();

    public ushort ReadUShort() => _reader.ReadUInt16();

    public int ReadInt() => _reader.ReadInt32();

    public uint ReadUInt() => _reader.ReadUInt32();

    public long ReadLong() => _reader.ReadInt64();

    public ulong ReadULong() => _reader.ReadUInt64();

    public float ReadSingle() => _reader.ReadSingle();

    public double ReadDouble() => _reader.ReadDouble();

    /// <summary>
    /// Reads a 7-bit length encoded UTF-8 string (matching Unity / Valheim ZPackage.ReadString).
    /// </summary>
    public string ReadString()
    {
        if (!HasMoreBytes) return string.Empty;

        int length = 0;
        int shift = 0;
        while (HasMoreBytes)
        {
            byte b = _reader.ReadByte();
            length |= (b & 0x7F) << shift;
            if ((b & 0x80) == 0) break;
            shift += 7;
        }

        if (length <= 0) return string.Empty;
        if (length > _stream.Length - _stream.Position) length = (int)(_stream.Length - _stream.Position);

        byte[] bytes = _reader.ReadBytes(length);
        return Encoding.UTF8.GetString(bytes);
    }

    /// <summary>
    /// Reads a 7-bit encoded integer count (matching ZPackage.ReadNumItems).
    /// </summary>
    public int ReadNumItems()
    {
        if (!HasMoreBytes) return 0;
        int count = 0;
        int shift = 0;
        while (HasMoreBytes)
        {
            byte b = _reader.ReadByte();
            count |= (b & 0x7F) << shift;
            if ((b & 0x80) == 0) break;
            shift += 7;
        }
        return count;
    }

    /// <summary>
    /// Reads an int32 length-prefixed byte array.
    /// </summary>
    public byte[] ReadByteArray()
    {
        int length = ReadInt();
        if (length <= 0) return Array.Empty<byte>();
        if (length > _stream.Length - _stream.Position) length = (int)(_stream.Length - _stream.Position);
        return _reader.ReadBytes(length);
    }

    public byte[] ReadBytes(int count)
    {
        if (count <= 0) return Array.Empty<byte>();
        if (count > _stream.Length - _stream.Position) count = (int)(_stream.Length - _stream.Position);
        return _reader.ReadBytes(count);
    }

    public (float X, float Y, float Z) ReadVector3()
    {
        float x = ReadSingle();
        float y = ReadSingle();
        float z = ReadSingle();
        return (x, y, z);
    }

    public (int X, int Y) ReadVector2i()
    {
        int x = ReadInt();
        int y = ReadInt();
        return (x, y);
    }

    public void Dispose()
    {
        _reader.Dispose();
        _stream.Dispose();
    }
}
