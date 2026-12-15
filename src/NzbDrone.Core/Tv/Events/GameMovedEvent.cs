using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameMovedEvent : IEvent
    {
        public Game Series { get; set; }
        public string SourcePath { get; set; }
        public string DestinationPath { get; set; }

        public GameMovedEvent(Game series, string sourcePath, string destinationPath)
        {
            Series = series;
            SourcePath = sourcePath;
            DestinationPath = destinationPath;
        }
    }
}
