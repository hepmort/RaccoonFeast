using System;

namespace RaccoonFeast
{
    public static class UniqueIdUtility
    {
        public static string CreateId(string prefix = "id")
        {
            string cleanPrefix = string.IsNullOrWhiteSpace(prefix) ? "id" : prefix.Trim().ToLowerInvariant();
            return $"{cleanPrefix}_{Guid.NewGuid():N}";
        }
    }
}