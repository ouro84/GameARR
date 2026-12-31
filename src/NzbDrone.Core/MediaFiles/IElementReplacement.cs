using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    // The part of a replacement that concerns the previous game. It frames the arrival of the new one:
    // the new game is complete before Remove, and has its final name before Confirm.
    public interface IElementReplacement
    {
        IReadOnlyCollection<string> Paths { get; }
        void Remove();
        void Confirm();
    }
}
