using System.Linq;
using System.Net;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Custom;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests
{
    [TestFixture]
    public class CustomImportFixture : CoreTest<CustomImport>
    {
        [Test]
        public void should_read_the_igdb_ids_of_the_list()
        {
            const string json = "[{\"title\": \"Chrono Trigger\", \"igdbId\": 1802}, {\"igdbId\": 7346}]";

            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Get(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader { ContentType = "application/json" }, Encoding.UTF8.GetBytes(json), HttpStatusCode.OK));

            Mocker.SetConstant<ICustomImportProxy>(Mocker.Resolve<CustomImportProxy>());
            Subject.Definition = new ImportListDefinition { Id = 1, Settings = new CustomSettings { BaseUrl = "http://localhost" } };

            Subject.Fetch().Games.Select(g => (g.IgdbId, g.Title)).Should().Equal((1802, "Chrono Trigger"), (7346, "IgdbId: 7346"));
        }
    }
}
