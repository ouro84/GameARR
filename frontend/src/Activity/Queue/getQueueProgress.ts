import Queue from 'typings/Queue';

// Null when a percentage would say nothing: a waiting, finished or failing download
function getQueueProgress({
  size,
  sizeLeft,
  status,
  trackedDownloadStatus,
}: Queue) {
  const isProgressing =
    (status === 'downloading' || status === 'paused') &&
    trackedDownloadStatus !== 'warning' &&
    trackedDownloadStatus !== 'error' &&
    size > 0;

  return isProgressing
    ? Math.min(100, Math.max(0, Math.floor(100 - (sizeLeft / size) * 100)))
    : null;
}

export default getQueueProgress;
