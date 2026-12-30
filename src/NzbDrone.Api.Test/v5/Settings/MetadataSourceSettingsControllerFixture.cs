using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;
using NLog;
using NLog.Config;
using NLog.Targets;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Http;
using NzbDrone.Common.Http.Dispatchers;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Common.Options;
using NzbDrone.Common.Serializer;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource.Igdb;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Settings;

namespace NzbDrone.Api.Test.v5.Settings;

// Runs the real settings, keys, token and HttpClient classes: only the database and Twitch are fake.
[TestFixture]
public class MetadataSourceSettingsControllerFixture : TestBase
{
    private const string PrivateValue = "********";
    private const string ClientId = "theclientid";
    private const string ClientSecret = "theclientsecret";
    private const string NewSecret = "thenewsecret";

    private Dictionary<string, string> _database;
    private IgdbOptions _environment;
    private FakeTwitch _twitch;
    private ConfigService _configService;
    private IgdbKeysProvider _keysProvider;
    private IgdbTokenProvider _tokenProvider;
    private MetadataSourceSettingsController _controller;

    [SetUp]
    public void Setup()
    {
        _database = new Dictionary<string, string>();
        _environment = new IgdbOptions();
        _twitch = new FakeTwitch();

        var repository = new Mock<IConfigRepository>();
        repository.Setup(r => r.All())
            .Returns(() => _database.Select(c => new Config { Key = c.Key, Value = c.Value }).ToList());
        repository.Setup(r => r.Upsert(It.IsAny<string>(), It.IsAny<string>()))
            .Callback<string, string>((key, value) => _database[key] = value);

        Mocker.SetConstant(repository.Object);
        Mocker.GetMock<IOptions<IgdbOptions>>().SetupGet(o => o.Value).Returns(_environment);
        Mocker.GetMock<ILocalizationService>()
            .Setup(s => s.GetLocalizedString(It.IsAny<string>()))
            .Returns<string>(key => key);

        _configService = Mocker.Resolve<ConfigService>();
        Mocker.SetConstant<IConfigService>(_configService);
        Mocker.SetConstant<IHttpClient>(new HttpClient([], Mocker.Resolve<ICacheManager>(), Mocker.GetMock<IRateLimitService>().Object, _twitch, TestLogger));

        _keysProvider = Mocker.Resolve<IgdbKeysProvider>();
        Mocker.SetConstant<IIgdbKeysProvider>(_keysProvider);
        _tokenProvider = Mocker.Resolve<IgdbTokenProvider>();
        Mocker.SetConstant<IIgdbTokenProvider>(_tokenProvider);
        Mocker.SetConstant<IIgdbKeysTester>(Mocker.Resolve<IgdbKeysTester>());

        _controller = Mocker.Resolve<MetadataSourceSettingsController>();
        _controller.Url = Mock.Of<IUrlHelper>();
    }

    private void GivenSavedKeys()
    {
        _configService.IgdbClientId = ClientId;
        _configService.IgdbClientSecret = ClientSecret;
    }

    private MetadataSourceSettingsResource Read()
    {
        return _controller.GetConfig().Value;
    }

    private MetadataSourceSettingsResource Save(MetadataSourceSettingsResource resource)
    {
        return ((Accepted<MetadataSourceSettingsResource>)_controller.SaveSettings(resource).Result).Value;
    }

    private static MetadataSourceSettingsResource Form(string clientId, string clientSecret)
    {
        return new MetadataSourceSettingsResource { Id = 1, IgdbClientId = clientId, IgdbClientSecret = clientSecret };
    }

    // The failures that SonarrErrorPipeline writes to the response
    private List<string> TestFailures(MetadataSourceSettingsResource resource)
    {
        var exception = Assert.Throws<ValidationException>(() => _controller.Test(resource));

        return exception.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}").ToList();
    }

    [Test]
    public void should_say_that_a_secret_exists_without_giving_it()
    {
        GivenSavedKeys();

        var resource = Read();

        resource.IgdbClientId.Should().Be(ClientId);
        resource.IgdbClientSecret.Should().Be(PrivateValue);
        STJson.ToJson(resource).Should().NotContain(ClientSecret);
    }

    [Test]
    public void should_say_that_there_is_no_secret()
    {
        Read().IgdbClientSecret.Should().BeEmpty();
    }

    [Test]
    public void should_save_the_keys_without_the_spaces_of_a_paste()
    {
        var saved = Save(Form($" {ClientId}\n", $"\t{ClientSecret} "));

        _configService.IgdbClientId.Should().Be(ClientId);
        _configService.IgdbClientSecret.Should().Be(ClientSecret);
        saved.IgdbClientSecret.Should().Be(PrivateValue);
        STJson.ToJson(saved).Should().NotContain(ClientSecret);
    }

    [Test]
    public void should_keep_the_secret_when_the_form_leaves_it_untouched()
    {
        GivenSavedKeys();

        var form = Read();
        form.IgdbClientId = "otherid";
        Save(form);

        _configService.IgdbClientId.Should().Be("otherid");
        _configService.IgdbClientSecret.Should().Be(ClientSecret);
    }

    [Test]
    public void should_keep_the_keys_that_the_request_leaves_out()
    {
        GivenSavedKeys();

        Save(new MetadataSourceSettingsResource { Id = 1 });

        _configService.IgdbClientId.Should().Be(ClientId);
        _configService.IgdbClientSecret.Should().Be(ClientSecret);
    }

    [Test]
    public void should_erase_the_secret_when_the_field_is_emptied()
    {
        GivenSavedKeys();

        Save(Form(ClientId, "")).IgdbClientSecret.Should().BeEmpty();

        _configService.IgdbClientSecret.Should().BeEmpty();
        _keysProvider.GetKeys().AreSet.Should().BeFalse();
    }

    [Test]
    public void should_tell_the_health_check_that_the_keys_changed()
    {
        Save(Form(ClientId, ClientSecret));

        _keysProvider.GetKeys().AreSet.Should().BeTrue();
        VerifyEventPublished<ConfigSavedEvent>();
    }

    [Test]
    public void should_not_show_the_environment_variables()
    {
        GivenSavedKeys();
        _environment.ClientId = "environmentid";
        _environment.ClientSecret = "environmentsecret";

        var resource = Read();

        resource.IgdbClientIdFromEnvironment.Should().BeTrue();
        resource.IgdbClientSecretFromEnvironment.Should().BeTrue();
        resource.IgdbClientId.Should().BeEmpty();
        resource.IgdbClientSecret.Should().BeEmpty();
        STJson.ToJson(resource).Should().NotContain("environmentid").And.NotContain("environmentsecret");
    }

    [Test]
    public void should_tell_which_key_comes_from_the_environment()
    {
        GivenSavedKeys();
        _environment.ClientSecret = "environmentsecret";

        var resource = Read();

        resource.IgdbClientIdFromEnvironment.Should().BeFalse();
        resource.IgdbClientId.Should().Be(ClientId);
        resource.IgdbClientSecretFromEnvironment.Should().BeTrue();
    }

    [Test]
    public void should_not_touch_the_saved_keys_that_the_environment_hides()
    {
        GivenSavedKeys();
        _environment.ClientId = "environmentid";
        _environment.ClientSecret = "environmentsecret";

        Save(Read());
        Save(Form("otherid", NewSecret));

        _configService.IgdbClientId.Should().Be(ClientId);
        _configService.IgdbClientSecret.Should().Be(ClientSecret);
        _database.Values.Should().NotContain("environmentid").And.NotContain("environmentsecret");
    }

    [Test]
    public void should_ask_for_the_next_token_with_the_new_keys()
    {
        GivenSavedKeys();
        _tokenProvider.GetToken(_keysProvider.GetKeys());

        Save(Form(ClientId, NewSecret));
        _tokenProvider.GetToken(_keysProvider.GetKeys());

        _twitch.Forms.Should().HaveCount(2);
        _twitch.Forms.Last().Should().Contain($"client_secret={NewSecret}");
    }

    [Test]
    public void should_test_the_keys_of_the_form_without_saving_them()
    {
        _controller.Test(Form(ClientId, $"{ClientSecret} "));

        _twitch.Forms.Single().Should().Be($"client_id={ClientId}&client_secret={ClientSecret}&grant_type=client_credentials");
        _database.Should().BeEmpty();
    }

    [Test]
    public void should_test_the_saved_secret_when_the_form_leaves_it_untouched()
    {
        GivenSavedKeys();

        _controller.Test(Form("otherid", PrivateValue));

        _twitch.Forms.Single().Should().Contain($"client_id=otherid&client_secret={ClientSecret}");
    }

    [Test]
    public void should_test_the_environment_variables_before_the_form()
    {
        _environment.ClientId = "environmentid";
        _environment.ClientSecret = "environmentsecret";

        _controller.Test(Form("", ""));

        _twitch.Forms.Single().Should().Contain("client_id=environmentid&client_secret=environmentsecret");
    }

    [Test]
    public void should_ask_twitch_at_each_test()
    {
        _controller.Test(Form(ClientId, ClientSecret));
        _controller.Test(Form(ClientId, ClientSecret));

        _twitch.Forms.Should().HaveCount(2);
    }

    [Test]
    public void should_not_ask_twitch_when_a_key_is_missing()
    {
        TestFailures(Form("", "")).Should().Equal("IgdbClientId: IgdbValidationClientIdRequired", "IgdbClientSecret: IgdbValidationClientSecretRequired");

        _twitch.Forms.Should().BeEmpty();
    }

    [TestCase(HttpStatusCode.BadRequest, "IgdbClientId: IgdbValidationClientIdRefused")]
    [TestCase(HttpStatusCode.Forbidden, "IgdbClientSecret: IgdbValidationClientSecretRefused")]
    public void should_put_the_message_under_the_wrong_key(HttpStatusCode status, string expected)
    {
        _twitch.Status = status;

        TestFailures(Form(ClientId, ClientSecret)).Should().Equal(expected);
    }

    [TestCase(HttpStatusCode.OK, false)]
    [TestCase(HttpStatusCode.BadRequest, false)]
    [TestCase(HttpStatusCode.Forbidden, false)]
    [TestCase(HttpStatusCode.InternalServerError, false)]
    [TestCase(HttpStatusCode.OK, true)]
    public void should_never_give_nor_log_the_secret(HttpStatusCode status, bool unreachable)
    {
        _twitch.Status = status;
        _twitch.IsUnreachable = unreachable;

        // Every target of the application goes through CleanseLogMessage
        var target = new CleansedTarget();
        var rule = new LoggingRule("*", LogLevel.Trace, target);
        LogManager.Configuration.LoggingRules.Add(rule);
        LogManager.ReconfigExistingLoggers();

        var answers = new List<string>();

        try
        {
            answers.Add(STJson.ToJson(Save(Form(ClientId, ClientSecret))));
            answers.Add(STJson.ToJson(Read()));

            try
            {
                _controller.Test(Form(ClientId, NewSecret));
            }
            catch (ValidationException ex)
            {
                answers.Add(STJson.ToJson(ex.Errors));
                answers.Add(ex.ToString());
            }
        }
        finally
        {
            LogManager.Configuration.LoggingRules.Remove(rule);
            LogManager.ReconfigExistingLoggers();
        }

        // Both paths were logged
        target.Logs.Should().Contain(l => l.Contains("Key:'igdbclientsecret'"));
        target.Logs.Should().Contain(l => l.Contains("https://id.twitch.tv/oauth2/token"));

        string.Join("\n", answers.Concat(target.Logs)).Should().NotContain(ClientSecret).And.NotContain(NewSecret).And.NotContain(FakeTwitch.Token);

        ExceptionVerification.IgnoreWarns();
    }

    private class CleansedTarget : TargetWithLayout
    {
        public CleansedTarget()
        {
            Layout = "${message} ${exception:format=ToString}";
        }

        public List<string> Logs { get; } = [];

        protected override void Write(LogEventInfo logEvent)
        {
            Logs.Add(CleanseLogMessage.Cleanse(logEvent, Layout.Render));
        }
    }

    private class FakeTwitch : IHttpDispatcher
    {
        public const string Token = "theaccesstoken";

        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public bool IsUnreachable { get; set; }
        public List<string> Forms { get; } = [];

        public Task<HttpResponse> GetResponseAsync(HttpRequest request, CookieContainer cookies, CancellationToken cancellationToken = default)
        {
            Forms.Add(Encoding.UTF8.GetString(request.ContentData));

            if (IsUnreachable)
            {
                throw new WebException("No such host is known.");
            }

            var content = Status == HttpStatusCode.OK
                ? $"{{\"access_token\":\"{Token}\",\"expires_in\":5184000}}"
                : "{\"message\":\"refused\"}";

            return Task.FromResult(new HttpResponse(request, new HttpHeader { ContentType = "application/json" }, content, Status));
        }
    }
}
