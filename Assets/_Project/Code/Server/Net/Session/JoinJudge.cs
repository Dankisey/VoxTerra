using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.Net.Session;

namespace _Project.Code.Server.Net.Session
{
    // Version checks come first: a client built from other code cannot be trusted to send valid profile data.
    public sealed class JoinJudge
    {
        private readonly NicknameRules _nicknames;
        private readonly ProfileIdRules _profileIds;

        public JoinJudge(NicknameRules nicknames, ProfileIdRules profileIds)
        {
            _nicknames = nicknames;
            _profileIds = profileIds;
        }

        public JoinRejection Judge(in JoinRequestMessage request, in JoinRequirements requirements, ConnectedPlayers players, bool isHostClient)
        {
            if (request.BuildVersion != requirements.BuildVersion)
                return JoinRejection.BuildVersion;

            if (request.SchemaFingerprint != requirements.SchemaFingerprint)
                return JoinRejection.ReplicationSchema;

            if (request.CombatContentHash != requirements.CombatContentHash)
                return JoinRejection.CombatContent;

            if (_profileIds.IsValid(request.ProfileId) == false)
                return JoinRejection.InvalidProfile;

            if (_nicknames.IsValid(request.Nickname) == false)
                return JoinRejection.InvalidNickname;

            bool isLockedOut = requirements.IsOpen == false && isHostClient == false;

            if (isLockedOut)
                return JoinRejection.SessionNotOpen;

            if (players.IsOnline(request.ProfileId))
                return JoinRejection.AlreadyConnected;

            if (players.Count >= requirements.MaxPlayers)
                return JoinRejection.ServerFull;

            return JoinRejection.None;
        }
    }
}
