using FluentValidation.Validators;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Organizer;

namespace Sonarr.Api.V5.Games;

public class GameFolderAsRootFolderValidator : PropertyValidator
{
    private readonly IBuildFileNames _fileNameBuilder;

    public GameFolderAsRootFolderValidator(IBuildFileNames fileNameBuilder)
    {
        _fileNameBuilder = fileNameBuilder;
    }

    protected override string GetDefaultMessageTemplate() => "Root folder path '{rootFolderPath}' contains game folder '{gameFolder}'";

    protected override bool IsValid(PropertyValidatorContext context)
    {
        if (context.PropertyValue == null)
        {
            return true;
        }

        if (context.InstanceToValidate is not GameResource gameResource)
        {
            return true;
        }

        var rootFolderPath = context.PropertyValue.ToString();

        if (rootFolderPath.IsNullOrWhiteSpace())
        {
            return true;
        }

        var rootFolder = new DirectoryInfo(rootFolderPath).Name;
        var game = gameResource.ToModel();
        var gameFolder = _fileNameBuilder.GetSeriesFolder(game);

        context.MessageFormatter.AppendArgument("rootFolderPath", rootFolderPath);
        context.MessageFormatter.AppendArgument("gameFolder", gameFolder);

        if (gameFolder == rootFolder)
        {
            return false;
        }

        var distance = gameFolder.LevenshteinDistance(rootFolder);

        return distance >= Math.Max(1, gameFolder.Length * 0.2);
    }
}
