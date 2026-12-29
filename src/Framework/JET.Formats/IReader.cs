using JET.Sources;

namespace JET.Formats;

public interface IReader
{
    Source Read(Stream file);
}
