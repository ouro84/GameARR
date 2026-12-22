using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Parser.Model
{
    public enum ReleaseType
    {
        Unknown = 0,

        [FieldOption(label: "Single Content")]
        SingleContent = 1,

        [FieldOption(label: "Multi-Content")]
        MultiContent = 2,

        [FieldOption(label: "Full Port")]
        FullPort = 3,

        [FieldOption(label: "Multi-Port")]
        MultiPort = 4
    }
}
