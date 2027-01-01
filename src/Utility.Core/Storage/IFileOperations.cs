using Utility.Core.Models;

namespace Utility.Core.Storage;

public interface IFileOperations
{
    FilePropertiesSummary GetProperties(string filePath);
    void MoveToRecycleBin(string filePath);
}
