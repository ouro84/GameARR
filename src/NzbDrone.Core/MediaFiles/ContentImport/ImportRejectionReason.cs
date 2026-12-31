namespace NzbDrone.Core.MediaFiles.ContentImport;

public enum ImportRejectionReason
{
    Unknown,
    FileLocked,
    UnknownGame,
    DangerousFile,
    ExecutableFile,
    UserRejectedExtension,
    ArchiveFile,
    GameFolder,
    InvalidFilePath,
    UnsupportedExtension,
    InvalidPortOrContent,
    UnableToParse,
    Error,
    DecisionError,
    NoContents,
    ContentAlreadyImported,
    TitleMissing,
    TitleTba,
    MinimumFreeSpace,
    ContentUnexpected,
    ContentNotFoundInRelease,
    Unpacking,
    ExistingFileUnknownCriteria,
    NotPreferred,
    UpgradesNotAllowed,
    MultipleGames,
    MultipleContents,
    NoGameFile
}
