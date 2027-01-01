import classNames from 'classnames';
import React from 'react';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import { icons, kinds } from 'Helpers/Props';
import { Platform } from 'Platform/usePlatforms';
import translate from 'Utilities/String/translate';
import useLibraryFolder from '../useLibraryFolder';
import styles from './ImportGamePlatformRow.module.css';

interface ImportGamePlatformRowProps {
  platform: Platform;
}

// Each row reads its own folder: a slow disk delays its count only
function ImportGamePlatformRow({ platform }: ImportGamePlatformRowProps) {
  const { id, name, path } = platform;
  const { elements, unusableReason, error, isFetched } = useLibraryFolder(id);

  const failure = error
    ? translate('PlatformFolderLoadError')
    : unusableReason ?? null;
  const isUnavailable = isFetched && failure != null;

  return (
    <div
      className={classNames(styles.row, isUnavailable && styles.unavailable)}
    >
      {isUnavailable ? null : (
        <Link
          className={styles.underlay}
          to={`/add/import/${id}`}
          aria-label={translate('ImportFromPlatform', { platformName: name })}
        />
      )}

      <div className={styles.content}>
        <Icon className={styles.folderIcon} name={icons.FOLDER} size={20} />

        <div className={styles.info}>
          <span className={styles.name}>{name}</span>

          {isUnavailable ? (
            <span className={styles.reason}>{failure}</span>
          ) : (
            <span className={styles.path}>{path}</span>
          )}
        </div>

        {isFetched ? null : (
          <LoadingIndicator className={styles.loading} size={20} />
        )}

        {isUnavailable ? (
          <Label kind={kinds.DANGER} dot={false}>
            {translate('Unavailable')}
          </Label>
        ) : null}

        {isFetched && !isUnavailable ? (
          <span className={styles.count}>
            {elements.length
              ? translate('CountToImport', { count: elements.length })
              : translate('NothingToImport')}
          </span>
        ) : null}
      </div>
    </div>
  );
}

export default ImportGamePlatformRow;
