using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(242)]
    public class remove_scene_numbering : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Delete.Column("UseSceneNumbering").FromTable("Series");

            Delete.Column("SceneAbsoluteEpisodeNumber").FromTable("Episodes");
            Delete.Column("SceneSeasonNumber").FromTable("Episodes");
            Delete.Column("SceneEpisodeNumber").FromTable("Episodes");
            Delete.Column("UnverifiedSceneNumbering").FromTable("Episodes");
        }
    }
}
