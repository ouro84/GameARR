using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Moq;
using NLog;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Settings;

namespace NzbDrone.Api.Test.v5.Settings;

// SettingsController saves a resource by handing its property names to the config services,
// which silently ignore an unknown name. Renaming a property alone stops it being saved.
[TestFixture]
public class SettingsResourceConfigKeyFixture : TestBase
{
    private static readonly string[] NotConfigKeys =
    [
        "Id", // RestResource identifier
        "ResourceName", // RestResource SignalR message name

        // Stored in the users table by GeneralSettingsController
        "Username",
        "Password",
        "PasswordConfirmation",

        // Read-only, they come from the environment variables
        "IgdbClientIdFromEnvironment",
        "IgdbClientSecretFromEnvironment"
    ];

    private static IEnumerable<PropertyInfo> SettingsProperties()
    {
        return typeof(SettingsController<>).Assembly
            .GetTypes()
            .Where(t => t.BaseType is { IsGenericType: true } baseType &&
                        baseType.GetGenericTypeDefinition() == typeof(SettingsController<>))
            .SelectMany(t => t.BaseType.GetGenericArguments()[0].GetProperties(BindingFlags.Instance | BindingFlags.Public))
            .Where(p => !NotConfigKeys.Contains(p.Name));
    }

    private static PropertyInfo FindProperty(Type type, string name)
    {
        return type.GetProperties().SingleOrDefault(p => p.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase));
    }

    [Test]
    public void should_have_a_config_key_for_every_settings_property()
    {
        var properties = SettingsProperties().ToList();

        properties.Should().NotBeEmpty();
        properties.Where(p => FindProperty(typeof(ConfigService), p.Name) == null &&
                              FindProperty(typeof(ConfigFileProvider), p.Name) == null)
            .Select(p => $"{p.DeclaringType.Name}.{p.Name}")
            .Should()
            .BeEmpty();
    }

    [Test]
    public void should_read_back_every_setting_saved_to_the_database()
    {
        var database = new Dictionary<string, string>();
        var repository = new Mock<IConfigRepository>();

        repository.Setup(r => r.All())
            .Returns(() => database.Select(c => new Config { Key = c.Key, Value = c.Value }).ToList());
        repository.Setup(r => r.Upsert(It.IsAny<string>(), It.IsAny<string>()))
            .Callback<string, string>((key, value) => database[key] = value);

        var service = new ConfigService(repository.Object, Mock.Of<IEventAggregator>(), LogManager.CreateNullLogger());

        foreach (var property in SettingsProperties())
        {
            var configProperty = FindProperty(typeof(ConfigService), property.Name);

            if (configProperty == null)
            {
                continue;
            }

            var value = ChangedValue(configProperty.GetValue(service));

            service.SaveConfigDictionary(new Dictionary<string, object> { { property.Name, value } });

            configProperty.GetValue(service).Should().Be(value, "{0} should be saved", property.Name);
        }
    }

    private static object ChangedValue(object current)
    {
        return current switch
        {
            bool value => !value,
            int value => value + 1,
            double value => value + 1,
            string value => value + "x",
            Enum value => Enum.GetValues(value.GetType()).Cast<object>().First(v => !v.Equals(value)),
            _ => throw new NotSupportedException($"Unsupported setting type: {current.GetType()}")
        };
    }
}
