using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications
{
    public class SeriesAddMessage
    {
        public string Message { get; set; }
        public Game Series { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }
}
