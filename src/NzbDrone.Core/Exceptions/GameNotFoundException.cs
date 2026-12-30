using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Exceptions
{
    public class GameNotFoundException : NzbDroneException
    {
        public int IgdbId { get; }

        public GameNotFoundException(int igdbId, string message)
            : base(message)
        {
            IgdbId = igdbId;
        }
    }
}
