using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Exceptions
{
    public class GameNotFoundException : NzbDroneException
    {
        public int TvdbGameId { get; set; }

        public GameNotFoundException(int tvdbGameId)
            : base(string.Format("Game with tvdbid {0} was not found, it may have been removed from TheTVDB.", tvdbGameId))
        {
            TvdbGameId = tvdbGameId;
        }

        public GameNotFoundException(int tvdbGameId, string message, params object[] args)
            : base(message, args)
        {
            TvdbGameId = tvdbGameId;
        }

        public GameNotFoundException(int tvdbGameId, string message)
            : base(message)
        {
            TvdbGameId = tvdbGameId;
        }
    }
}
