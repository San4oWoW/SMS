using System.Text;

namespace Sms.Test.ConsoleApp.Infrastructure;

public sealed class TeeTextWriter : TextWriter
{
    private readonly TextWriter _primaryWriter;
    private readonly TextWriter _secondaryWriter;

    public TeeTextWriter(TextWriter primaryWriter, TextWriter secondaryWriter)
    {
        _primaryWriter = primaryWriter;
        _secondaryWriter = secondaryWriter;
    }

    public override Encoding Encoding => _primaryWriter.Encoding;

    public override void Write(char value)
    {
        _primaryWriter.Write(value);
        _secondaryWriter.Write(value);
    }

    public override void Write(string? value)
    {
        _primaryWriter.Write(value);
        _secondaryWriter.Write(value);
    }

    public override void Write(char[] buffer, int index, int count)
    {
        _primaryWriter.Write(buffer, index, count);
        _secondaryWriter.Write(buffer, index, count);
    }

    public override void WriteLine()
    {
        _primaryWriter.WriteLine();
        _secondaryWriter.WriteLine();
    }

    public override void WriteLine(string? value)
    {
        _primaryWriter.WriteLine(value);
        _secondaryWriter.WriteLine(value);
    }

    public override void Flush()
    {
        _primaryWriter.Flush();
        _secondaryWriter.Flush();
    }
}
