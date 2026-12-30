using System;
using System.Net;
using NzbDrone.Core.Exceptions;

namespace NzbDrone.Core.MetadataSource.Igdb;

public class IgdbException : NzbDroneClientException
{
    public IgdbException(string message)
        : base(HttpStatusCode.ServiceUnavailable, message)
    {
    }

    public IgdbException(string message, Exception innerException, params object[] args)
        : base(HttpStatusCode.ServiceUnavailable, message, innerException, args)
    {
    }
}
