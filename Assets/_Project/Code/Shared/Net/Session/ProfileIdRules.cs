using System;

namespace _Project.Code.Shared.Net.Session
{
    public sealed class ProfileIdRules
    {
        public const string FORMAT = "N";

        public string Create()
        {
            return Guid.NewGuid().ToString(FORMAT);
        }

        public bool IsValid(string profileId)
        {
            return Guid.TryParseExact(profileId, FORMAT, out Guid parsed) && parsed != Guid.Empty;
        }
    }
}
