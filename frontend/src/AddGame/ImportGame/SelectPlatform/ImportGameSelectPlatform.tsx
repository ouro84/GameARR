import React from 'react';
import Alert from 'Components/Alert';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import InlineMarkdown from 'Components/Markdown/InlineMarkdown';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageHeading from 'Components/Page/PageHeading';
import SectionHeading from 'Components/SectionHeading';
import { icons, kinds } from 'Helpers/Props';
import { usePlatforms } from 'Platform/usePlatforms';
import { useIsWindows } from 'System/Status/useSystemStatus';
import translate from 'Utilities/String/translate';
import ImportGamePlatformRow from './ImportGamePlatformRow';
import styles from './ImportGameSelectPlatform.module.css';

function ImportGameSelectPlatform() {
  const { isFetching, isFetched, error, data } = usePlatforms();
  const isWindows = useIsWindows();

  const platforms = data.filter(({ path }) => path);
  const withoutFolderCount = data.length - platforms.length;
  const hasFolders = platforms.length > 0;
  const example = isWindows
    ? 'C:\\games\\snes\\Chrono Trigger.sfc'
    : '/games/snes/Chrono Trigger.sfc';

  return (
    <PageContent title={translate('ImportGames')}>
      <PageContentBody>
        <PageHeading
          scope={translate('Media')}
          title={translate('ImportGames')}
        />

        {isFetching && !isFetched ? <LoadingIndicator /> : null}

        {!isFetching && error ? (
          <Alert kind={kinds.DANGER}>{translate('PlatformsLoadError')}</Alert>
        ) : null}

        {!error && isFetched ? (
          <div>
            <SectionHeading
              title={translate('LibraryImportGamesHeader')}
              description={translate('LibraryImportGamesDescription')}
            />

            <details className={styles.tips}>
              <summary className={styles.tipsSummary}>
                <Icon
                  className={styles.tipsChevron}
                  name={icons.EXPAND_INDETERMINATE}
                  size={12}
                />
                {translate('LibraryImportTips')}
              </summary>

              <ul className={styles.tipsList}>
                <li>
                  <InlineMarkdown
                    data={translate('LibraryImportTipsPlatformFolder', {
                      example,
                    })}
                  />
                </li>
                <li>{translate('LibraryImportTipsDontUseDownloadsFolder')}</li>
              </ul>
            </details>

            {hasFolders ? (
              <div className={styles.list}>
                {platforms.map((platform) => (
                  <ImportGamePlatformRow
                    key={platform.id}
                    platform={platform}
                  />
                ))}
              </div>
            ) : null}

            {withoutFolderCount ? (
              <div className={styles.withoutFolder}>
                <p className={styles.withoutFolderText}>
                  {hasFolders
                    ? translate('CountPlatformsWithoutFolder', {
                        count: withoutFolderCount,
                      })
                    : translate('NoPlatformFolder')}
                </p>

                <Button
                  kind={hasFolders ? kinds.DEFAULT : kinds.PRIMARY}
                  to="/settings/profiles"
                >
                  <Icon className={styles.buttonIcon} name={icons.DRIVE} />
                  {translate('ChoosePlatformFolders')}
                </Button>
              </div>
            ) : null}
          </div>
        ) : null}
      </PageContentBody>
    </PageContent>
  );
}

export default ImportGameSelectPlatform;
