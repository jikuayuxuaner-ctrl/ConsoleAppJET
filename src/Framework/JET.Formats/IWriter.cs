using JET.Papers;

namespace JET.Formats;

public interface IWriter
{
    void Write(Paper paper, Stream destination);
}
