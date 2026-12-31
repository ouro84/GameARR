namespace NzbDrone.Core.Profiles.Preferences;

public class PreferenceItem<T>
{
    public T Value { get; set; }
    public bool Allowed { get; set; }
}
