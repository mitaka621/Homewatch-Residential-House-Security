using Homewatch.Contracts.Constants;

namespace Homewatch.Contracts.Models
{
    public class RemoteStorageSettingsModel
    {
        public int ParallelCopiesPerShare { get; set; } = SystemSettingsDefaults.ParallelCopiesPerShare;
    }
}
