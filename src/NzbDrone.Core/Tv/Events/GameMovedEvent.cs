using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class GameMovedEvent : IEvent
    {
        public Game Game { get; set; }
        public string SourcePath { get; set; }
        public string DestinationPath { get; set; }

        public GameMovedEvent(Game series, string sourcePath, string destinationPath)
        {
            Game = series;
            SourcePath = sourcePath;
            DestinationPath = destinationPath;
        }
    }
}
